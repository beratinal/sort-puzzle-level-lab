import pytest

from known_levels import KNOWN_LEVELS
from sortlab.cli import main
from sortlab.engine import Move, canonical, is_solved, parse_state, replay
from sortlab.solver import SearchLimitExceeded, lift_path, solve_bfs


@pytest.mark.parametrize("level", KNOWN_LEVELS, ids=lambda lv: lv.name)
def test_known_min_moves(level):
    lanes = parse_state(level.text)
    result = solve_bfs(lanes, level.capacity)
    assert result.min_moves == level.min_moves
    if level.min_moves is not None:
        assert is_solved(replay(lanes, level.capacity, result.moves), level.capacity)


def test_deadlock_level_is_unsolvable_after_full_search():
    result = solve_bfs(parse_state("ABC ABC ABC -"), 3)
    assert result.solvable is False
    assert result.moves == ()
    assert result.generated == 6  # every reachable state was visited


def test_moves_use_original_lane_indices():
    """Canonical order would put the empty lane first; the client needs real indices."""
    lanes = parse_state("BA - AB")
    result = solve_bfs(lanes, 2)
    assert result.min_moves == 3
    assert result.moves[0].dst == 1  # the empty lane is lane 1 on screen
    assert is_solved(replay(lanes, 2, result.moves), 2)


def test_solver_is_deterministic():
    lanes = parse_state("ABC ABC ABC - -")
    assert solve_bfs(lanes, 3).moves == solve_bfs(lanes, 3).moves


def test_state_limit_raises():
    with pytest.raises(SearchLimitExceeded):
        solve_bfs(parse_state("ABC ABC ABC - -"), 3, max_states=2)


def test_lift_path_on_hand_written_path():
    lanes = parse_state("AB BA -")
    path = [
        canonical(lanes),
        canonical(parse_state("A BA B")),
        canonical(parse_state("AA B B")),
        canonical(parse_state("AA - BB")),
    ]
    assert lift_path(lanes, 2, path) == (Move(0, 2), Move(1, 0), Move(1, 2))


def test_already_solved_level():
    result = solve_bfs(parse_state("AA BB -"), 2)
    assert result.solvable and result.moves == ()


def test_invalid_level_is_rejected():
    with pytest.raises(ValueError):
        solve_bfs(parse_state("AB AB -"), 3)


def test_cli_solve(capsys):
    assert main(["solve", "AB BA -"]) == 0
    out = capsys.readouterr().out
    assert "min moves : 3" in out
    assert "lane 0 -> lane 2" in out


def test_cli_reports_unsolvable_and_invalid(capsys):
    assert main(["solve", "ABC ABC ABC -"]) == 1
    assert main(["solve", "AB AB -", "--capacity", "3"]) == 2
