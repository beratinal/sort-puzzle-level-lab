"""Difficulty metrics computed on the full reachable state graph.

Definitions
-----------
- **min_moves**: length of an optimal solution (= distance start -> goal).
- **branching_factor**: mean number of distinct canonical successors (no-ops
  excluded) over all reachable non-solved states; stuck states count as 0.
  Averaging over the whole reachable graph is exact and does not depend on
  which optimal path a solver happens to return.
- **dead_end_ratio**: share of reachable states from which the goal can no
  longer be reached. Computed by retrograde analysis: a BFS from the goal over
  reversed edges labels every state that can still win.
- **stuck_ratio**: share of reachable non-solved states with no useful move at
  all. Stuck states are a subset of dead ends.
- **bot_win_rate**: a random player picks uniformly among distinct successor
  states (it never wastes moves on no-ops) and loses when it gets stuck or
  reaches ``move_cap = BOT_CAP_FACTOR * min_moves`` moves.
"""

from __future__ import annotations

import random
from collections import deque
from dataclasses import dataclass
from typing import Optional

from .engine import State, canonical, canonical_successors, goal_state, validate_level
from .solver import SearchLimitExceeded

DEFAULT_MAX_STATES = 1_000_000
BOT_TRIALS = 1000
BOT_CAP_FACTOR = 5


@dataclass(frozen=True)
class StateGraph:
    states: list            # states[i] is a canonical State; states[0] is the start
    successors: list        # successors[i] = list of state ids (deterministic order)
    goal: Optional[int]     # id of the goal state, None if unreachable


def explore(lanes: State, capacity: int, *, max_states: int = DEFAULT_MAX_STATES) -> StateGraph:
    """Enumerate every state reachable from ``lanes`` (BFS order)."""
    validate_level(lanes, capacity)
    start = canonical(lanes)
    goal = goal_state(lanes, capacity)
    index = {start: 0}
    states = [start]
    successors: list = []
    i = 0
    while i < len(states):
        ids = []
        for nxt in canonical_successors(states[i], capacity):
            j = index.get(nxt)
            if j is None:
                j = len(states)
                if j >= max_states:
                    raise SearchLimitExceeded(
                        f"more than {max_states} reachable states; metrics need full enumeration"
                    )
                index[nxt] = j
                states.append(nxt)
            ids.append(j)
        successors.append(ids)
        i += 1
    return StateGraph(states, successors, index.get(goal))


def distances_to_goal(graph: StateGraph) -> list:
    """Moves still needed from every state; -1 marks a dead end."""
    n = len(graph.states)
    dist = [-1] * n
    if graph.goal is None:
        return dist
    predecessors: list = [[] for _ in range(n)]
    for s, succ in enumerate(graph.successors):
        for t in succ:
            predecessors[t].append(s)
    dist[graph.goal] = 0
    queue = deque([graph.goal])
    while queue:
        t = queue.popleft()
        for s in predecessors[t]:
            if dist[s] < 0:
                dist[s] = dist[t] + 1
                queue.append(s)
    return dist


def branching_factor(graph: StateGraph) -> float:
    counts = [len(succ) for i, succ in enumerate(graph.successors) if i != graph.goal]
    return sum(counts) / len(counts) if counts else 0.0


def dead_end_ratio(distances: list) -> float:
    return sum(1 for d in distances if d < 0) / len(distances)


def stuck_ratio(graph: StateGraph) -> float:
    stuck = sum(1 for i, succ in enumerate(graph.successors) if not succ and i != graph.goal)
    return stuck / len(graph.states)


@dataclass(frozen=True)
class BotResult:
    trials: int
    wins: int
    stuck: int
    capped: int
    move_cap: int

    @property
    def win_rate(self) -> float:
        return self.wins / self.trials if self.trials else 0.0


def random_bot(graph: StateGraph, *, trials: int = BOT_TRIALS, move_cap: int, seed: int = 0) -> BotResult:
    """Play ``trials`` random games on the precomputed graph."""
    rng = random.Random(seed)
    wins = stuck = capped = 0
    for _ in range(trials):
        state = 0
        for _ in range(move_cap):
            if state == graph.goal:
                break
            succ = graph.successors[state]
            if not succ:
                break
            state = succ[rng.randrange(len(succ))]
        if state == graph.goal:
            wins += 1
        elif not graph.successors[state]:
            stuck += 1
        else:
            capped += 1
    return BotResult(trials, wins, stuck, capped, move_cap)


@dataclass(frozen=True)
class LevelMetrics:
    min_moves: int
    states: int
    branching_factor: float
    dead_end_ratio: float
    stuck_ratio: float
    bot_win_rate: float
    bot_move_cap: int
    bot_trials: int


def compute_metrics(
    lanes: State,
    capacity: int,
    *,
    bot_trials: int = BOT_TRIALS,
    bot_cap_factor: int = BOT_CAP_FACTOR,
    bot_seed: int = 0,
    max_states: int = DEFAULT_MAX_STATES,
) -> LevelMetrics:
    """All difficulty metrics of a level; ``ValueError`` if it is unsolvable."""
    graph = explore(lanes, capacity, max_states=max_states)
    dist = distances_to_goal(graph)
    if dist[0] < 0:
        raise ValueError("level is unsolvable")
    min_moves = dist[0]
    cap = max(1, bot_cap_factor * min_moves)
    bot = random_bot(graph, trials=bot_trials, move_cap=cap, seed=bot_seed)
    return LevelMetrics(
        min_moves=min_moves,
        states=len(graph.states),
        branching_factor=branching_factor(graph),
        dead_end_ratio=dead_end_ratio(dist),
        stuck_ratio=stuck_ratio(graph),
        bot_win_rate=bot.win_rate,
        bot_move_cap=cap,
        bot_trials=bot_trials,
    )
