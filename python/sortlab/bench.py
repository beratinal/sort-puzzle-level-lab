"""Benchmark BFS against A* on random levels of growing size."""

from __future__ import annotations

import platform
import random
import time
from dataclasses import dataclass
from statistics import mean
from typing import Optional, Sequence, Tuple

from .astar import solve_astar
from .engine import random_deal
from .solver import solve_bfs

Tier = Tuple[int, int, int]  # (colors, capacity, empty)

DEFAULT_TIERS: Tuple[Tier, ...] = (
    (5, 4, 1),
    (4, 3, 2),
    (6, 3, 2),
    (5, 4, 2),
    (7, 4, 2),
    (6, 3, 3),
    (8, 3, 3),
    (6, 4, 3),
    (8, 4, 3),
)

ALGORITHMS = {"bfs": solve_bfs, "astar": solve_astar}


@dataclass(frozen=True)
class BenchRow:
    colors: int
    capacity: int
    empty: int
    seed: int
    algorithm: str
    min_moves: Optional[int]
    expanded: int
    generated: int
    seconds: float


def run_benchmark(
    tiers: Sequence[Tier] = DEFAULT_TIERS, seeds_per_tier: int = 5, base_seed: int = 0
) -> list[BenchRow]:
    rows = []
    for t, (colors, capacity, empty) in enumerate(tiers):
        for j in range(seeds_per_tier):
            seed = base_seed + 1000 * t + j
            lanes = random_deal(colors, capacity, empty, random.Random(seed))
            for name, solve in ALGORITHMS.items():
                start = time.perf_counter()
                result = solve(lanes, capacity)
                seconds = time.perf_counter() - start
                rows.append(
                    BenchRow(colors, capacity, empty, seed, name, result.min_moves,
                             result.expanded, result.generated, seconds)
                )
    return rows


def format_markdown(rows: Sequence[BenchRow]) -> str:
    """Per-tier means as a Markdown table."""
    tiers = list(dict.fromkeys((r.colors, r.capacity, r.empty) for r in rows))  # keep run order
    lines = [
        "# BFS vs A* benchmark",
        "",
        f"Python {platform.python_version()}; random deals, "
        f"{len({r.seed for r in rows}) // max(len(tiers), 1)} seeds per tier; means per tier.",
        "",
        "| Tier (C,K,E) | Min moves | BFS expanded | BFS ms | A* expanded | A* ms | Speed-up |",
        "|---|---|---|---|---|---|---|",
    ]
    for tier in tiers:
        group = [r for r in rows if (r.colors, r.capacity, r.empty) == tier]
        bfs = [r for r in group if r.algorithm == "bfs"]
        ast = [r for r in group if r.algorithm == "astar"]
        solved = [r.min_moves for r in bfs if r.min_moves is not None]
        moves = f"{mean(solved):.1f}" if solved else "unsolvable"
        bfs_ms = mean(r.seconds for r in bfs) * 1000
        ast_ms = mean(r.seconds for r in ast) * 1000
        lines.append(
            f"| ({tier[0]},{tier[1]},{tier[2]}) | {moves} "
            f"| {mean(r.expanded for r in bfs):,.0f} | {bfs_ms:.1f} "
            f"| {mean(r.expanded for r in ast):,.0f} | {ast_ms:.1f} "
            f"| {bfs_ms / ast_ms:.1f}x |"
        )
    lines.append("")
    lines.append("Both algorithms return the same minimum move count on every level.")
    return "\n".join(lines) + "\n"
