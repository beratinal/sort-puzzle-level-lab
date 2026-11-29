"""Parameter sweep, parameter importance and charts for docs/.

- ``run_sweep``: balanced full-factorial sweep over colors x capacity x empty
  lanes, a few generated levels per cell, all metrics per level.
- ``parameter_importance``: eta squared (share of a metric's variance explained
  by grouping on one parameter). Model-free, handles non-linear effects, and
  comparable across parameters because the design is balanced.
- Charts are written with matplotlib's non-interactive Agg backend.
"""

from __future__ import annotations

import csv
import json
from dataclasses import asdict, dataclass, fields
from pathlib import Path
from typing import Dict, Iterable, List, Optional, Sequence, Tuple

import numpy as np

from .generator import GenerationError, generate_level
from .metrics import compute_metrics
from .pack import DEFAULT_PACK_PATH, detect_spikes, percentile_ranks

DOCS_DIR = Path(__file__).resolve().parents[2] / "docs"
COLORS_RANGE = (3, 4, 5, 6, 7, 8)
CAPACITY_RANGE = (3, 4)
EMPTY_RANGE = (1, 2, 3)
PARAMS = ("colors", "capacity", "empty")
METRICS = ("min_moves", "bot_win_rate", "dead_end_ratio", "branching_factor", "score")

# Validated categorical palette (fixed order) and ink colors.
SERIES = ("#2a78d6", "#eb6834", "#1baf7a", "#eda100", "#e87ba4", "#008300")
INK, INK_2, MUTED, GRID, AXIS, CRITICAL = "#0b0b0b", "#52514e", "#898781", "#e1e0d9", "#c3c2b7", "#d03b3b"
MARKERS = ("o", "s", "^", "D", "v", "P")


@dataclass(frozen=True)
class SweepRow:
    colors: int
    capacity: int
    empty: int
    seed: int
    attempts: int
    min_moves: int
    states: int
    branching_factor: float
    dead_end_ratio: float
    stuck_ratio: float
    bot_win_rate: float
    score: float = 0.0


# ---------------------------------------------------------------- sweep

def run_sweep(seeds_per_cell: int = 6, base_seed: int = 7000,
              colors: Iterable[int] = COLORS_RANGE, capacities: Iterable[int] = CAPACITY_RANGE,
              empties: Iterable[int] = EMPTY_RANGE) -> List[SweepRow]:
    rows = []
    cell = 0
    for c in colors:
        for k in capacities:
            for e in empties:
                for j in range(seeds_per_cell):
                    seed = base_seed + 100 * cell + j
                    try:
                        level = generate_level(c, k, e, seed, max_attempts=5000)
                    except GenerationError:
                        continue
                    m = compute_metrics(level.lanes, k, bot_seed=seed)
                    rows.append(SweepRow(c, k, e, seed, level.attempts, m.min_moves, m.states,
                                         m.branching_factor, m.dead_end_ratio, m.stuck_ratio,
                                         m.bot_win_rate))
                cell += 1
    return score_rows(rows)


def score_rows(rows: Sequence[SweepRow]) -> List[SweepRow]:
    """Same composite score as the level pack, ranked inside the sweep."""
    moves = percentile_ranks([r.min_moves for r in rows])
    fail = percentile_ranks([1 - r.bot_win_rate for r in rows])
    dead = percentile_ranks([r.dead_end_ratio for r in rows])
    out = []
    for r, m, f, d in zip(rows, moves, fail, dead):
        data = asdict(r)
        data["score"] = round(100 * (0.4 * m + 0.4 * f + 0.2 * d), 4)
        out.append(SweepRow(**data))
    return out


def write_csv(rows: Sequence[SweepRow], path: Path) -> None:
    names = [f.name for f in fields(SweepRow)]
    with open(path, "w", newline="", encoding="utf-8") as fh:
        writer = csv.DictWriter(fh, fieldnames=names, lineterminator="\n")
        writer.writeheader()
        for r in rows:
            writer.writerow(asdict(r))


def read_csv(path: Path) -> List[SweepRow]:
    types = {f.name: f.type for f in fields(SweepRow)}
    rows = []
    with open(path, newline="", encoding="utf-8") as fh:
        for raw in csv.DictReader(fh):
            rows.append(SweepRow(**{k: (int(v) if types[k] in ("int", int) else float(v))
                                    for k, v in raw.items()}))
    return rows


