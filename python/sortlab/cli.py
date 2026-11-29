"""Command line interface: ``python -m sortlab <command> ...``."""

from __future__ import annotations

import argparse
import sys
from typing import Optional, Sequence

from .engine import format_state, parse_state


def _cmd_solve(args: argparse.Namespace) -> int:
    from .solver import solve_bfs

    lanes = parse_state(args.level)
    capacity = args.capacity or max(len(lane) for lane in lanes)
    result = solve_bfs(lanes, capacity)
    print(f"level     : {format_state(lanes)}  (capacity {capacity})")
    print(f"expanded  : {result.expanded} states, stored {result.generated}")
    if not result.solvable:
        print("result    : UNSOLVABLE")
        return 1
    print(f"min moves : {result.min_moves}")
    for i, move in enumerate(result.moves, 1):
        print(f"  {i:>3}. lane {move.src} -> lane {move.dst}")
    return 0


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(prog="sortlab", description="Sort Puzzle Level Lab")
    sub = parser.add_subparsers(dest="command", required=True)

    solve = sub.add_parser("solve", help="find an optimal solution for a level")
    solve.add_argument("level", help='level text, e.g. "AB BA -" (bottom -> top, - = empty)')
    solve.add_argument("--capacity", type=int, help="lane capacity (default: longest lane)")
    solve.set_defaults(func=_cmd_solve)
    return parser


def main(argv: Optional[Sequence[str]] = None) -> int:
    args = build_parser().parse_args(argv)
    try:
        return args.func(args)
    except ValueError as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 2
