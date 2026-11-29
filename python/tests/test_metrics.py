import random

import pytest

from known_levels import KNOWN_LEVELS
from sortlab.cli import main
from sortlab.engine import parse_state, random_deal
from sortlab.metrics import (
    branching_factor,
    compute_metrics,
    dead_end_ratio,
    distances_to_goal,
    explore,
    random_bot,
    stuck_ratio,
)
from sortlab.solver import SearchLimitExceeded, solve_bfs


@pytest.mark.parametrize("level", KNOWN_LEVELS, ids=lambda lv: lv.name)
def test_reachable_counts_and_distance(level):
    graph = explore(parse_state(level.text), level.capacity)
    assert len(graph.states) == level.reachable
    dist = distances_to_goal(graph)
    expected = -1 if level.min_moves is None else level.min_moves
    assert dist[0] == expected


def test_swap2_exact_metrics():
    graph = explore(parse_state("AB BA -"), 2)
    dist = distances_to_goal(graph)
    assert branching_factor(graph) == pytest.approx(1.2)
    assert dead_end_ratio(dist) == 0.0
    assert stuck_ratio(graph) == 0.0


def test_deadlock_exact_metrics():
    graph = explore(parse_state("ABC ABC ABC -"), 3)
    dist = distances_to_goal(graph)
    assert graph.goal is None
    assert dead_end_ratio(dist) == 1.0
    assert stuck_ratio(graph) == pytest.approx(1 / 6)
    assert branching_factor(graph) == pytest.approx(1.0)


def test_cycle3_branching_and_no_dead_ends():
    graph = explore(parse_state("AB BC CA -"), 2)
    assert branching_factor(graph) == pytest.approx(1.2)
    assert dead_end_ratio(distances_to_goal(graph)) == 0.0


def test_bot_forced_line():
    graph = explore(parse_state("AB BA -"), 2)
    assert random_bot(graph, trials=50, move_cap=3).win_rate == 1.0
    capped = random_bot(graph, trials=50, move_cap=2)
    assert capped.wins == 0 and capped.capped == 50


def test_bot_gets_stuck_on_deadlock():
    graph = explore(parse_state("ABC ABC ABC -"), 3)
    result = random_bot(graph, trials=20, move_cap=10)
    assert result.wins == 0 and result.stuck == 20


def test_bot_is_deterministic():
    lanes = random_deal(5, 3, 2, random.Random(3))
    graph = explore(lanes, 3)
    assert random_bot(graph, move_cap=40, seed=9) == random_bot(graph, move_cap=40, seed=9)


def test_dead_ends_agree_with_solver():
    rng = random.Random(11)
    for _ in range(5):
        graph = explore(random_deal(3, 3, 1, rng), 3)
        dist = distances_to_goal(graph)
        for state, d in zip(graph.states, dist):
            assert (d >= 0) == solve_bfs(state, 3).solvable


def test_compute_metrics_matches_solver():
    rng = random.Random(21)
    for _ in range(10):
        lanes = random_deal(rng.randint(3, 5), 3, 2, rng)
        m = compute_metrics(lanes, 3, bot_trials=50)
        assert m.min_moves == solve_bfs(lanes, 3).min_moves
        assert 0.0 <= m.bot_win_rate <= 1.0
        assert m.bot_move_cap == 5 * m.min_moves


def test_compute_metrics_rejects_unsolvable():
    with pytest.raises(ValueError):
        compute_metrics(parse_state("ABC ABC ABC -"), 3)


def test_state_limit():
    with pytest.raises(SearchLimitExceeded):
        explore(parse_state("ABC ABC ABC - -"), 3, max_states=5)


def test_cli_metrics(capsys):
    assert main(["metrics", "AB BC CA -"]) == 0
    out = capsys.readouterr().out
    assert "min moves        : 4" in out
    assert "bot win rate" in out
