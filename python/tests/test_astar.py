import random
from collections import deque
from itertools import permutations

import pytest

from known_levels import KNOWN_LEVELS
from sortlab.astar import heuristic, solve_astar
from sortlab.bench import format_markdown, run_benchmark
from sortlab.cli import main
from sortlab.engine import (
    canonical,
    canonical_successors,
    goal_state,
    is_solved,
    parse_state,
    random_deal,
    replay,
)
from sortlab.solver import solve_bfs


@pytest.mark.parametrize(
    "text, expected",
    [
        ("AB BA -", 2),
        ("AB AB -", 3),
        ("AAB ABB - -", 4),
        ("ABC ABC ABC - -", 8),
        ("AA BB -", 0),
        ("AB BC CA -", 3),
    ],
)
def test_heuristic_values(text, expected):
    assert heuristic(parse_state(text)) == expected


def test_heuristic_ignores_lane_order():
    state = parse_state("AAB ABB - -")
    assert {heuristic(p) for p in permutations(state)} == {heuristic(state)}


def _all_deals(colors, capacity, empty):
    """Every distinct canonical deal for tiny parameters."""
    cars = [c for c in range(colors) for _ in range(capacity)]
    seen = set()
    for perm in set(permutations(cars)):
        lanes = tuple(perm[i * capacity:(i + 1) * capacity] for i in range(colors))
        seen.add(canonical(lanes + ((),) * empty))
    return seen


@pytest.mark.parametrize("params", [(3, 3, 1), (3, 3, 2), (4, 2, 2)])
def test_heuristic_is_admissible_and_consistent_exhaustively(params):
    colors, capacity, empty = params
    for deal in _all_deals(colors, capacity, empty):
        # explore the whole reachable graph
        graph, queue = {deal: canonical_successors(deal, capacity)}, deque([deal])
        while queue:
            for t in graph[queue.popleft()]:
                if t not in graph:
                    graph[t] = canonical_successors(t, capacity)
                    queue.append(t)
        # exact distances to the goal by reverse BFS
        goal = goal_state(deal, capacity)
        if goal not in graph:
            continue
        preds = {s: [] for s in graph}
        for s, succ in graph.items():
            for t in succ:
                preds[t].append(s)
        dist, queue = {goal: 0}, deque([goal])
        while queue:
            t = queue.popleft()
            for s in preds[t]:
                if s not in dist:
                    dist[s] = dist[t] + 1
                    queue.append(s)
        for s, succ in graph.items():
            if s in dist:
                assert heuristic(s) <= dist[s]           # admissible
            for t in succ:
                assert heuristic(s) <= 1 + heuristic(t)  # consistent


@pytest.mark.parametrize("level", KNOWN_LEVELS, ids=lambda lv: lv.name)
def test_astar_known_levels(level):
    result = solve_astar(parse_state(level.text), level.capacity)
    assert result.min_moves == level.min_moves


def test_astar_matches_bfs_on_random_levels():
    rng = random.Random(42)
    for _ in range(60):
        colors, capacity, empty = rng.randint(3, 5), rng.randint(3, 4), rng.randint(1, 2)
        lanes = random_deal(colors, capacity, empty, rng)
        a, b = solve_astar(lanes, capacity), solve_bfs(lanes, capacity)
        assert a.solvable == b.solvable
        assert a.min_moves == b.min_moves
        if a.solvable:
            assert is_solved(replay(lanes, capacity, a.moves), capacity)


def test_astar_expands_fewer_states_than_bfs():
    lanes = random_deal(6, 3, 3, random.Random(5))
    assert solve_astar(lanes, 3).expanded < solve_bfs(lanes, 3).expanded


def test_benchmark_smoke():
    rows = run_benchmark(tiers=[(4, 3, 2)], seeds_per_tier=2)
    assert len(rows) == 4
    by_seed = {}
    for r in rows:
        by_seed.setdefault(r.seed, set()).add(r.min_moves)
    assert all(len(v) == 1 for v in by_seed.values())
    assert "| (4,3,2) |" in format_markdown(rows)


def test_cli_solve_with_astar(capsys):
    assert main(["solve", "ABC ABC ABC - -", "--algo", "astar"]) == 0
    assert "min moves : 8" in capsys.readouterr().out
