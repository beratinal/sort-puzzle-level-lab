"""Build a level pack with a smooth difficulty ramp and export it for Unity.

Pipeline: candidate pool (several parameter tiers x seeds) -> metrics ->
composite difficulty score -> pick ``size`` levels along a linear ramp ->
spike detection -> JsonUtility-friendly JSON in Unity's StreamingAssets.

Difficulty score (0..100)::

    100 * (0.4 * P(min_moves) + 0.4 * P(1 - bot_win_rate) + 0.2 * P(dead_end_ratio))

P is the percentile rank inside the candidate pool. Ranks make metrics with
different units and skewed distributions comparable and keep one outlier from
squashing everything else. Branching factor is reported but not scored: it
mostly encodes the number of empty lanes, which dead ends already capture.
"""

from __future__ import annotations

import json
from dataclasses import dataclass
from pathlib import Path
from typing import Dict, Optional, Sequence, Tuple

from . import __version__
from .engine import canonical
from .generator import GenerationError, Level, generate_level
from .metrics import BOT_CAP_FACTOR, BOT_TRIALS, LevelMetrics, compute_metrics

Tier = Tuple[int, int, int]  # (colors, capacity, empty)

POOL_TIERS: Tuple[Tier, ...] = (
    (3, 3, 2), (3, 3, 1), (4, 3, 2), (4, 3, 1), (5, 3, 3), (5, 3, 2),
    (4, 4, 2), (5, 3, 1), (6, 3, 3), (6, 3, 2), (5, 4, 2), (4, 4, 1),
    (7, 3, 2), (6, 4, 2), (6, 3, 1), (8, 3, 2), (7, 4, 2), (8, 4, 2),
)
SCORE_WEIGHTS: Dict[str, float] = {"minMoves": 0.4, "botFailure": 0.4, "deadEndRatio": 0.2}
SPIKE_FACTOR = 2.0
DEFAULT_PACK_PATH = (
    Path(__file__).resolve().parents[2] / "unity-client" / "Assets" / "StreamingAssets" / "levels.json"
)


@dataclass(frozen=True)
class Candidate:
    level: Level
    metrics: LevelMetrics
    score: float = 0.0


# ---------------------------------------------------------------- scoring

def percentile_ranks(values: Sequence[float]) -> list:
    """Rank of every value scaled to [0, 1]; ties share their average rank."""
    n = len(values)
    if n == 1:
        return [0.5]
    order = sorted(range(n), key=lambda i: values[i])
    ranks = [0.0] * n
    i = 0
    while i < n:
        j = i
        while j + 1 < n and values[order[j + 1]] == values[order[i]]:
            j += 1
        avg = (i + j) / 2
        for k in range(i, j + 1):
            ranks[order[k]] = avg / (n - 1)
        i = j + 1
    return ranks


def score_candidates(candidates: Sequence[Candidate]) -> list:
    """Return the candidates with their composite difficulty score filled in."""
    moves = percentile_ranks([c.metrics.min_moves for c in candidates])
    failure = percentile_ranks([1 - c.metrics.bot_win_rate for c in candidates])
    dead = percentile_ranks([c.metrics.dead_end_ratio for c in candidates])
    w = SCORE_WEIGHTS
    return [
        Candidate(c.level, c.metrics,
                  round(100 * (w["minMoves"] * m + w["botFailure"] * f + w["deadEndRatio"] * d), 4))
        for c, m, f, d in zip(candidates, moves, failure, dead)
    ]


# ---------------------------------------------------------------- selection

def select_ramp(candidates: Sequence[Candidate], size: int = 30) -> list:
    """Pick ``size`` candidates whose scores follow a linear ramp, never decreasing."""
    if len(candidates) < size:
        raise ValueError(f"pool has {len(candidates)} candidates, need at least {size}")
    pool = sorted(candidates, key=lambda c: (c.score, c.level.seed))
    lo, hi = pool[0].score, pool[-1].score
    chosen: list = []
    used: set = set()
    for i in range(size):
        target = lo + (hi - lo) * i / (size - 1)
        floor = chosen[-1].score if chosen else lo
        remaining = size - i - 1
        best = None
        for idx, c in enumerate(pool):
            # keep enough harder candidates for the remaining slots
            if idx in used or c.score < floor or len(pool) - idx - 1 < remaining:
                continue
            if best is None or abs(c.score - target) < abs(pool[best].score - target):
                best = idx
        used.add(best)
        chosen.append(pool[best])
    return chosen


