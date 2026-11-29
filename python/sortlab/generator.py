"""Seeded, reproducible level generator that only returns solvable levels.

Method: rejection sampling. Deal a random level from ``random.Random(seed)``,
reject it if it already contains a finished lane, prove solvability with A*
and reject it if it is unsolvable or too short. The first accepted deal wins,
so the same arguments always give the same level.
"""

from __future__ import annotations

import random
from dataclasses import dataclass
from typing import Optional, Tuple

from .astar import solve_astar
from .engine import Move, State, random_deal


class GenerationError(RuntimeError):
    """No acceptable level was found within ``max_attempts`` deals."""


@dataclass(frozen=True)
class Level:
    colors: int
    capacity: int
    empty: int
    seed: int
    lanes: State                  # concrete layout: C full lanes, then E empty lanes
    solution: Tuple[Move, ...]    # optimal, concrete lane indices
    attempts: int                 # deals tried before acceptance

    @property
    def min_moves(self) -> int:
        return len(self.solution)


def has_complete_lane(lanes: State, capacity: int) -> bool:
    """True if some lane is already full with a single color."""
    return any(len(lane) == capacity and lane.count(lane[0]) == capacity for lane in lanes)


def generate_level(
    colors: int,
    capacity: int,
    empty: int,
    seed: int,
    *,
    min_moves: Optional[int] = None,
    max_attempts: int = 500,
) -> Level:
    """Return the first acceptable deal for ``seed``.

    ``min_moves`` defaults to ``2 * colors`` so trivial levels are rejected.
    """
    if colors < 2 or capacity < 2 or empty < 1:
        raise ValueError("need colors >= 2, capacity >= 2 and empty >= 1")
    threshold = 2 * colors if min_moves is None else min_moves
    rng = random.Random(seed)
    for attempt in range(1, max_attempts + 1):
        lanes = random_deal(colors, capacity, empty, rng)
        if has_complete_lane(lanes, capacity):
            continue
        result = solve_astar(lanes, capacity)
        if not result.solvable or len(result.moves) < threshold:
            continue
        return Level(colors, capacity, empty, seed, lanes, result.moves, attempt)
    raise GenerationError(
        f"no level with C={colors} K={capacity} E={empty} and >= {threshold} moves "
        f"in {max_attempts} attempts (seed {seed})"
    )
