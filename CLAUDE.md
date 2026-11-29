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
- `python/sortlab/` – level lab: engine, solver (BFS), astar, bench, metrics, generator, pack,
  analysis, cli. Tests in `python/tests`, venv in `python/.venv`.
- `unity-client/` – Unity 6 (6000.5.3f1) 2D URP project. Level pack: `Assets/StreamingAssets/levels.json`
  (written by `python -m sortlab pack`, never edited by hand).
  - `Assets/Scripts/Core` – asmdef `SortPuzzle.Core`, `noEngineReferences: true` (pure C# rules,
    GameSession, SolutionPlayer, StarRating, JSON DTOs + mapper). Mirrors `engine.py`.
  - `Assets/Scripts/Runtime` – asmdef `SortPuzzle.Runtime`: bootstrap (`RuntimeInitializeOnLoadMethod`),
    procedural sprites, BoardView, LevelController, uGUI + TextMeshPro UI.
  - `Assets/Tests/EditMode` – rule parity tests + replay of every level's optimal solution.
  - `Assets/Scenes/Main.unity` is intentionally empty: everything is built from code.
- `docs/` – generated charts, benchmark, analysis report, screenshots
- `notes/` – local only (gitignored): learning notes, project plan, architecture notes, personal instructions

## Commands
- Python tests: `python/.venv/Scripts/python.exe -m pytest` (run from `python/`)
- CLI: `python -m sortlab solve|metrics|generate|bench|pack|analyze` (run from `python/`)
- Unity tests (close the Editor first; never combine `-quit` with `-runTests`; check `total` in the XML):
  `Unity.exe -batchmode -nographics -projectPath unity-client -runTests -testPlatform EditMode
  -assemblyNames SortPuzzle.Tests.EditMode -testResults unity-client/TestResults-EditMode.xml -logFile unity-client/Logs/editmode-tests.log`
- Python 3.13 is used locally; code must stay compatible with Python 3.11+.

## Unity gotchas (verified in this project)
- Domain reload is disabled: no mutable statics; destroy runtime-created textures/materials.
- Only the new Input System is active: never use `UnityEngine.Input` or `StandaloneInputModule`.
- Sprites use the always-included `Sprites/Default` shader (URP sprite materials are editor-only references).
- Machine locale is tr-TR: format numbers with `CultureInfo.InvariantCulture`.

## Conventions
- Code, comments, commit messages, README and game UI text: English.
- Commit messages: short and meaningful (e.g. "Add BFS solver with canonical state hashing").
  No Co-Authored-By lines, no "Generated with Claude Code", no AI signatures of any kind.
- Each step ends with: run the code, run the tests, commit, push to `origin main`.
- Unity visuals are generated from code only; no third-party game names, logos or art.
- Unity layering: data model / game logic (pure C#) / view are separate classes.

## Personal working instructions (local file, not in the repo)
@notes/calisma-sekli.md