def detect_spikes(scores: Sequence[float], factor: float = SPIKE_FACTOR) -> list:
    """Indices whose step up is larger than ``factor`` times the average step."""
    if len(scores) < 2:
        return []
    average = (scores[-1] - scores[0]) / (len(scores) - 1)
    if average <= 0:
        return []
    return [i for i in range(1, len(scores)) if scores[i] - scores[i - 1] > factor * average]


def star_thresholds(optimal: int) -> Tuple[int, int]:
    """(three, two): 3 stars at the optimum, 2 stars up to ceil(1.5 * optimum)."""
    return optimal, (3 * optimal + 1) // 2


# ---------------------------------------------------------------- pool

def build_pool(tiers: Sequence[Tier] = POOL_TIERS, seeds_per_tier: int = 12,
               base_seed: int = 2025) -> list:
    """Generate and measure candidates; duplicate start states are dropped."""
    candidates = []
    seen = set()
    for t, (colors, capacity, empty) in enumerate(tiers):
        for j in range(seeds_per_tier):
            seed = base_seed + 1000 * t + j
            try:
                level = generate_level(colors, capacity, empty, seed, max_attempts=2000)
            except GenerationError:
                continue
            key = (capacity, canonical(level.lanes))
            if key in seen:
                continue
            seen.add(key)
            metrics = compute_metrics(level.lanes, capacity, bot_seed=seed)
            candidates.append(Candidate(level, metrics))
    return score_candidates(candidates)


# ---------------------------------------------------------------- export

def level_to_dict(level_id: int, c: Candidate, spike: bool) -> dict:
    lv, m = c.level, c.metrics
    three, two = star_thresholds(lv.min_moves)
    return {
        "id": level_id,
        "seed": lv.seed,
        "colors": lv.colors,
        "capacity": lv.capacity,
        "empty": lv.empty,
        "lanes": [{"cars": list(lane)} for lane in lv.lanes],
        "solution": [{"from": mv.src, "to": mv.dst} for mv in lv.solution],
        "optimalMoves": lv.min_moves,
        "stars": {"three": three, "two": two},
        "metrics": {
            "states": m.states,
            "branchingFactor": round(m.branching_factor, 4),
            "deadEndRatio": round(m.dead_end_ratio, 4),
            "stuckRatio": round(m.stuck_ratio, 4),
            "botWinRate": round(m.bot_win_rate, 4),
            "botMoveCap": m.bot_move_cap,
        },
        "difficulty": c.score,
        "spike": spike,
    }


def pack_to_dict(levels: Sequence[Candidate], base_seed: int) -> dict:
    spikes = set(detect_spikes([c.score for c in levels]))
    return {
        "version": 1,
        "generator": f"sortlab {__version__}",
        "baseSeed": base_seed,
        "botTrials": BOT_TRIALS,
        "botCapFactor": BOT_CAP_FACTOR,
        "scoreWeights": dict(SCORE_WEIGHTS),
        "levels": [level_to_dict(i + 1, c, i in spikes) for i, c in enumerate(levels)],
    }


def write_pack(pack: dict, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    text = json.dumps(pack, indent=2, allow_nan=False) + "\n"
    path.write_text(text, encoding="utf-8", newline="\n")


def build_pack(size: int = 30, tiers: Sequence[Tier] = POOL_TIERS, seeds_per_tier: int = 12,
               base_seed: int = 2025, out_path: Optional[Path] = DEFAULT_PACK_PATH) -> dict:
    pool = build_pool(tiers, seeds_per_tier, base_seed)
    pack = pack_to_dict(select_ramp(pool, size), base_seed)
    if out_path is not None:
        write_pack(pack, Path(out_path))
    return pack