# ---------------------------------------------------------------- statistics

def eta_squared(groups: Sequence, values: Sequence[float]) -> float:
    """Between-group sum of squares / total sum of squares."""
    y = np.asarray(values, dtype=float)
    total = float(((y - y.mean()) ** 2).sum())
    if total == 0:
        return 0.0
    g = np.asarray(groups)
    between = sum(
        (g == key).sum() * (y[g == key].mean() - y.mean()) ** 2 for key in np.unique(g)
    )
    return float(between / total)


def parameter_importance(rows: Sequence[SweepRow], metric: str) -> List[Tuple[str, float]]:
    values = [getattr(r, metric) for r in rows]
    result = [(p, eta_squared([getattr(r, p) for r in rows], values)) for p in PARAMS]
    return sorted(result, key=lambda item: item[1], reverse=True)


def spearman_matrix(rows: Sequence[SweepRow], metrics: Sequence[str]) -> np.ndarray:
    ranked = np.array([percentile_ranks([getattr(r, m) for r in rows]) for m in metrics])
    return np.corrcoef(ranked)


# ---------------------------------------------------------------- charts

def _style(ax, title: str, xlabel: str, ylabel: str) -> None:
    ax.set_title(title, loc="left", fontsize=11, color=INK, pad=8)
    ax.set_xlabel(xlabel, color=INK_2, fontsize=9)
    ax.set_ylabel(ylabel, color=INK_2, fontsize=9)
    ax.grid(True, axis="y", color=GRID, linewidth=0.8)
    ax.set_axisbelow(True)
    for side in ("top", "right"):
        ax.spines[side].set_visible(False)
    for side in ("left", "bottom"):
        ax.spines[side].set_color(AXIS)
    ax.tick_params(colors=MUTED, labelsize=8.5)


def _new_figure(nrows: int, ncols: int, size: Tuple[float, float]):
    import matplotlib

    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    fig, axes = plt.subplots(nrows, ncols, figsize=size, squeeze=False)
    fig.patch.set_facecolor("#fcfcfb")
    for ax in axes.flat:
        ax.set_facecolor("#fcfcfb")
    return plt, fig, axes


def _save(plt, fig, path: Path) -> Path:
    fig.tight_layout()
    fig.savefig(path, dpi=150, facecolor=fig.get_facecolor())
    plt.close(fig)
    return path


def chart_metric_distributions(rows: Sequence[SweepRow], path: Path) -> Path:
    plt, fig, axes = _new_figure(2, 2, (10, 7))
    specs = [
        ("min_moves", "Optimal solution length", "moves", 20),
        ("bot_win_rate", "Random bot win rate", "share of 1000 games won", 20),
        ("dead_end_ratio", "Dead-end ratio", "share of reachable states", 20),
        ("branching_factor", "Branching factor", "distinct moves per state", 20),
    ]
    for ax, (metric, title, xlabel, bins) in zip(axes.flat, specs):
        ax.hist([getattr(r, metric) for r in rows], bins=bins, color=SERIES[0],
                edgecolor="#fcfcfb", linewidth=1.5)
        _style(ax, title, xlabel, "levels")
    fig.suptitle(f"Metric distributions across the parameter sweep ({len(rows)} levels)",
                 x=0.01, ha="left", fontsize=12, color=INK)
    return _save(plt, fig, path)


