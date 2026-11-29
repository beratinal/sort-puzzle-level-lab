import random
from collections import deque

import pytest

from known_levels import KNOWN_LEVELS
from sortlab.engine import (
    IllegalMoveError,
    Move,
    apply_move,
    canonical,
    canonical_successors,
    format_state,
    goal_state,
    is_noop,
    is_solved,
    legal_moves,
    parse_state,
    random_deal,
    validate_level,
)


# ---------------------------------------------------------------- notation

def test_parse_and_format_round_trip():
    text = "AAB ABB - -"
    assert format_state(parse_state(text)) == text


def test_parse_values():
    assert parse_state("BA - AB") == ((1, 0), (), (0, 1))


@pytest.mark.parametrize("bad", ["", "ab -", "A1 -"])
def test_parse_rejects_bad_input(bad):
    with pytest.raises(ValueError):
        parse_state(bad)


# ---------------------------------------------------------------- validation

def test_validate_accepts_known_levels():
    for level in KNOWN_LEVELS:
        validate_level(parse_state(level.text), level.capacity)


@pytest.mark.parametrize(
    "text, capacity",
    [
        ("AAA BB -", 2),     # lane over capacity
        ("AB AB -", 3),      # wrong car count per color
        ("AC CA -", 2),      # colors not numbered 0..C-1
        ("- -", 2),          # no cars at all
    ],
)
def test_validate_rejects_bad_levels(text, capacity):
    with pytest.raises(ValueError):
        validate_level(parse_state(text), capacity)


# ---------------------------------------------------------------- moves

def test_legal_moves_basic():
    assert legal_moves(parse_state("AB BA -"), 2) == [Move(0, 2), Move(1, 2)]


def test_move_onto_same_color_with_room():
    state = parse_state("AB B -")
    assert Move(0, 1) in legal_moves(state, 2)


def test_no_move_onto_different_color_or_full_lane():
    state = parse_state("AB BA A")
    moves = legal_moves(state, 2)
    assert Move(0, 1) not in moves  # B onto A
    assert Move(1, 0) not in moves  # A onto B
    assert Move(2, 1) not in moves  # target full
    assert Move(1, 2) in moves      # A onto A with room


def test_no_move_from_empty_lane_or_to_itself():
    state = parse_state("AB BA -")
    moves = legal_moves(state, 2)
    assert all(m.src != 2 for m in moves)
    assert all(m.src != m.dst for m in moves)


def test_apply_move_moves_only_top_car_and_keeps_input():
    state = parse_state("AB BA -")
    new = apply_move(state, 2, Move(0, 2))
    assert new == parse_state("A BA B")
    assert state == parse_state("AB BA -")


def test_apply_move_rejects_illegal_move():
    with pytest.raises(IllegalMoveError):
        apply_move(parse_state("AB BA -"), 2, Move(0, 1))


# ---------------------------------------------------------------- solved / goal

@pytest.mark.parametrize(
    "text, capacity, expected",
    [("AA BB -", 2, True), ("A A BB", 2, False), ("AB BA -", 2, False)],
)
def test_is_solved(text, capacity, expected):
    assert is_solved(parse_state(text), capacity) is expected


def test_goal_state():
    assert goal_state(parse_state("AB BA -"), 2) == canonical(parse_state("AA BB -"))


# ---------------------------------------------------------------- canonical form

def test_canonical_ignores_lane_order_and_is_idempotent():
    a = parse_state("AB BA -")
    b = parse_state("- BA AB")
    assert canonical(a) == canonical(b)
    assert canonical(canonical(a)) == canonical(a)


def test_noop_detection():
    state = parse_state("AA A BBB -")
    assert is_noop(state, Move(1, 3))      # lone A onto the empty lane
    assert is_noop(state, Move(0, 1))      # AA -> A gives A, AA: same multiset
    assert not is_noop(state, Move(0, 3))  # AA -> empty lane changes the state


def test_equivalent_moves_are_merged():
    state = parse_state("AAB ABB - -")
    assert len(legal_moves(state, 3)) == 4
    assert len(canonical_successors(state, 3)) == 2


def test_stuck_state_has_only_a_noop():
    state = parse_state("A AB ABB CCC")
    assert legal_moves(state, 3) == [Move(2, 1)]
    assert is_noop(state, Move(2, 1))
    assert canonical_successors(state, 3) == []


def _reference_successors(state, capacity):
    return {
        canonical(apply_move(state, capacity, m))
        for m in legal_moves(state, capacity)
        if not is_noop(state, m)
    }


def test_fast_successors_match_reference_on_random_walks():
    """The optimized hot path must equal the readable reference everywhere we look."""
    rng = random.Random(1234)
    checked = 0
    for colors, capacity, empty in [(3, 3, 1), (3, 3, 2), (4, 4, 2), (5, 3, 2)]:
        for _ in range(10):
            state = random_deal(colors, capacity, empty, rng)
            for _ in range(30):
                fast = canonical_successors(state, capacity)
                assert len(fast) == len(set(fast))
                assert set(fast) == _reference_successors(state, capacity)
                checked += 1
                moves = [m for m in legal_moves(state, capacity) if not is_noop(state, m)]
                if not moves:
                    break
                state = apply_move(state, capacity, rng.choice(moves))
    assert checked > 300


def test_fast_successors_match_reference_on_canonical_states():
    state = canonical(parse_state("ABC ABC ABC - -"))
    seen, queue = {state}, deque([state])
    while queue:
        s = queue.popleft()
        succ = canonical_successors(s, 3)
        assert set(succ) == _reference_successors(s, 3)
        for t in succ:
            if t not in seen:
                seen.add(t)
                queue.append(t)
    assert len(seen) == 34  # matches the hand-verified reachable count


def test_goal_matches_is_solved_on_random_states():
    rng = random.Random(99)
    for _ in range(200):
        state = random_deal(3, 2, 2, rng)
        for _ in range(rng.randrange(8)):
            moves = legal_moves(state, 2)
            state = apply_move(state, 2, rng.choice(moves))
        assert (canonical(state) == goal_state(state, 2)) == is_solved(state, 2)


# ---------------------------------------------------------------- random deals

def test_random_deal_shape_and_counts():
    state = random_deal(5, 4, 2, random.Random(7))
    assert len(state) == 7
    assert all(len(lane) == 4 for lane in state[:5])
    assert state[5:] == ((), ())
    validate_level(state, 4)


def test_random_deal_is_reproducible():
    assert random_deal(5, 4, 2, random.Random(7)) == random_deal(5, 4, 2, random.Random(7))
