"""Tiny levels with hand-verified facts, shared by several test modules.

min_moves is None for unsolvable levels. Proofs are in the learning notes.
"""

from typing import NamedTuple, Optional


class KnownLevel(NamedTuple):
    name: str
    text: str
    capacity: int
    min_moves: Optional[int]
    heuristic: int
    reachable: int


KNOWN_LEVELS = [
    KnownLevel("swap2", "AB BA -", 2, 3, 2, 6),
    KnownLevel("same_bottom", "AB AB -", 2, 3, 3, 5),
    KnownLevel("two_empties", "AAB ABB - -", 3, 4, 4, 15),
    KnownLevel("triple_stack", "ABC ABC ABC - -", 3, 8, 8, 34),
    KnownLevel("cycle3", "AB BC CA -", 2, 4, 3, 11),
    KnownLevel("deadlock", "ABC ABC ABC -", 3, None, 8, 6),
    KnownLevel("solved", "AA BB -", 2, 0, 0, 3),
    KnownLevel("regression", "ABA BAB -", 3, 6, 4, 13),
]
