# Sort Puzzle Level Lab

A level-design toolkit for sort puzzles in the style of Car Sort and Ball Sort. It generates levels,
proves that each one can be solved, measures how hard it really is, and ships the result to a
Unity 6 game that runs in the browser.

[Play it in the browser](https://beratinal.github.io/sort-puzzle-level-lab/) ·
[Results](#6-results-what-the-data-says) ·
[Architecture](#3-how-it-works) ·
[Run it locally](#12-getting-started) ·
[Türkçe özet](#türkçe-özet)

| Playing level 1 (invalid move shake, 3 stars) | "Show solution": the proven optimum, step by step |
| --- | --- |
| ![Gameplay](docs/gameplay.gif) | ![Solution playback](docs/solution.gif) |

---

## Overview

- Problem: in sort puzzles, a level that cannot be solved, or a sudden jump in difficulty,
  makes players quit. Studios usually find these problems late: in playtests or in live data.
- What I built: an offline "level lab" in Python that creates levels, proves each one is
  solvable with a search algorithm, and measures its difficulty with four exact metrics. It then
  picks a smooth 30-level progression and exports it to a Unity game.
- Why the results can be trusted: every exported level carries its own optimal solution. The Unity
  game replays all 30 solutions with its own C# rules in automated tests (84 Unity tests,
  118 Python tests), so both sides provably follow the same rules.
- What the data shows: the number of colors decides how *long* a level is; the number of
  empty lanes decides how *punishing* it is. Ordering the same 30 levels by board size creates
  11 difficulty spikes; the data-driven order creates none.
- Stack: Python 3.11+ (BFS, A\*, state-graph analysis, matplotlib) · Unity 6 (URP 2D, pure C#
  core, everything generated from code) · WebGL on GitHub Pages.

## Table of contents
1. [Why this project exists](#1-why-this-project-exists)
2. [The puzzle in one minute](#2-the-puzzle-in-one-minute)
3. [How it works](#3-how-it-works)
4. [The core ideas, explained](#4-the-core-ideas-explained)
5. [Measuring difficulty](#5-measuring-difficulty)
6. [Results: what the data says](#6-results-what-the-data-says)
7. [Key findings](#7-key-findings)
8. [The Unity game](#8-the-unity-game)
9. [How a level designer would use this](#9-how-a-level-designer-would-use-this)
10. [Quality: how every claim is verified](#10-quality-how-every-claim-is-verified)
11. [Design decisions](#11-design-decisions)
12. [Getting started](#12-getting-started)
13. [Limitations and next steps](#13-limitations-and-next-steps)
14. [Türkçe özet](#türkçe-özet)

---

## 1. Why this project exists

I started this project because level difficulty in puzzle games is often judged by feel. I wanted
to see how far proof and measurement can go before a single player sees a level.

Mobile puzzle studios ship hundreds of levels, and level quality directly drives retention.
Two failures are especially expensive:

1. Broken levels. A level with no solution is the worst possible player experience. It is
   rare, but with random generation it *will* happen unless every level is checked.
2. Difficulty spikes. A level that is suddenly much harder than the one before is a classic
   churn point. Spikes are easy to create by accident, for example by ordering levels by board
   size, which "looks" like a good proxy for difficulty but is not.

Goals and how I measured them:

| Goal | How it is measured | Result |
| --- | --- | --- |
| Every shipped level is solvable | Each level ships with an optimal solution that is replayed by the game's own rules | 30 / 30 levels replay to a solved board in exactly the optimal number of moves |
| Difficulty is measured, not guessed | Four metrics computed on the *complete* state space of each level | Exact values, under 1 s per level (the largest pack level has 23,816 reachable states) |
| A smooth progression | Automatic spike detection on the difficulty curve | 0 spikes in the shipped pack (vs. 11 when the same levels are ordered by board size) |
| Fast iteration for designers | Time to build a new pack | About 8 s for ~200 candidates; full 216-level analysis in about 40 s |
| A demo anyone can open | Browser build | [Live WebGL build](https://beratinal.github.io/sort-puzzle-level-lab/) |

Out of scope: monetisation, boosters and art. I focused on the part of level design that can be
made exact, which is solvability and difficulty.

## 2. The puzzle in one minute

colored cars sit in parking lanes. You move one car at a time; a car can only
park on an empty lane or on top of a car of the same color. Sort every color into its own lane.

Rules (identical in Python and C#):
- There are N lanes, each holding at most K cars. There are C colors with exactly K cars each.
- At the start, C lanes are full and E lanes are empty (so N = C + E).
- A move takes the top car of a lane and puts it onto an empty lane, or onto a car of the
  same color in a lane that still has room.
- The level is solved when every lane is either full with one color, or empty.

Notation used in this README. A level is written lane by lane, bottom to top, with one letter
per color; `-` is an empty lane. For example, `CBB BAA ACC -` means: lane 0 has C at the bottom
and two Bs on top, lane 1 is B-A-A, lane 2 is A-C-C, and lane 3 is empty.

### Scenario A: a perfect game (level 1, 7 moves)

This is the optimal solution the lab found for level 1. It is also what "Show solution" plays in
the game:

| Move | Action | Board after the move |
| --- | --- | --- |
| start | | `CBB BAA ACC -` |
| 1 | lane 2 → lane 3 | `CBB BAA AC C` |
| 2 | lane 2 → lane 3 | `CBB BAA A CC` |
| 3 | lane 1 → lane 2 | `CBB BA AA CC` |
| 4 | lane 1 → lane 2 | `CBB B AAA CC` |
| 5 | lane 0 → lane 1 | `CB BB AAA CC` |
| 6 | lane 0 → lane 1 | `C BBB AAA CC` |
| 7 | lane 0 → lane 3 | `- BBB AAA CCC` solved, 3 stars |

### Scenario B: an invalid move

The player lifts the top A from lane 1 and taps lane 2, whose top car is a C. The move is
illegal, so the car shakes and drops back (see the GIF above). The move counter does not change.

### Scenario C: the silent trap (level 23)

Level 23 (`BBCD ADCC DBDB AACA -`, 4 colors, one empty lane) has four possible opening moves.
Three of them already make the level impossible to win. The game does not tell the player;
they can keep moving for a long time before they realise they are stuck. The lab finds these
traps exactly, which is what the dead-end ratio metric measures (21% of all reachable
positions in this level are dead ends). Level 18 is similar: 3 of its 5 opening moves lose.

### Scenario D: a mistake you can recover from (level 30)

Level 30 (8 colors, 10 lanes, two empty lanes) has 16 possible opening moves and none of them
is fatal. Some of them cost extra moves, though: the best openings need 31 moves in total,
while the worst need 35. Two empty lanes give the player room to fix mistakes. This is why the
number of empty lanes, not board size, controls how punishing a level feels.

### Scenario E: undo, restart, show solution

- Undo takes back the last move and lowers the move counter by one.
- Restart returns to the starting board.
- Show solution resets the level and animates the proven optimum, one move at a time. No stars
  are awarded for a shown solution.
- Stars: 3 stars for the optimal move count, 2 stars for up to 1.5 × optimal, 1 star for any
  solve. The thresholds come from the level file, so a designer can tune them per level.

## 3. How it works

a Python "level lab" does all the heavy thinking offline and writes one file,
`levels.json`. The Unity game only reads that file and plays it. Tests on the Unity side
replay every solution to prove both sides agree.

![System overview](docs/diagrams/architecture.png)

The components, from left to right:

| # | Component | Plain-language role | Technical detail |
| --- | --- | --- | --- |
| 1 | Level generator | Deals random boards and keeps only good ones | Seeded `random.Random`; rejection sampling; rejects unsolvable, too short, or already-sorted boards |
| 2 | BFS + A\* solver | Finds the shortest possible solution, which also proves the level is solvable | Search over canonical states; A\* with an admissible, consistent heuristic |
| 3 | Difficulty metrics | Measures how hard and how punishing a level is | Builds the full reachable state graph; reverse BFS for dead ends; 1,000 random-bot games |
| 4 | Pack builder | Picks 30 levels that get harder smoothly | Percentile-rank score, linear target ramp, spike detection |
| 5 | Analysis | Answers "which parameter makes levels hard?" | 216-level full-factorial sweep, eta², charts in `docs/` |
| 6 | levels.json | The contract between the lab and the game | JsonUtility-friendly schema; each level includes its optimal solution |
| 7 | SortPuzzle.Core | The game rules, written a second time in C# | Pure C# assembly that cannot reference UnityEngine |
| 8 | SortPuzzle.Runtime | Everything you see and touch in the game | Built from code at start-up: procedural sprites, input, UI |
| 9 | EditMode tests | Proof that the game and the lab agree | Mirror the Python rule tests and replay all 30 solutions |

### The level pipeline, step by step

![Level pipeline](docs/diagrams/pipeline.png)

1. Deal. Shuffle C × K cars into C full lanes and add E empty lanes. The shuffle is seeded,
   so the same seed always gives the same board.
2. Prove. Run A\*. If there is no solution, or the solution is shorter than 2 × C moves (too
   easy), or a lane is already sorted, throw the board away and deal again (the dashed loop).
3. Measure. Enumerate every position reachable from the start and compute the four metrics
   in [section 5](#5-measuring-difficulty).
4. Score. Turn the metrics into one difficulty score from 0 to 100.
5. Select ramp. From about 200 candidates, choose 30 levels whose scores follow a straight
   line from easiest to hardest.
6. Spike check. Flag any level whose difficulty jumps more than twice the average step.
7. Export. Write `levels.json` with the board, the optimal solution, star thresholds and all
   metrics for every level.
8. Verify in C#. Unity's EditMode tests replay every solution with the C# rules.
9. Play. The game loads the file and the player plays; "Show solution" plays step 7's proof.

## 4. The core ideas, explained

### 4.1 Canonical states: one puzzle, many screens

swapping two lanes on screen does not change the puzzle. The lab sorts the lanes
before it remembers a position, so it never solves the same puzzle twice.

![Canonical states](docs/diagrams/canonical.png)

A position is stored as a tuple of lanes, and each lane is a tuple of colors (bottom → top).
Tuples are immutable and hashable, so "have I seen this position?" is an O(1) average lookup in
a Python `dict`. Before hashing, the lanes are sorted: `tuple(sorted(lanes))`. All N! lane
orders of the same position collapse into one *canonical* state.

Two side effects make the rest of the system simpler:
- There is exactly one goal state. "Is it solved?" becomes one equality check against it.
- The search space becomes small. Even the largest boards tested (8 colors × 4 cars with
  3 empty lanes) stay below ~500,000 reachable states. That is small enough to analyse *every*
  position exactly instead of sampling.

The search also removes no-op moves, for example moving a lone car from one lane onto an
empty lane, which only "renames" the lanes. These moves are still legal in the game; they are only
filtered out for search and for metrics, so they do not inflate the numbers.

Path lifting. The solver works on sorted lanes, but the game needs real, on-screen lane
indices. After the search, the canonical path is "lifted" back: starting from the real board, the
lab picks, at each step, the real move that leads to the next canonical state. A test with a
deliberately unsorted board makes sure the exported moves point to the right lanes.

### 4.2 BFS and A\*: proving the shortest solution

BFS checks every position 1 move away, then 2 moves away, and so on, so the
first solution it finds is guaranteed to be the shortest. A\* reaches the same answer much
faster by first trying the moves that look most promising.

- BFS (breadth-first search) is the reference. Every move costs 1, so the first time BFS
  reaches the goal, the path is optimal. If BFS runs out of positions without reaching the goal,
  the level is *proven* unsolvable.
- A\* orders the search by *f = g + h*: moves made so far (g) plus an estimate of the
  moves still needed (h). The heuristic h counts cars that *must* move at least once:
  1. every car that sits above a car of a different color in its lane, and
  2. for each color that forms the bottom of several lanes, the cars in all of those bottom runs
     except the largest one. Only one lane can keep that color at its base.

  Each move moves exactly one car, and the two groups never overlap, so h never overestimates
  (admissible) and changes by at most 1 per move (consistent). This guarantees A\* still
  returns the optimum. Both properties were verified on every reachable state of every possible
  starting board for three small board sizes, not only argued on paper.

Benchmark ([full table](docs/benchmark.md), 5 random levels per tier):

| Board (colors, capacity, empty lanes) | Optimal moves | BFS: positions explored | A\*: positions explored | A\* speed-up |
| --- | --- | --- | --- | --- |
| 4, 3, 2 | 8.0 | 131 | 10 | 2.7× |
| 6, 3, 2 | 13.4 | 736 | 36 | 6.1× |
| 7, 4, 2 | 26.8 | 9,617 | 543 | 9.3× |
| 8, 3, 3 | 18.0 | 20,132 | 32 | 114× |
| 8, 4, 3 | 27.6 | 256,642 | 1,684 | 77× (3.2 s → 42 ms) |

Both algorithms returned the same minimum on every level. With one empty lane the state space is
so small that A\* has no advantage, which is itself a useful finding.

### 4.3 Retrograde analysis: finding every trap

to know which positions are lost, start from the solved board and walk the
moves backwards. Every position you never reach is a dead end.

The lab builds the complete graph of reachable positions, reverses all edges and runs BFS from
the goal (the same idea as chess endgame tablebases). This labels every position with its
exact distance to the goal, and positions that cannot reach the goal get the label "dead end".
A dead end does not have to be a position with no moves left: in many dead ends the player can
still move around for a long time, which is exactly what makes them dangerous.

## 5. Measuring difficulty

"hard" has several meanings. A level can be *long*, it can be *easy to get lost
in*, or it can be *full of traps*. The lab measures each meaning separately, then combines
them into one score.

| Metric | What it means for a player | How it is computed |
| --- | --- | --- |
| Optimal moves | How long the level is, even when played perfectly | A\* / BFS shortest path |
| Branching factor | How many sensible choices the player has per position | Mean number of distinct successor positions (no-ops and lane-order duplicates removed) over all reachable non-solved positions |
| Dead-end ratio | How many positions are already lost: the "trap density" | Share of reachable positions that cannot reach the goal (retrograde BFS) |
| Random-bot win rate | How forgiving the level is for a player without a plan | 1,000 seeded games by a bot that picks a random sensible move; it loses when stuck or after 5 × optimal moves |

Difficulty score (0–100):

```text
difficulty = 100 × ( 0.4 × P(optimal moves) + 0.4 × P(1 − bot win rate) + 0.2 × P(dead-end ratio) )
```

`P(x)` is the percentile rank of x among all candidate levels: 0 means "lowest in the pool",
1 means "highest". Ranks are used because the metrics have different units and very skewed
distributions. With raw values, one extreme level would compress everyone else. With ranks,
the weights read naturally as shares of influence: 40% length, 40% failure rate, 20% traps.
Branching factor is reported but not scored, because it mostly mirrors the number of empty
lanes, which the dead-end ratio already captures (rank correlation −0.78).

*Example:* a level whose length is in the 90th percentile, whose bot failure rate is in the 80th
percentile and whose trap density is in the 50th percentile scores
100 × (0.4 × 0.9 + 0.4 × 0.8 + 0.2 × 0.5) = 78.

Why the bot move cap matters. The bot's win rate depends heavily on how many moves it is
allowed. A cap of 2 × optimal makes almost every 4-car level look impossible, and 10 × optimal
makes small levels look trivial. The cap is tied to each level's optimum (5 ×) so that levels of
different sizes are compared fairly, and the cap is exported with every level.

## 6. Results: what the data says

The shipped pack follows a smooth curve. Colors make levels longer, empty lanes make them safer,
and ordering levels by board size alone creates spikes.

All charts are generated by `python -m sortlab analyze` from a balanced sweep of 216 levels:
6 color counts (3–8) × 2 capacities (3, 4) × 3 empty-lane counts (1–3) × 6 seeds each.
Raw data: [`docs/sweep.csv`](docs/sweep.csv) · tables: [`docs/analysis.md`](docs/analysis.md).

### 6.1 The difficulty curve of the 30-level pack

![Difficulty curve](docs/difficulty_curve.png)

How to read it. The x-axis is the level number and the y-axis is the difficulty score. The
dashed line is the ideal straight ramp. Red circles mark spikes: steps more than twice as
large as the average step.

What it shows.
- The blue line is the shipped pack. It sits almost exactly on the ideal ramp, from 5.3 to 94.3,
  with 0 spikes.
- The orange line uses the *same 30 levels*, ordered the way a designer might order them by
  intuition: by board size (number of lanes, then capacity, then colors). It produces 11 spikes
  and repeated drops: level 4 (score 73) is followed by levels scoring 18, 15 and 11, and level 16
  (score 85) is harder than every level from 17 to 24.

Takeaway: board size is a poor proxy for difficulty. A small board with one empty lane can be
much harder than a big board with two.

### 6.2 How each parameter changes difficulty

![Parameter sensitivity](docs/parameter_sensitivity.png)

How to read it. Each panel plots a metric against the number of empty lanes (E). Each line
is one color count; the marker shape identifies it as well as the color. Left panels use lanes of
capacity 3 and right panels capacity 4. Values are averages of 6 generated levels per point.

What it shows.
- Dead ends (bottom row) fall sharply as empty lanes are added. With one empty lane, 6–43% of
  all reachable positions are traps, depending on the number of colors. With two empty lanes it is
  under 7%, and with three it is zero.
- Bot win rate (top row) is not monotonic. Going from 1 to 2 empty lanes helps a lot: for
  example, 5 colors with capacity 3 jumps from 0.19 to 0.88. Going from 2 to 3 empty lanes makes
  the bot *worse* (0.88 → 0.47). There are no traps any more, but there is so much freedom that an
  unguided player wanders and runs out of moves.
- Capacity 4 is harder across the board. Taller lanes mean more buried cars and longer solutions.

### 6.3 Which parameter matters most?

![Parameter importance](docs/parameter_importance.png)

How to read it. Eta squared (η²) is the share of a metric's variation that is explained by
grouping levels on one parameter. 0 means the parameter tells you nothing, and 1 means it explains
everything. The sweep is balanced (every combination appears equally often), so the bars can be
compared directly.

What it shows.

| Metric | Colors (C) | Capacity (K) | Empty lanes (E) | Reading |
| --- | --- | --- | --- | --- |
| Difficulty score | 0.52 | 0.20 | 0.15 | Colors dominate overall difficulty |
| Optimal moves | 0.61 | 0.25 | 0.03 | Colors set the length; empty lanes barely matter |
| Bot win rate | 0.26 | 0.24 | 0.18 | All three matter; no single knob controls forgiveness |
| Dead-end ratio | 0.10 | 0.00 | 0.61 | Empty lanes alone control the traps |

### 6.4 Distributions across 216 levels

![Metric distributions](docs/metric_distributions.png)

What it shows.
- Optimal solution length is right-skewed: 80% of levels need 8–28 moves, and the longest needs 43.
- Bot win rate covers the whole 0–1 range. That makes it a useful, non-saturated signal.
- Dead-end ratio is exactly zero for 90 of the 216 levels (every E = 3 level and many E = 2
  levels) and close to zero for most others, with a long tail reaching 52%. This skew is why the
  score uses ranks.
- Branching factor forms three clear clusters (about 1.6, 3.3 and 5.2). They match one, two and
  three empty lanes almost exactly, which is why it is not part of the score.

Metric correlations (Spearman): longer levels are harder for the bot (−0.73), and trap
density goes down when branching goes up (−0.78). The three scored metrics are related but not
redundant, so each one adds information.

## 7. Key findings

1. Colors control length, empty lanes control risk. Colors explain 61% of the variation in
   solution length; empty lanes explain 61% of the variation in trap density. A designer can tune
   the two feelings independently: add a color for a "longer" level, remove an empty lane for a
   "riskier" one.
2. One empty lane is a different game. With E = 1, up to 43% of positions are dead ends, and in
   some levels 3 out of 4 opening moves already lose. These levels feel short but punishing.
3. More freedom is not always easier. A third empty lane removes every trap but lowers the
   random-bot win rate. "Easy" levels for real players probably need guidance (a visible good first
   move) more than extra space. This is a hypothesis worth A/B testing.
4. Long does not mean hard. Length and trap density are only moderately correlated (+0.48). A
   difficulty score based on length alone would misorder many levels.
5. Intuitive ordering creates spikes. The same 30 levels ordered by board size produce 11
   spikes; the data-driven order produces none.

## 8. The Unity game

the game is a thin, clean client. The rules live in a separate pure C# layer that
is tested against Python. Everything on screen, including the scene, the sprites and the UI, is
created from code when you press Play.

| Level select | Level 30 (8 colors, 10 lanes) | Level complete |
| --- | --- | --- |
| ![Level select](docs/screenshot-menu.png) | ![Level 30](docs/screenshot-level30.png) | ![Complete](docs/screenshot-complete.png) |

Layers (assembly definitions):
- `SortPuzzle.Core` is pure C# and is compiled with `noEngineReferences: true`, so it *cannot*
  use Unity. It holds the rules (`Rules`), a play session with selection and undo history
  (`GameSession`), the solution player (`SolutionPlayer`), star rating, and JSON validation. It maps
  one-to-one to the Python engine.
- `SortPuzzle.Runtime` holds the bootstrap, the procedural board view, input, UI (uGUI +
  TextMeshPro) and the level controller.
- `SortPuzzle.Tests.EditMode` references Core only and runs headless in batch mode.

### What happens when you tap a lane

![Tap sequence](docs/diagrams/tap-sequence.png)

The model changes first and synchronously: `GameSession.Tap` returns a `TapResult` (Selected,
Deselected, Moved, Rejected). The view only animates that result. Fast taps can therefore never
leave the screen and the game state out of sync. One `BoardLayout` object both places the sprites
and converts a tap position into a lane index, so drawing and hit-testing can never disagree.

### Screens and phases

![Game states](docs/diagrams/states.png)

### Engineering notes
- Scene built from code. `[RuntimeInitializeOnLoadMethod]` creates a composition root
  (`GameRoot`) that builds the camera, event system, canvas, screens and board. The scene file is empty.
- Procedural art. Rounded cars and lanes are 9-sliced textures drawn with a signed-distance
  function; stars and symbols use point-in-polygon tests with 4×4 supersampling. No image assets.
- Accessible by default. The car colors use the colorblind-friendly Okabe–Ito palette, and every
  color has its own symbol (circle, square, triangle…), so color is never the only cue.
- Platform-safe. The level file is loaded with `UnityWebRequest`, which works in the editor, on
  desktop and in WebGL. Numbers are formatted with the invariant culture, because a Turkish system
  locale would otherwise print `3.2` as `3,2`.
- Unity 6 specifics handled. The new Input System only (`InputSystemUIInputModule`), domain
  reload disabled (no mutable statics), sprites on the always-included `Sprites/Default` shader so
  builds look identical to the editor, and a `link.xml` so WebGL code stripping keeps the JSON model.
- Web build. Uncompressed, because GitHub Pages cannot send the `Content-Encoding` headers that
  Unity's Brotli/Gzip builds need. The canvas scales to the window height at a 9:16 ratio.

## 9. How a level designer would use this

The workflow is generate, check, tune, build a pack and play, and each step is a single command.

1. Generate a candidate for a target board
   ```bash
   python -m sortlab generate --colors 6 --capacity 4 --empty 2 --seed 42
   ```
   ```text
   level            : DBEF DCEC DEAD FBCA FBEB CAAF - -  (seed 42, 1 attempt(s))
   min moves        : 22
   reachable states : 3719
   branching factor : 2.966
   dead-end ratio   : 0.1089
   stuck ratio      : 0.0000
   bot win rate     : 0.072  (1000 trials, cap 110 moves)
   solution         : 4->6, 4->7, 4->6, 5->4, ...
   ```
   Reading: 22 moves long, 11% of positions are traps, and a random player wins only 7% of the
   time. This is a late-game level.
2. Check a hand-made level. `python -m sortlab metrics "ABCD BDCA CADB DBAC - -"` tells you
   whether a level you designed by hand is solvable, how long the optimum is, and how punishing it is.
3. Tune with the findings. Too short? Add a color. Too punishing? Add an empty lane. Too easy but
   you want to keep the board size? Remove an empty lane and check the dead-end ratio again.
4. Build a pack. `python -m sortlab pack` generates about 200 candidates, scores them and picks a
   smooth 30-level ramp. If you reorder levels by hand later, the spike detector tells you where you
   created a jump.
5. Play it. Open the Unity project and press Play, or use the web build. "Show solution" replays
   the proven optimum, which is handy when reviewing a level with the team.

## 10. Quality: how every claim is verified

every number in this README comes from tested code. The riskiest claim, that the game follows
the same rules as the lab, is checked automatically.

![Verification layers](docs/diagrams/verification.png)

| Layer | What it proves | Count |
| --- | --- | --- |
| L1 Unit tests on tiny levels | Rules, solver and metrics are correct on levels whose answers were worked out by hand | part of 118 pytest tests |
| L2 Exhaustive heuristic proof | The A\* heuristic is admissible and consistent on *every* state of every possible small board | 3 board sizes, all states |
| L3 BFS = A\* cross-check | The fast solver always agrees with the reference solver | 60 random levels + benchmark tiers |
| L4 Level pack contract | The JSON is Unity-readable, every solution replays, and two builds are byte-identical | pack tests |
| L5 C# ↔ Python parity | The Unity rules match the Python rules case by case, and all 30 exported solutions replay in C# in exactly the optimal number of moves | 84 Unity EditMode tests |
| L6 Build smoke tests | The Windows and WebGL builds start, load the pack, play, undo, show the solution and award stars | scripted runs with screenshots |

The fast path in the engine (`canonical_successors`) is also tested against a slow, readable
reference implementation on hundreds of random positions.

## 11. Design decisions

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

## 12. Getting started

### Python level lab (Python 3.11+)
```bash
cd python
python -m venv .venv
.venv/Scripts/activate        # Windows; use `source .venv/bin/activate` elsewhere
pip install -r requirements.txt
python -m pytest              # 118 tests

python -m sortlab solve "ABC ABC ABC - -"      # optimal solution (A* by default, --algo bfs)
python -m sortlab metrics "AB BC CA -"         # difficulty metrics of one level
python -m sortlab generate --colors 5 --capacity 4 --empty 2 --seed 7
python -m sortlab bench --out ../docs/benchmark.md
python -m sortlab pack                         # writes unity-client/Assets/StreamingAssets/levels.json
python -m sortlab analyze                      # 216-level sweep + charts into docs/
```

### Unity client (Unity 6000.5)
Open `unity-client/` in Unity Hub and press Play. The scene is built entirely from code.
Controls: tap or click a lane to pick up its top car, then tap another lane to drop it.
Keyboard: `Ctrl+Z` undo, `R` restart, `Esc` menu.

```bash
# EditMode tests, headless (84 tests). Close the editor first.
Unity -batchmode -nographics -projectPath unity-client -runTests -testPlatform EditMode \
      -testResults TestResults-EditMode.xml

# WebGL build (published from the gh-pages branch)
Unity -batchmode -quit -projectPath unity-client -buildTarget WebGL -executeMethod BuildScripts.BuildWebGL
```

### Repository layout
| Folder | Contents |
| --- | --- |
| `python/sortlab/` | `engine`, `solver` (BFS), `astar`, `bench`, `metrics`, `generator`, `pack`, `analysis`, `cli` |
| `python/tests/` | pytest suite: hand-verified tiny levels, exhaustive heuristic checks, pack contract |
| `unity-client/Assets/Scripts/Core/` | Pure C# rules, session, solution player, JSON mapping |
| `unity-client/Assets/Scripts/Runtime/` | Bootstrap, procedural board view, input, UI |
| `unity-client/Assets/Tests/EditMode/` | Rule parity tests and replay of the level pack |
| `docs/` | Charts, diagrams (`docs/diagrams/`, with HTML sources), benchmark and analysis reports |

## 13. Limitations and next steps

- The bot is a proxy, not a player. A random bot measures how forgiving a level is, not how
  humans actually play. The natural next step is to compare the score with real telemetry
  (attempts per level, churn after a level) and re-fit the weights.
- Exact analysis has a size limit. Boards beyond ~8 colors × 4 cars with 3 empty lanes grow past
  a few hundred thousand states. For larger boards the plan is to sample positions with random walks,
  classify them with A\*, and report the dead-end ratio with a confidence interval.
- One mechanic. Real games add twists such as hidden cars, locked lanes or multi-car moves. The
  engine is small and well tested, so each twist would be a contained change to `engine.py` and
  `Rules.cs`, followed by the existing parity tests.
- Color-swapped twins. Two levels that differ only by renaming colors are not detected as
  duplicates yet.

## Türkçe özet

Bu bölüm, projeyi Türkçe okumak isteyenler için kısa bir özettir. Ayrıntılar yukarıdaki İngilizce bölümlerde.

### Proje nedir?
Car Sort / Ball Sort tarzı sıralama bulmacaları için bir seviye tasarım aracı. Python tarafı seviye
üretiyor, her seviyenin çözülebilir olduğunu arama algoritmasıyla kanıtlıyor ve zorluğunu dört
ölçütle ölçüyor. Ardından zorluğu kademeli artan 30 seviyelik bir paket seçip Unity 6 ile yazılmış
oyuna aktarıyor. Oyun tarayıcıda da oynanabiliyor:
[beratinal.github.io/sort-puzzle-level-lab](https://beratinal.github.io/sort-puzzle-level-lab/).

### Neden?
Puzzle oyunlarında oyuncu kaybının iki klasik sebebi var: çözülemeyen bir seviye ve önceki seviyeye
göre aniden çok zorlaşan bir seviye (spike). Bu sorunlar genelde playtest'te ya da canlı veride, yani
geç fark ediliyor. Amacım, bunları seviye oyuncuya ulaşmadan önce kanıt ve ölçümle yakalamaktı.

### Nasıl çalışıyor?
1. Seed'li karıştırma ile rastgele bir tahta üretilir. Aynı seed her zaman aynı seviyeyi verir.
2. A\* algoritması en kısa çözümü bulur. Çözüm yoksa ya da seviye çok kısaysa tahta atılır.
3. Seviyeden ulaşılabilen bütün durumlar çıkarılır ve dört ölçüt hesaplanır: optimal hamle sayısı,
   dallanma faktörü, çıkmaz oranı ve rastgele oynayan bir botun 1000 denemedeki kazanma oranı.
4. Bu ölçütler havuz içindeki yüzdelik sıralarına çevrilip 0–100 arası tek bir zorluk skorunda
   birleştirilir (ağırlıklar 40/40/20).
5. Yaklaşık 200 aday arasından skoru düz bir rampayı izleyen 30 seviye seçilir. Ortalama adımın
   iki katından büyük sıçramalar spike olarak işaretlenir.
6. Paket, her seviyenin optimal çözümüyle birlikte `levels.json` olarak Unity'ye aktarılır.
7. Unity tarafındaki testler bu 30 çözümü C# kurallarıyla tekrar oynatır ve iki tarafın aynı
   kuralları uyguladığını doğrular.

### Öne çıkan bulgular
- Renk sayısı seviyenin uzunluğunu, boş şerit sayısı ise ne kadar affetmez olduğunu belirliyor
  (eta² sırasıyla 0,61 ve 0,61).
- Tek boş şeritli seviyelerde durumların %43'üne kadarı çıkmaz. Bazı seviyelerde dört açılış
  hamlesinden üçü seviyeyi kaybettiriyor ve oyuncu bunu fark etmiyor.
- Üçüncü boş şerit tüm tuzakları kaldırıyor ama rastgele oyuncunun kazanma oranını düşürüyor:
  fazla serbestlik de yön kaybettiriyor.
- Aynı 30 seviyeyi tahta boyutuna göre sıralamak 11 spike oluşturuyor, veriye dayalı sıralama hiç
  oluşturmuyor.

### Oyun ve kalite
- Unity oyunu sahne dosyası boş olacak şekilde tamamen koddan kuruluyor. Görseller de kodla
  üretiliyor; renk körü dostu bir palet var ve her rengin ayrıca bir sembolü bulunuyor.
- Oyun kuralları Unity'ye bağımlı olmayan saf bir C# katmanında duruyor ve Python motorunun
  birebir karşılığı.
- Seçme, taşıma, geçersiz hamlede sallanma, geri al, yeniden başlat, 1–3 yıldız ve optimal çözümü
  adım adım gösteren "Show solution" özellikleri var.
- Python tarafında 118, Unity tarafında 84 otomatik test bulunuyor. Windows ve WebGL build'leri
  ayrıca elle denendi.

### Çalıştırmak için
```bash
cd python
python -m venv .venv
.venv/Scripts/activate
pip install -r requirements.txt
python -m pytest
python -m sortlab pack        # seviye paketini üretir
python -m sortlab analyze     # analiz grafiklerini docs/ altına üretir
```
Unity tarafı için `unity-client/` klasörünü Unity Hub ile açıp Play'e basmak yeterli.

---

All visuals are generated from code; no third-party game names, logos or art are used.