def chart_difficulty_curve(pack: dict, path: Path) -> Path:
    levels = pack["levels"]
    ids = [lv["id"] for lv in levels]
    scores = [lv["difficulty"] for lv in levels]
    # naive designer ordering: by board size (lanes, capacity, colors), then seed
    naive = sorted(levels, key=lambda lv: (lv["colors"] + lv["empty"], lv["capacity"], lv["colors"], lv["seed"]))
    naive_scores = [lv["difficulty"] for lv in naive]

    plt, fig, axes = _new_figure(1, 1, (10, 5))
    ax = axes[0][0]
    ideal = np.linspace(scores[0], scores[-1], len(scores))
    ax.plot(ids, ideal, color=MUTED, linewidth=1.2, linestyle="--", label="Linear target")
    ax.plot(ids, naive_scores, color=SERIES[1], linewidth=2, marker="s", markersize=5,
            label="Ordered by board size")
    ax.plot(ids, scores, color=SERIES[0], linewidth=2, marker="o", markersize=5,
            label="Data-driven ramp (exported pack)")
    for series, color in ((scores, SERIES[0]), (naive_scores, SERIES[1])):
        spikes = detect_spikes(series)
        if spikes:
            ax.scatter([ids[i] for i in spikes], [series[i] for i in spikes], s=110,
                       facecolors="none", edgecolors=CRITICAL, linewidths=2, zorder=5)
    naive_spikes = detect_spikes(naive_scores)
    ax.scatter([], [], s=110, facecolors="none", edgecolors=CRITICAL, linewidths=2,
               label=f"Spike (step > {2:.0f}x average step)")
    ax.annotate("pack", (ids[-1], scores[-1]), xytext=(6, 0), textcoords="offset points",
                color=INK_2, fontsize=9, va="center")
    ax.annotate("by size", (ids[-1], naive_scores[-1]), xytext=(6, 0), textcoords="offset points",
                color=INK_2, fontsize=9, va="center")
    _style(ax, f"Difficulty curve of the 30-level pack "
               f"(spikes: pack {len(detect_spikes(scores))}, size order {len(naive_spikes)})",
           "level", "difficulty score (0-100)")
    ax.set_xlim(0.5, len(ids) + 2.5)
    ax.legend(frameon=False, fontsize=8.5, labelcolor=INK_2, loc="upper left")
    return _save(plt, fig, path)


def _cell_means(rows, capacity, metric):
    out = {}
    for c in COLORS_RANGE:
        ys = []
        for e in EMPTY_RANGE:
            vals = [getattr(r, metric) for r in rows if (r.colors, r.capacity, r.empty) == (c, capacity, e)]
            ys.append(float(np.mean(vals)) if vals else np.nan)
        out[c] = ys
    return out


def chart_parameter_sensitivity(rows: Sequence[SweepRow], path: Path) -> Path:
    plt, fig, axes = _new_figure(2, 2, (11, 8))
    panels = [("bot_win_rate", "Bot win rate", 1.0), ("dead_end_ratio", "Dead-end ratio", 0.5)]
    for row_i, (metric, label, top) in enumerate(panels):
        for col_i, k in enumerate(CAPACITY_RANGE):
            ax = axes[row_i][col_i]
            for i, (c, ys) in enumerate(_cell_means(rows, k, metric).items()):
                # distinct marker shape per series = identity is never color alone
                ax.plot(EMPTY_RANGE, ys, color=SERIES[i], marker=MARKERS[i], markersize=7,
                        linewidth=2, label=f"{c} colors")
            _style(ax, f"{label} vs empty lanes (capacity {k})", "empty lanes (E)", label.lower())
            ax.set_xticks(EMPTY_RANGE)
            ax.set_xlim(0.85, 3.15)
            ax.set_ylim(-0.02 * top, top * 1.02)
    handles, labels = axes[0][0].get_legend_handles_labels()
    fig.legend(handles, labels, loc="upper right", ncol=6, frameon=False, fontsize=9,
               labelcolor=INK_2, bbox_to_anchor=(0.99, 0.985))
    fig.suptitle("How parameters change difficulty (means per cell)", x=0.01, ha="left",
                 fontsize=12, color=INK)
    fig.tight_layout(rect=(0, 0, 1, 0.95))
    fig.savefig(path, dpi=150, facecolor=fig.get_facecolor())
    plt.close(fig)
    return path


def chart_parameter_importance(importance: Dict[str, List[Tuple[str, float]]], path: Path) -> Path:
    plt, fig, axes = _new_figure(1, len(importance), (12, 3.6))
    names = {"colors": "colors\n(C)", "capacity": "capacity\n(K)", "empty": "empty lanes\n(E)"}
    titles = {"score": "Difficulty score", "min_moves": "Optimal moves",
              "bot_win_rate": "Bot win rate", "dead_end_ratio": "Dead-end ratio"}
    for ax, (metric, values) in zip(axes[0], importance.items()):
        ordered = sorted(values, key=lambda kv: PARAMS.index(kv[0]))
        labels = [names[p] for p, _ in ordered]
        heights = [v for _, v in ordered]
        bars = ax.bar(labels, heights, color=SERIES[0], width=0.6)
        for bar, h in zip(bars, heights):
            ax.annotate(f"{h:.2f}", (bar.get_x() + bar.get_width() / 2, h), xytext=(0, 3),
                        textcoords="offset points", ha="center", fontsize=8.5, color=INK_2)
        _style(ax, titles[metric], "", "eta² (variance explained)")
        ax.set_ylim(0, 1)
        ax.tick_params(axis="x", labelsize=8)
    fig.suptitle("Which parameter drives each metric? (eta squared)", x=0.01, ha="left",
                 fontsize=12, color=INK)
    return _save(plt, fig, path)


