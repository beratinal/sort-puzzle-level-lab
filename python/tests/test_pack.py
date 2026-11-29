import json

import pytest

from sortlab.engine import Move, canonical, is_solved, replay
from sortlab.generator import generate_level
from sortlab.metrics import LevelMetrics
from sortlab.pack import (
    DEFAULT_PACK_PATH,
    Candidate,
    build_pack,
    detect_spikes,
    percentile_ranks,
    score_candidates,
    select_ramp,
    star_thresholds,
)


@pytest.mark.parametrize("opt, expected", [(10, (10, 15)), (7, (7, 11)), (1, (1, 2))])
def test_star_thresholds(opt, expected):
    assert star_thresholds(opt) == expected


def test_percentile_ranks_with_ties():
    assert percentile_ranks([10, 20, 20, 30]) == [0.0, 0.5, 0.5, 1.0]


def _fake(seed, moves, win, dead):
    level = generate_level(3, 3, 2, seed=seed % 5)
    m = LevelMetrics(moves, 10, 2.0, dead, 0.0, win, 5 * moves, 1000)
    return Candidate(level, m)


def test_score_is_monotone_in_each_metric():
    base = [_fake(i, 10 + i, 0.5, 0.01 * i) for i in range(6)]
    harder = list(base)
    harder[0] = _fake(0, 100, 0.0, 0.5)  # make candidate 0 harder on every metric
    assert score_candidates(harder)[0].score > score_candidates(base)[0].score


def test_select_ramp_is_non_decreasing_and_sized():
    pool = score_candidates([_fake(i, 5 + i % 17, (i * 37 % 100) / 100, (i % 7) / 50) for i in range(60)])
    ramp = select_ramp(pool, 20)
    scores = [c.score for c in ramp]
    assert len(ramp) == 20
    assert scores == sorted(scores)


def test_select_ramp_needs_enough_candidates():
    with pytest.raises(ValueError):
        select_ramp([_fake(0, 5, 0.5, 0.0)], 3)


def test_detect_spikes():
    assert detect_spikes([0, 1, 2, 3, 10, 11, 12]) == [4]
    assert detect_spikes([0, 1, 2, 3, 4, 5]) == []


def _no_nested_lists(value):
    if isinstance(value, list):
        return all(not isinstance(v, list) and _no_nested_lists(v) for v in value)
    if isinstance(value, dict):
        return all(_no_nested_lists(v) for v in value.values())
    return True


@pytest.fixture(scope="module")
def small_pack(tmp_path_factory):
    path = tmp_path_factory.mktemp("pack") / "levels.json"
    pack = build_pack(size=4, tiers=[(3, 3, 2), (4, 3, 2)], seeds_per_tier=3, out_path=path)
    return pack, path


def test_pack_file_is_unity_friendly(small_pack):
    pack, path = small_pack
    data = json.loads(path.read_text(encoding="utf-8"))
    assert data == pack
    assert _no_nested_lists(data)
    assert "params" not in json.dumps(data)  # reserved C# keyword
    assert {"version", "generator", "levels", "scoreWeights"} <= data.keys()


def test_pack_levels_are_valid(small_pack):
    pack, _ = small_pack
    levels = pack["levels"]
    assert [lv["id"] for lv in levels] == list(range(1, len(levels) + 1))
    starts = set()
    for lv in levels:
        lanes = tuple(tuple(lane["cars"]) for lane in lv["lanes"])
        moves = [Move(m["from"], m["to"]) for m in lv["solution"]]
        assert is_solved(replay(lanes, lv["capacity"], moves), lv["capacity"])
        assert lv["optimalMoves"] == len(moves)
        assert (lv["stars"]["three"], lv["stars"]["two"]) == star_thresholds(len(moves))
        assert len(lanes) == lv["colors"] + lv["empty"]
        starts.add((lv["capacity"], canonical(lanes)))
    assert len(starts) == len(levels)
    scores = [lv["difficulty"] for lv in levels]
    assert scores == sorted(scores)


def test_pack_is_byte_identical_across_builds(small_pack, tmp_path):
    _, path = small_pack
    other = tmp_path / "again.json"
    build_pack(size=4, tiers=[(3, 3, 2), (4, 3, 2)], seeds_per_tier=3, out_path=other)
    assert other.read_bytes() == path.read_bytes()


def test_default_path_points_into_unity():
    assert DEFAULT_PACK_PATH.as_posix().endswith("unity-client/Assets/StreamingAssets/levels.json")
