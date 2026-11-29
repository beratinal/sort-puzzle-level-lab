# Sort Puzzle Level Lab

Generate sort-puzzle levels, **prove** they are solvable, **measure** their difficulty with
data, and play them in a Unity 6 client.

A level designer's question - *"is this level fair, and is it harder than the previous one?"* -
answered with a solver, an exhaustive state-space analysis and a data-driven difficulty curve
instead of gut feeling.

> 🕹️ **[Play it in your browser](https://beratinal.github.io/sort-puzzle-level-lab/)** (WebGL, ~60 MB download)

| Playing level 1 (invalid move shake, 3 stars) | "Show solution": the proven optimum, step by step |
| --- | --- |
| ![Gameplay](docs/gameplay.gif) | ![Solution playback](docs/solution.gif) |

| Level select | Level 30 (8 colors, 10 lanes) | Level complete |
| --- | --- | --- |
| ![Level select](docs/screenshot-menu.png) | ![Level 30](docs/screenshot-level30.png) | ![Complete](docs/screenshot-complete.png) |

---

## The puzzle
- **N lanes**, each with capacity **K**; **C colors** with exactly K cars per color.
- At the start, C lanes are full and **E lanes are empty** (N = C + E).
- A move takes the **top car** of a lane and drops it onto an empty lane, or onto a car of
  the same color in a lane that still has room.
- The level is solved when every lane is either a full single-color lane or empty.

## Architecture

![System overview](docs/diagrams/architecture.png)

<details><summary>Same view as a Mermaid diagram</summary>

```mermaid
flowchart LR
    subgraph PY["Python level lab (python/sortlab)"]
        ENG["engine<br/>rules, canonical states"]
        BFS["solver (BFS)<br/>optimal path + lifting"]
        AST["astar<br/>admissible heuristic"]
        MET["metrics<br/>state graph, dead ends,<br/>random bot"]
        GEN["generator<br/>seeded, solvable"]
        PACK["pack<br/>difficulty score, ramp,<br/>spike detection"]
        ANA["analysis<br/>sweep, eta², charts"]
        ENG --> BFS --> AST
        ENG --> MET
        AST --> GEN --> PACK
        MET --> PACK
        MET --> ANA
    end
    JSON[("levels.json<br/>StreamingAssets")]
    DOCS[("docs/<br/>charts + reports")]
    subgraph UN["Unity 6 client (unity-client)"]
        CORE["SortPuzzle.Core<br/>pure C#: Rules, GameSession,<br/>SolutionPlayer, StarRating"]
        RT["SortPuzzle.Runtime<br/>bootstrap, procedural view,<br/>input, UI"]
        TEST["EditMode tests<br/>rule parity + replay of<br/>all 30 optimal solutions"]
        RT --> CORE
        TEST --> CORE
    end
    PACK --> JSON --> RT
    JSON --> TEST
    ANA --> DOCS
```

</details>

![Level pipeline](docs/diagrams/pipeline.png)

The same rules exist twice - `engine.py` and `Rules.cs` - and the EditMode tests prove they
agree: the C# tests mirror the Python tests case by case, and every optimal solution found by
the Python solver is replayed with the C# rules and must finish in exactly the optimal number
of moves.

## Difficulty metrics

| Metric | Definition |
| --- | --- |
| **Min moves** | Length of an optimal solution (BFS / A*). |
| **Branching factor** | Mean number of *distinct* useful moves per reachable non-solved state (lane-order symmetries and no-op moves removed). |
| **Dead-end ratio** | Share of reachable states from which the goal can no longer be reached. Computed exactly by a reverse BFS from the goal over the full state graph (retrograde analysis). |
| **Random bot win rate** | A player that picks uniformly among distinct moves; 1000 seeded games, a game is lost when stuck or after 5 x optimal moves. |
| **Difficulty score** | `100 x (0.4 P(min moves) + 0.4 P(1 - bot win rate) + 0.2 P(dead-end ratio))`, where P is the percentile rank inside the candidate pool. |

Exact numbers are possible because the reachable state space is small once states are
canonicalized: even 8 colors x 4 cars with 3 empty lanes stays below ~500k states.

**Solver speed** ([docs/benchmark.md](docs/benchmark.md)): A* with an admissible, consistent
heuristic expands up to ~150x fewer states than BFS and returns the same optimum on every level.

## Results

### Difficulty curve of the 30-level pack
![Difficulty curve](docs/difficulty_curve.png)

### What drives difficulty
![Parameter sensitivity](docs/parameter_sensitivity.png)
![Parameter importance](docs/parameter_importance.png)

### Metric distributions (216-level sweep)
![Metric distributions](docs/metric_distributions.png)

Full tables: [docs/analysis.md](docs/analysis.md) · raw data: [docs/sweep.csv](docs/sweep.csv)

## Key findings
1. **Color count drives overall difficulty** (eta² = 0.52 on the score, 0.61 on solution length).
   Capacity is a distant second.
2. **Empty lanes control risk, not length.** The number of empty lanes explains 61% of the
   variance in dead ends but only 3% of solution length. With one empty lane, 6-43% of reachable
   states are dead ends; with three, none are.
3. **More freedom is not always easier.** Going from 1 to 2 empty lanes makes levels much easier
   for an unguided player, but going from 2 to 3 makes the random bot *worse*: there are no traps,
   but there is so much room to wander that it runs out of moves.
4. **Long is not the same as hard.** One-empty-lane levels are short but punishing; the difficulty
   score therefore combines length, failure rate and dead ends.
5. **Ordering by board size creates spikes.** The same 30 levels ordered by lane count produce
   11 difficulty spikes; the data-driven ramp produces none.

## How a level designer would use this
1. **Generate candidates** for a target board: `python -m sortlab generate --colors 6 --capacity 4 --empty 2 --seed 42`
   prints the layout, its optimal solution and all metrics.
2. **Check a hand-made level**: `python -m sortlab metrics "ABCD BDCA CADB DBAC - -"` tells you whether
   it is solvable, how long the optimum is and how punishing it is (dead ends, bot win rate).
3. **Tune the knobs with the findings**: add colors to make a level longer, remove an empty lane
   to make mistakes costly, keep the third empty lane for "relaxing" levels.
4. **Build a pack**: `python -m sortlab pack` generates ~200 candidates, scores them and picks a
   smooth 30-level ramp. The spike detector flags any level whose step up is more than twice
   the average step - useful when a designer reorders levels by hand.
5. **Play it**: open the Unity project and press Play; "Show solution" replays the proven optimum.

## Design decisions

1. **Offline level lab, lightweight game client.** All the heavy work (generating, solving and
   scoring levels) happens in Python before the game runs. Unity only reads one file,
   `levels.json`. This keeps the game simple and fast, and it is close to how real studios
   separate level tools from the game itself.

2. **Canonical states.** The order of the lanes does not change the puzzle, so I sort the lanes
   before hashing a state. This removes up to N! duplicate states from the search and turns
   "is it solved?" into a single equality check.

3. **BFS as the source of truth, A\* for speed.** BFS always finds the shortest solution, so I
   use it as the reference. A\* with an admissible and consistent heuristic finds the same
   optimum while expanding up to ~150x fewer states. The benchmark checks that both return the
   same result on every level.

4. **Exact metrics instead of sampling.** After canonicalization, even the largest boards stay
   below ~500k reachable states. That is small enough to analyze the full state graph, so dead
   ends are counted exactly with a reverse BFS from the goal, not estimated.

5. **Rank-based difficulty score.** Solution length, bot win rate and dead-end ratio use
   different units and have skewed distributions. Converting each one to a percentile rank
   before combining them stops a single outlier from dominating, and the weights (40/40/20)
   can be read directly as shares of influence.

6. **Bot move cap = 5 x optimal.** The random bot's win rate depends heavily on how many moves
   it is allowed. I tie the cap to each level's optimal solution so that levels of different
   sizes are compared fairly, and I export the cap with the pack.

7. **Data-driven ramp with spike detection.** I order the pack by difficulty score instead of
   board size. Any level whose step up is more than twice the average step is flagged as a
   spike, which also helps when a designer reorders levels by hand.

8. **The proof travels with the level.** Every exported level carries its optimal solution.
   Unity can replay it with "Show solution", and the tests can verify it.

9. **Pure C# rules, tested against Python.** The game rules live in an assembly that cannot
   reference UnityEngine, so they are easy to unit test. The EditMode tests mirror the Python
   tests and replay all 30 optimal solutions with the C# rules, which proves both engines agree.

10. **Everything generated from code, accessible by default.** The scene file is empty and all
    sprites are drawn with signed-distance functions, so the project has no art dependencies.
    The palette is colorblind-friendly (Okabe-Ito) and every color also has its own symbol.

## Getting started

### Python level lab (Python 3.11+)
```bash
cd python
python -m venv .venv
.venv/Scripts/activate        # Windows; use `source .venv/bin/activate` elsewhere
pip install -r requirements.txt
python -m pytest              # 118 tests

python -m sortlab solve "ABC ABC ABC - -"      # optimal solution (A* by default)
python -m sortlab metrics "AB BC CA -"         # difficulty metrics of one level
python -m sortlab bench --out ../docs/benchmark.md
python -m sortlab pack                         # writes unity-client/Assets/StreamingAssets/levels.json
python -m sortlab analyze                      # sweep + charts into docs/
```
Level text notation: lanes separated by spaces, letters are colors from bottom to top, `-` is an empty lane.

### Unity client (Unity 6000.5)
Open `unity-client/` in Unity Hub and press **Play** - the scene is built entirely from code.
Controls: tap/click a lane to pick up its top car, tap another lane to drop it. `Ctrl+Z` undo, `R` restart, `Esc` menu.

Build the WebGL version (published to the `gh-pages` branch):
```bash
Unity -batchmode -quit -projectPath unity-client -buildTarget WebGL -executeMethod BuildScripts.BuildWebGL
```

Run the EditMode tests headless (84 tests):
```bash
Unity -batchmode -nographics -projectPath unity-client -runTests -testPlatform EditMode \
      -testResults TestResults-EditMode.xml
```

## Repository layout
| Folder | Contents |
| --- | --- |
| `python/sortlab/` | `engine`, `solver`, `astar`, `bench`, `metrics`, `generator`, `pack`, `analysis`, `cli` |
| `python/tests/` | pytest suite (hand-verified tiny levels, exhaustive heuristic checks, pack contract) |
| `unity-client/Assets/Scripts/Core/` | Pure C# rules, session, solution player, JSON mapping |
| `unity-client/Assets/Scripts/Runtime/` | Bootstrap, procedural board view, input, UI |
| `unity-client/Assets/Tests/EditMode/` | Rule parity and level pack replay tests |
| `docs/` | Charts, benchmark and analysis reports |

All visuals are generated from code; no third-party game names, logos or art are used.
