from collections import Counter

import pytest

from sortlab.cli import main
from sortlab.engine import is_solved, parse_state, replay
from sortlab.generator import GenerationError, generate_level, has_complete_lane


def test_same_arguments_give_the_same_level():
    assert generate_level(5, 4, 2, seed=7) == generate_level(5, 4, 2, seed=7)


def test_different_seeds_give_different_levels():
    layouts = {generate_level(4, 3, 2, seed=s).lanes for s in range(5)}
    assert len(layouts) >= 2


@pytest.mark.parametrize("params", [(4, 3, 2), (5, 4, 2), (4, 3, 1), (6, 3, 3)])
def test_level_invariants(params):
    colors, capacity, empty = params
    level = generate_level(colors, capacity, empty, seed=3)
    lanes = level.lanes
    assert len(lanes) == colors + empty
    assert all(len(lane) == capacity for lane in lanes[:colors])
    assert all(lane == () for lane in lanes[colors:])
    assert Counter(car for lane in lanes for car in lane) == {c: capacity for c in range(colors)}
    assert not has_complete_lane(lanes, capacity)
    assert level.min_moves >= 2 * colors
    assert is_solved(replay(lanes, capacity, level.solution), capacity)


def test_has_complete_lane():
    assert has_complete_lane(parse_state("AAA BCB - "), 3)
    assert not has_complete_lane(parse_state("AAB ABB - -"), 3)


def test_impossible_threshold_raises():
    with pytest.raises(GenerationError):
        generate_level(3, 3, 2, seed=0, min_moves=999, max_attempts=5)


@pytest.mark.parametrize("args", [(1, 3, 2), (3, 1, 2), (3, 3, 0)])
def test_bad_arguments(args):
    with pytest.raises(ValueError):
        generate_level(*args, seed=0)


def test_cli_generate(capsys):
    assert main(["generate", "--colors", "4", "--capacity", "3", "--empty", "2", "--seed", "1"]) == 0
    out = capsys.readouterr().out
    assert "solution" in out and "bot win rate" in out
