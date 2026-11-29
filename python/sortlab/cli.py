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

    metrics = sub.add_parser("metrics", help="difficulty metrics of a level")
    metrics.add_argument("level", help='level text, e.g. "AB BC CA -"')
    metrics.add_argument("--capacity", type=int, help="lane capacity (default: longest lane)")
    metrics.set_defaults(func=_cmd_metrics)

    gen = sub.add_parser("generate", help="generate a solvable level from a seed")
    gen.add_argument("--colors", type=int, required=True)
    gen.add_argument("--capacity", type=int, required=True)
    gen.add_argument("--empty", type=int, required=True)
    gen.add_argument("--seed", type=int, default=0)
    gen.add_argument("--min-moves", type=int, help="reject shorter levels (default 2*colors)")
    gen.set_defaults(func=_cmd_generate)

    pack = sub.add_parser("pack", help="build the level pack and export it to Unity")
    pack.add_argument("--size", type=int, default=30)
    pack.add_argument("--seeds", type=int, default=12, help="candidate seeds per tier")
    pack.add_argument("--base-seed", type=int, default=2025)
    pack.add_argument("--out", help="output path (default: Unity StreamingAssets/levels.json)")
    pack.set_defaults(func=_cmd_pack)

    analyze = sub.add_parser("analyze", help="parameter sweep, charts and report into docs/")
    analyze.add_argument("--seeds", type=int, default=6, help="levels per parameter cell")
    analyze.add_argument("--reuse-sweep", action="store_true", help="re-render from docs/sweep.csv")
    analyze.add_argument("--docs", help="output folder (default: repo docs/)")
    analyze.set_defaults(func=_cmd_analyze)

    bench = sub.add_parser("bench", help="compare BFS and A* on random levels")
    bench.add_argument("--seeds", type=int, default=5, help="random levels per tier")
    bench.add_argument("--out", help="also write the Markdown table to this file")
    bench.set_defaults(func=_cmd_bench)
    return parser


def _print_metrics(m) -> None:
    print(f"min moves        : {m.min_moves}")
    print(f"reachable states : {m.states}")
    print(f"branching factor : {m.branching_factor:.3f}")
    print(f"dead-end ratio   : {m.dead_end_ratio:.4f}")
    print(f"stuck ratio      : {m.stuck_ratio:.4f}")
    print(f"bot win rate     : {m.bot_win_rate:.3f}  ({m.bot_trials} trials, cap {m.bot_move_cap} moves)")


def _cmd_metrics(args: argparse.Namespace) -> int:
    from .metrics import compute_metrics

    lanes = parse_state(args.level)
    capacity = args.capacity or max(len(lane) for lane in lanes)
    print(f"level            : {format_state(lanes)}  (capacity {capacity})")
    _print_metrics(compute_metrics(lanes, capacity))
    return 0


def _cmd_generate(args: argparse.Namespace) -> int:
    from .generator import GenerationError, generate_level
    from .metrics import compute_metrics

    try:
        level = generate_level(args.colors, args.capacity, args.empty, args.seed,
                               min_moves=args.min_moves)
    except GenerationError as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1
    print(f"level            : {format_state(level.lanes)}  (seed {level.seed}, "
          f"{level.attempts} attempt(s))")
    _print_metrics(compute_metrics(level.lanes, level.capacity))
    print("solution         : " + ", ".join(f"{m.src}->{m.dst}" for m in level.solution))
    return 0


def _cmd_pack(args: argparse.Namespace) -> int:
    from pathlib import Path

    from .pack import DEFAULT_PACK_PATH, build_pack

    out = Path(args.out) if args.out else DEFAULT_PACK_PATH
    pack = build_pack(size=args.size, seeds_per_tier=args.seeds, base_seed=args.base_seed,
                      out_path=out)
    print(f"{'id':>3} {'C,K,E':>7} {'moves':>5} {'win':>6} {'dead':>6} {'score':>6}")
    for lv in pack["levels"]:
        m = lv["metrics"]
        params = f"{lv['colors']},{lv['capacity']},{lv['empty']}"
        flag = "  SPIKE" if lv["spike"] else ""
        print(f"{lv['id']:>3} {params:>7} {lv['optimalMoves']:>5} {m['botWinRate']:>6.3f} "
              f"{m['deadEndRatio']:>6.3f} {lv['difficulty']:>6.1f}{flag}")
    print(f"wrote {out}")
    return 0


def _cmd_analyze(args: argparse.Namespace) -> int:
    from pathlib import Path

    from .analysis import DOCS_DIR, run_analysis

    docs = Path(args.docs) if args.docs else DOCS_DIR
    for path in run_analysis(docs, seeds_per_cell=args.seeds, reuse_sweep=args.reuse_sweep):
        print(f"wrote {path}")
    return 0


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
