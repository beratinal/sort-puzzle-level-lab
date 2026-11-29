"""Breadth-first search solver with canonical states and path lifting.

The search runs entirely in canonical space (lanes sorted). The resulting path
of canonical states is then *lifted* back to concrete moves on the original,
on-screen lane layout, which is what a game client needs to replay it.
"""

from __future__ import annotations

from collections import deque
from dataclasses import dataclass
from typing import Dict, Optional, Sequence, Tuple

from .engine import (
    Move,
    State,
    apply_move,
    canonical,
    canonical_successors,
    format_state,
    goal_state,
    legal_moves,
    validate_level,
)


class SearchLimitExceeded(RuntimeError):
    """Raised when a search stores more states than ``max_states``."""


@dataclass(frozen=True)
class SolveResult:
    solvable: bool
    moves: Tuple[Move, ...]  # concrete moves on the ORIGINAL layout; () if unsolvable or solved
    expanded: int            # states taken from the frontier
    generated: int           # distinct canonical states stored

    @property
    def min_moves(self) -> Optional[int]:
        return len(self.moves) if self.solvable else None


def reconstruct_path(parent: Dict[State, Optional[State]], end: State) -> list[State]:
    """Follow parent links from ``end`` back to the start; return start..end."""
    path = [end]
    while parent[path[-1]] is not None:
        path.append(parent[path[-1]])  # type: ignore[arg-type]
    path.reverse()
    return path


def lift_path(lanes: State, capacity: int, path: Sequence[State]) -> Tuple[Move, ...]:
    """Turn a path of canonical states into concrete moves on ``lanes``.

    For each next canonical state, pick the first legal move (src, then dst
    ascending) whose result canonicalizes to it. No-ops never match because
    consecutive path states are different.
    """
    state = lanes
    moves = []
    for target in path[1:]:
        for move in legal_moves(state, capacity):
            new = apply_move(state, capacity, move)
            if canonical(new) == target:
                moves.append(move)
                state = new
                break
        else:  # pragma: no cover - would mean a bug in the search
            raise RuntimeError(f"cannot lift path step from {format_state(state)}")
    return tuple(moves)


def solve_bfs(lanes: State, capacity: int, *, max_states: Optional[int] = None) -> SolveResult:
    """Return an optimal (minimum move) solution, or ``solvable=False``.

    BFS explores states in order of distance from the start, and every move
    costs 1, so the first time the goal is generated its path is shortest.
    """
    validate_level(lanes, capacity)
    start = canonical(lanes)
    goal = goal_state(lanes, capacity)
    if start == goal:
        return SolveResult(True, (), 0, 1)

    parent: Dict[State, Optional[State]] = {start: None}
    frontier = deque([start])
    expanded = 0
    while frontier:
        state = frontier.popleft()
        expanded += 1
        for nxt in canonical_successors(state, capacity):
            if nxt in parent:
                continue
            parent[nxt] = state
            if nxt == goal:  # goal test at generation time is safe for unit-cost BFS
                path = reconstruct_path(parent, nxt)
                return SolveResult(True, lift_path(lanes, capacity, path), expanded, len(parent))
            if max_states is not None and len(parent) > max_states:
                raise SearchLimitExceeded(f"more than {max_states} states")
            frontier.append(nxt)
    return SolveResult(False, (), expanded, len(parent))
