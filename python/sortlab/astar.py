"""A* solver with an admissible, consistent heuristic.

heuristic(s) = h1 + h2, a lower bound on the moves still needed:

- h1: for every lane, the cars above its bottom single-color run. Something of a
  different color lies below them, so each of them must move at least once.
- h2: for every color c, at most one lane whose bottom car is c can keep that
  car forever (two kept bottoms would need two full c lanes = 2K cars). Every
  other lane starting with c must be emptied, so its bottom run must move.
  Keeping the lane with the largest run is the cheapest choice.

h1 and h2 count disjoint cars and every move moves exactly one car, so h never
overestimates (admissible). One move lowers h by at most 1 (consistent), so A*
with a closed set never needs to reopen a state.
"""

from __future__ import annotations

import heapq
import itertools
from typing import Dict, Optional

from .engine import State, canonical, canonical_successors, goal_state, validate_level
from .solver import SearchLimitExceeded, SolveResult, lift_path, reconstruct_path


def heuristic(state: State) -> int:
    above = 0
    total: Dict[int, int] = {}
    best: Dict[int, int] = {}
    for lane in state:
        if not lane:
            continue
        color, run = lane[0], 1
        while run < len(lane) and lane[run] == color:
            run += 1
        above += len(lane) - run
        total[color] = total.get(color, 0) + run
        if run > best.get(color, 0):
            best[color] = run
    return above + sum(total[c] - best[c] for c in total)


def solve_astar(lanes: State, capacity: int, *, max_states: Optional[int] = None) -> SolveResult:
    """Optimal solution with A*. Same result contract as :func:`solve_bfs`."""
    validate_level(lanes, capacity)
    start = canonical(lanes)
    goal = goal_state(lanes, capacity)

    counter = itertools.count()  # deterministic tie-breaking, never compares states
    g: Dict[State, int] = {start: 0}
    parent: Dict[State, Optional[State]] = {start: None}
    closed: set[State] = set()
    heap = [(heuristic(start), 0, next(counter), start)]
    expanded = 0
    while heap:
        _, neg_g, _, state = heapq.heappop(heap)
        if state in closed:
            continue  # stale heap entry
        if state == goal:  # goal test at pop time: required for optimality
            path = reconstruct_path(parent, state)
            return SolveResult(True, lift_path(lanes, capacity, path), expanded, len(g))
        closed.add(state)
        expanded += 1
        cost = -neg_g + 1
        for nxt in canonical_successors(state, capacity):
            if nxt in closed or cost >= g.get(nxt, cost + 1):
                continue
            g[nxt] = cost
            parent[nxt] = state
            if max_states is not None and len(g) > max_states:
                raise SearchLimitExceeded(f"more than {max_states} states")
            # -cost prefers deeper nodes on equal f (reaches the goal sooner)
            heapq.heappush(heap, (cost + heuristic(nxt), -cost, next(counter), nxt))
    return SolveResult(False, (), expanded, len(g))
