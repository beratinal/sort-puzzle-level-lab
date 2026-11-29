"""Puzzle engine: state representation, rules and canonicalization.

Conventions
-----------
- A *color* is an int ``0..C-1``.
- A *lane* is a tuple of colors from bottom to top; the top car is ``lane[-1]``.
- A *state* is a tuple of lanes. The concrete order of lanes is the on-screen order.
- Lane order does not change the puzzle, so search code works on the
  *canonical* form: the same lanes, sorted. Every permutation of the same lanes
  maps to one canonical state.

Text notation (tests and CLI): lanes separated by spaces, letters are colors
bottom -> top, ``-`` is an empty lane. Example: ``"AAB ABB - -"``.
"""

from __future__ import annotations

import random
from collections import Counter
from typing import NamedTuple, Sequence, Tuple

Color = int
Lane = Tuple[int, ...]
State = Tuple[Lane, ...]


class Move(NamedTuple):
    """Move the top car of lane ``src`` onto lane ``dst`` (indices of the concrete layout)."""

    src: int
    dst: int


class IllegalMoveError(ValueError):
    """Raised when a move breaks the rules."""


# ---------------------------------------------------------------- notation

_EMPTY = "-"


def parse_state(text: str) -> State:
    """Parse ``"AB BA -"`` into ``((0, 1), (1, 0), ())``."""
    lanes = []
    for token in text.split():
        if token == _EMPTY:
            lanes.append(())
            continue
        if not token.isalpha() or not token.isupper():
            raise ValueError(f"invalid lane token: {token!r}")
        lanes.append(tuple(ord(ch) - ord("A") for ch in token))
    if not lanes:
        raise ValueError("empty level description")
    return tuple(lanes)


def format_state(state: State) -> str:
    """Inverse of :func:`parse_state`."""
    return " ".join(
        "".join(chr(ord("A") + c) for c in lane) if lane else _EMPTY for lane in state
    )


# ---------------------------------------------------------------- validation

def validate_level(state: State, capacity: int) -> None:
    """Raise ``ValueError`` unless ``state`` is a valid level for ``capacity``.

    Valid means: no lane exceeds capacity, every color has exactly ``capacity``
    cars and colors are numbered ``0..C-1``.
    """
    if capacity < 1:
        raise ValueError("capacity must be >= 1")
    for i, lane in enumerate(state):
        if len(lane) > capacity:
            raise ValueError(f"lane {i} holds {len(lane)} cars, capacity is {capacity}")
    counts = Counter(car for lane in state for car in lane)
    if not counts:
        raise ValueError("level has no cars")
    if sorted(counts) != list(range(len(counts))):
        raise ValueError(f"colors must be numbered 0..C-1, got {sorted(counts)}")
    wrong = {c: n for c, n in counts.items() if n != capacity}
    if wrong:
        raise ValueError(f"every color needs exactly {capacity} cars, got {wrong}")
    # Note: with C*K cars and lanes of capacity K, N >= C holds automatically.


# ---------------------------------------------------------------- rules

def canonical(state: State) -> State:
    """Lane-order independent form: lanes sorted lexicographically."""
    return tuple(sorted(state))


def is_legal(state: State, capacity: int, move: Move) -> bool:
    src, dst = move
    if src == dst or not (0 <= src < len(state)) or not (0 <= dst < len(state)):
        return False
    source, target = state[src], state[dst]
    if not source:
        return False
    if not target:
        return True
    return target[-1] == source[-1] and len(target) < capacity


def legal_moves(state: State, capacity: int) -> list[Move]:
    """All legal moves in src-then-dst order, *including* no-ops.

    No-ops are legal game moves (the Unity client allows them); search code
    filters them with :func:`is_noop`.
    """
    moves = []
    for src in range(len(state)):
        for dst in range(len(state)):
            move = Move(src, dst)
            if is_legal(state, capacity, move):
                moves.append(move)
    return moves


def is_noop(state: State, move: Move) -> bool:
    """True if the move leaves the canonical state unchanged.

    A move turns lanes {X+c, Y} into {X, Y+c}. The two lane multisets are equal
    exactly when X == Y. Examples: a lone car moved onto an empty lane, or the
    top car of [.., c, c] moved onto [.., c] with the same lower part.
    """
    return state[move.src][:-1] == state[move.dst]


def apply_move(state: State, capacity: int, move: Move) -> State:
    """Return the new state; the input is never modified."""
    if not is_legal(state, capacity, move):
        raise IllegalMoveError(f"illegal move {move} in {format_state(state)}")
    src, dst = move
    lanes = list(state)
    car = lanes[src][-1]
    lanes[src] = lanes[src][:-1]
    lanes[dst] = lanes[dst] + (car,)
    return tuple(lanes)


def replay(state: State, capacity: int, moves: Sequence[Move]) -> State:
    """Apply moves one by one with full validation (reference for Unity parity)."""
    for move in moves:
        state = apply_move(state, capacity, Move(*move))
    return state


def is_solved(state: State, capacity: int) -> bool:
    """Every lane is empty or full with a single color."""
    return all(
        not lane or (len(lane) == capacity and lane.count(lane[0]) == capacity)
        for lane in state
    )


def goal_state(state: State, capacity: int) -> State:
    """The unique canonical solved state reachable in principle from ``state``.

    Canonicalization collapses every solved layout into this one state, so
    search can use ``state == goal`` as its goal test.
    """
    colors = sorted({car for lane in state for car in lane})
    empty = len(state) - len(colors)
    return canonical(tuple((c,) * capacity for c in colors) + ((),) * empty)


def canonical_successors(state: State, capacity: int) -> list[State]:
    """Distinct canonical successor states, no-ops excluded (search hot path).

    Equivalent moves (e.g. onto any of several empty lanes) produce the same
    canonical state and are merged. Order is deterministic (dict insertion).
    """
    out: dict[State, None] = {}
    for src, source in enumerate(state):
        if not source:
            continue
        car = source[-1]
        rest = source[:-1]
        for dst, target in enumerate(state):
            if dst == src:
                continue
            if target and (target[-1] != car or len(target) >= capacity):
                continue
            if rest == target:  # no-op
                continue
            new = list(state)
            new[src] = rest
            new[dst] = target + (car,)
            new.sort()
            out[tuple(new)] = None
    return list(out)


# ---------------------------------------------------------------- random deals

def random_deal(colors: int, capacity: int, empty: int, rng: random.Random) -> State:
    """Shuffle C*K cars into C full lanes followed by E empty lanes (concrete order)."""
    if colors < 1 or capacity < 1 or empty < 0:
        raise ValueError("colors and capacity must be >= 1, empty must be >= 0")
    cars = [c for c in range(colors) for _ in range(capacity)]
    rng.shuffle(cars)
    lanes = [tuple(cars[i * capacity:(i + 1) * capacity]) for i in range(colors)]
    return tuple(lanes) + ((),) * empty
