# Sort Puzzle Level Lab

Generate sort-puzzle levels, **prove** they are solvable, **measure** their difficulty
with data, and play them in a Unity client.

> Work in progress. Sections below will be filled in as the project grows.

## The puzzle
- N lanes, each with capacity K; C colors with exactly K cars per color.
- At the start, C lanes are full and E lanes are empty (N = C + E).
- A move takes the top car of a lane and drops it onto an empty lane or onto a car of
  the same color that still has room.
- The level is solved when every lane is either a full single-color lane or empty.

## Repository layout
| Folder | Contents |
| --- | --- |
| `python/` | Level lab: engine, solvers (BFS, A*), metrics, generator, level pack export |
| `unity-client/` | Unity 6 2D client that plays the exported level pack |
| `docs/` | Charts and analysis output |

## Getting started (Python 3.11+)
```bash
cd python
python -m venv .venv
.venv/Scripts/activate        # Windows; use `source .venv/bin/activate` elsewhere
pip install -r requirements.txt
python -m pytest
```

Solve a level (lanes bottom -> top, `-` = empty lane):
```bash
python -m sortlab solve "ABC ABC ABC - -"
# min moves : 8
#     1. lane 0 -> lane 3
#     ...
```
