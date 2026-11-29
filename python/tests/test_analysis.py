import random

import pytest

from sortlab.analysis import (
    SweepRow,
    eta_squared,
    parameter_importance,
    read_csv,
    run_analysis,
    run_sweep,
    write_csv,
)
from sortlab.pack import build_pack


def test_eta_squared_detects_the_driving_parameter():
    rng = random.Random(0)
    e = [rng.choice([1, 2, 3]) for _ in range(300)]
    c = [rng.choice([3, 4, 5]) for _ in range(300)]
    y = [10 * x for x in e]
    assert eta_squared(e, y) == pytest.approx(1.0)
    assert eta_squared(c, y) < 0.05


def test_eta_squared_constant_values():
    assert eta_squared([1, 2, 3], [5, 5, 5]) == 0.0


@pytest.fixture(scope="module")
def tiny_sweep():
    return run_sweep(seeds_per_cell=2, colors=(3, 4), capacities=(3,), empties=(1, 2))


def test_sweep_rows(tiny_sweep):
    assert len(tiny_sweep) >= 6
    assert all(0 <= r.score <= 100 for r in tiny_sweep)


def test_importance_is_sorted(tiny_sweep):
    values = [v for _, v in parameter_importance(tiny_sweep, "bot_win_rate")]
    assert values == sorted(values, reverse=True)


def test_csv_round_trip(tiny_sweep, tmp_path):
    path = tmp_path / "sweep.csv"
    write_csv(tiny_sweep, path)
    assert read_csv(path) == tiny_sweep


def test_run_analysis_writes_charts(tiny_sweep, tmp_path):
    pack_path = tmp_path / "levels.json"
    build_pack(size=4, tiers=[(3, 3, 2), (4, 3, 2)], seeds_per_tier=3, out_path=pack_path)
    outputs = run_analysis(tmp_path, rows=tiny_sweep, pack_path=pack_path)
    names = {p.name for p in outputs}
    assert {"metric_distributions.png", "parameter_sensitivity.png", "parameter_importance.png",
            "difficulty_curve.png", "analysis.md", "sweep.csv"} <= names
    assert all(p.stat().st_size > 0 for p in outputs)