# ---------------------------------------------------------------- report

def importance_table(rows: Sequence[SweepRow]) -> Dict[str, List[Tuple[str, float]]]:
    return {m: parameter_importance(rows, m) for m in ("score", "min_moves", "bot_win_rate", "dead_end_ratio")}


def write_report(rows: Sequence[SweepRow], importance, path: Path) -> Path:
    corr_metrics = ("min_moves", "bot_win_rate", "dead_end_ratio", "branching_factor")
    corr = spearman_matrix(rows, corr_metrics)
    lines = ["# Analysis report", "",
             f"Full-factorial sweep: colors {COLORS_RANGE[0]}-{COLORS_RANGE[-1]}, capacity "
             f"{'/'.join(map(str, CAPACITY_RANGE))}, empty lanes {'/'.join(map(str, EMPTY_RANGE))}; "
             f"{len(rows)} generated levels. Raw data: `sweep.csv`.", "",
             "## Parameter importance (eta squared)", "",
             "| Metric | colors (C) | capacity (K) | empty lanes (E) |", "|---|---|---|---|"]
    for metric, values in importance.items():
        d = dict(values)
        lines.append(f"| {metric} | {d['colors']:.2f} | {d['capacity']:.2f} | {d['empty']:.2f} |")
    lines += ["", "## Spearman rank correlation between metrics", "",
              "| | " + " | ".join(corr_metrics) + " |", "|---" * (len(corr_metrics) + 1) + "|"]
    for name, row in zip(corr_metrics, corr):
        lines.append(f"| {name} | " + " | ".join(f"{v:+.2f}" for v in row) + " |")
    lines += ["", "## Cell means", "",
              "| C | K | E | levels | moves | bot win | dead ends | branching |", "|---|---|---|---|---|---|---|---|"]
    for c in COLORS_RANGE:
        for k in CAPACITY_RANGE:
            for e in EMPTY_RANGE:
                cell = [r for r in rows if (r.colors, r.capacity, r.empty) == (c, k, e)]
                if not cell:
                    continue
                lines.append(
                    f"| {c} | {k} | {e} | {len(cell)} | {np.mean([r.min_moves for r in cell]):.1f} "
                    f"| {np.mean([r.bot_win_rate for r in cell]):.2f} "
                    f"| {np.mean([r.dead_end_ratio for r in cell]):.3f} "
                    f"| {np.mean([r.branching_factor for r in cell]):.2f} |")
    lines += ["", "Note: E=1 levels are conditioned on solvability; many random E=1 deals are "
              "unsolvable and were rejected by the generator."]
    path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
    return path


def run_analysis(docs_dir: Path = DOCS_DIR, seeds_per_cell: int = 6, reuse_sweep: bool = False,
                 pack_path: Optional[Path] = DEFAULT_PACK_PATH, rows: Optional[Sequence[SweepRow]] = None) -> list:
    docs_dir.mkdir(parents=True, exist_ok=True)
    csv_path = docs_dir / "sweep.csv"
    if rows is None:
        rows = read_csv(csv_path) if reuse_sweep and csv_path.exists() else run_sweep(seeds_per_cell)
    write_csv(rows, csv_path)
    importance = importance_table(rows)
    outputs = [
        csv_path,
        chart_metric_distributions(rows, docs_dir / "metric_distributions.png"),
        chart_parameter_sensitivity(rows, docs_dir / "parameter_sensitivity.png"),
        chart_parameter_importance(importance, docs_dir / "parameter_importance.png"),
        write_report(rows, importance, docs_dir / "analysis.md"),
    ]
    if pack_path is not None and Path(pack_path).exists():
        pack = json.loads(Path(pack_path).read_text(encoding="utf-8"))
        outputs.append(chart_difficulty_curve(pack, docs_dir / "difficulty_curve.png"))
    return outputs
