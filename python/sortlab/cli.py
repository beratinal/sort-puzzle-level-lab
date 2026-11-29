"""Command line interface: ``python -m sortlab <command> ...``."""

from __future__ import annotations

import argparse
import sys
from typing import Optional, Sequence

from .engine import format_state, parse_state


def _cmd_solve(args: argparse.Namespace) -> int:
    from .bench import ALGORITHMS

    lanes = parse_state(args.level)
    capacity = args.capacity or max(len(lane) for lane in lanes)
    result = ALGORITHMS[args.algo](lanes, capacity)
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
    solve.add_argument("--algo", choices=["bfs", "astar"], default="astar")
    solve.set_defaults(func=_cmd_solve)

    bench = sub.add_parser("bench", help="compare BFS and A* on random levels")
    bench.add_argument("--seeds", type=int, default=5, help="random levels per tier")
    bench.add_argument("--out", help="also write the Markdown table to this file")
    bench.set_defaults(func=_cmd_bench)
    return parser


def _cmd_bench(args: argparse.Namespace) -> int:
    from pathlib import Path

    from .bench import format_markdown, run_benchmark

    rows = run_benchmark(seeds_per_tier=args.seeds)
    by_level: dict = {}
    for r in rows:
        by_level.setdefault((r.colors, r.capacity, r.empty, r.seed), set()).add(r.min_moves)
    if any(len(v) != 1 for v in by_level.values()):
        print("error: BFS and A* disagree on a minimum move count", file=sys.stderr)
        return 1
    table = format_markdown(rows)
    print(table)
    if args.out:
        Path(args.out).write_text(table, encoding="utf-8", newline="\n")
    return 0


def main(argv: Optional[Sequence[str]] = None) -> int:
    args = build_parser().parse_args(argv)
    try:
        return args.func(args)
    except ValueError as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 2
