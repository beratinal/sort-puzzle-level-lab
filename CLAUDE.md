# Sort Puzzle Level Lab

A level lab for Car Sort / Ball Sort style sorting puzzles: generate levels, prove
they are solvable, measure their difficulty with data, and play them in Unity.
Target audience: level design and product teams at mobile puzzle studios.

## Game rules (Python and C# must implement exactly these)
- N lanes, each with capacity K. C colors, exactly K cars per color. N = C + E:
  at the start C lanes are full and E lanes are empty.
- A move takes the **single top car** of a lane and puts it on a target lane if the
  target is empty, or its top car has the same color and it has free space.
- Solved when every lane is either full with a single color or completely empty.
- Lane order does not matter: states are canonicalized (lanes sorted) for search.

## Folder layout
- `python/` – level lab (package `sortlab`, tests in `python/tests`, venv in `python/.venv`)
- `unity-client/` – Unity 6 (6000.5.3f1) 2D project; level pack JSON lives in
  `unity-client/Assets/StreamingAssets/`
- `docs/` – generated charts and documentation assets
- `notes/` – local only (gitignored): learning notes, project plan, personal instructions

## Commands
- Tests: `python/.venv/Scripts/python.exe -m pytest` (run from `python/`)
- Python 3.13 is used locally; code must stay compatible with Python 3.11+.

## Conventions
- Code, comments, commit messages, README and game UI text: English.
- Commit messages: short and meaningful (e.g. "Add BFS solver with canonical state hashing").
  No Co-Authored-By lines, no "Generated with Claude Code", no AI signatures of any kind.
- Each step ends with: run the code, run the tests, commit, push to `origin main`.
- Unity visuals are generated from code only; no third-party game names, logos or art.
- Unity layering: data model / game logic (pure C#) / view are separate classes.

## Personal working instructions (local file, not in the repo)
@notes/calisma-sekli.md
