# Cat Express: implementation plan for Unity

| | |
|---|---|
| Status | **v0.3, approved by Ari on 2026-11-20**, including S1 (the tunnel-stuck rule). M0 through M2 are in `master`. M3 implementation and verification are recorded below. See `PROJECT.md` §10 for current decisions. |
| Inputs | GDD v1.0 (2026-11-19), the HTML prototype "Mode B" **source** (read in full for its rules code) and **run headless as an oracle**, `PROJECT.md`, the live project |
| Rule | Items marked ⚙ change a package or a Project Setting and need Ari's explicit OK (`AGENTS.md` §1). |
| Scope | M0–M4 are planned in detail. M4.1 (two-cell engine spike), M4.2 (Level Lab v0) and M5 have **draft** plans awaiting Ari's review (2026-11-24). M6–M9 are outlined and get their own plan when reached. |

---

## 1. What "done" means

Port the playable prototype rules to Unity as a **deterministic, tested core** with a thin presentation layer, then grow it phase by phase along the GDD (§21). The first target is GDD phase 2: *all 8 prototype levels replay their stored solutions to a win in Unity*, with placeholder UI.

| GDD phase (§21) | Milestones here |
|---|---|
| 2. Unity core | M0, M0.1, M1, M2, M3 |
| 3. Vertical slice | M4, M5 |
| 4. Content pipeline | M6 |
| 5. Meta and monetization | M7, M8 |
| 6. Soft launch | M9 |

---

## 2. What the prototype taught us

### 2.1 From reading its source (933 lines, 64 KB)

| Finding | Why it matters |
|---|---|
| All 8 `LEVELS` are embedded in full: `cells`, `dir`, `color`, `queue`, `cap`, `rate`, `rounds`, `solution` | **Resolves GDD risk R6.** Level data is extracted as JSON. No Python run is needed for phase 2. |
| `tapTrain` order: loop space → crane → path probe → depart | **Resolves R5.** GDD §6.1 is right; the §4.2 flowchart is wrong. |
| `update()` order: each train's state machine (exit, loop + drops, depot, emerge) → tunnel head release → landed cats (`have++`) → station state (done pause 700 ms → next or closed) → stuck check (900 ms) → win check (250 ms) | The core keeps this order. It changes outcomes (for example a cat lands before its station completes). |
| Time step is **variable** (`dt` capped at 0.05 s) | The GDD wants a fixed step (§19.5). Timings differ slightly. Expected. |
| Speeds are in **pixels**: yard `4.2·cs·dt`, loop `4.2·1.3·cs·dt` (`cs` = yard cell size). The loop car size is fitted separately. | Loop speed in *cars per second* depends on level and screen (§2.3). |
| The loop is sized by a knapsack over the level's trains: the longest set whose carriages fit **`cap + 2`**, each train taking `cells + 1.6` car lengths; car size = `perimeter · 0.92 / that length`, clamped to `[16 px, 0.8·cs]` | **Confirms R4, and R4 is a cause of R1, not just a visual issue.** Trains can never overlap (`gapFree`), so when capacity exceeds what the loop can physically hold, trains wait in the tunnel forever. The sizing covers only `cap + 2` and, as §2.4 shows, even that does not guarantee a gap. No clamp was hit on the 8 levels. |
| `gapFree`: no train already emerging; no car of a loop or depot train within 1 car ahead of the entry, or within `L + 1.6` cars behind it | Matches GDD §5.5. |
| `isStuck` is false while **any** train is in exit/tunnel/emerge/depot | **Confirms R1 in code, and §2.4 reproduces it**: a tunnel train that never gets a gap means no fail panel and no progress. |
| Drops: loop cars `i ≥ 1`, one cat per carriage, `need--` at once, 0.38 s flight, `have++` on landing. Depot at the switch with no cats left; load frees then. | Matches GDD §6.3 and §6.5. |
| A `"wait"` train state is referenced but never assigned | Dead code. Don't port. |
| Not in the prototype: revive, hearts, coins, tickets, idle hint, tutorial script, level select (it has dots). The Hint is "first free train that fits, preferring a wanted colour". | Built from the GDD in M5. |

### 2.2 Running it headless (the oracle)

The prototype is a classic script, so its functions are reachable. A local copy was served on `127.0.0.1` only (since stopped), driven with fake timestamps 1/60 s apart in the built-in browser. The harness is saved as [`reference/prototype-oracle.js`](reference/prototype-oracle.js). **Pinned to** artifact version `1794993356-e27e`, whose `index.html` has SHA-256 `be0e39a38149cb9bbc57d0b44d505ad2783bbe1222bb45d29a0a64033da649d9`. The artifact is live and shared by link, so an edit would silently change every number below; copying the source into the repo (D1) removes that risk.

**Golden replay.** Each level's stored `solution` replayed through the real-time `update()`, on three viewports (stage 360×519, 390×723, 560×903). **Result: 48 of 48 runs win**, for both tap policies (defined in M1). Times at the 390×723 stage:

| Level | cap | Max load (settled) | Settled, seconds | ASAP, seconds |
|---|---|---|---|---|
| 1 | 12 | 2 | 18.4 | 6.7 |
| 2 | 8 | 3 | 21.3 | 9.0 |
| 3 | 5 | 5 | 25.7 | 15.1 |
| 4 | 5 | 5 | 31.8 | 19.0 |
| 5 | 7 | 6 | 34.9 | 18.8 |
| 6 | 5 | 4 | 41.0 | 28.9 |
| 7 | 6 | 6 | 47.7 | 28.8 |
| 8 | 7 | 7 | 61.2 | 29.0 |

So the stored solutions are valid in real time on all 8 levels. **If a Unity replay fails on one of these levels, the cause is a bug in the port, not a design divergence.**

### 2.3 Screen dependence (decision P3)

Measured in car lengths at two stages (390×723 / 360×519):

| Level | Loop perimeter | Switch position | Loop speed (cars/s) |
|---|---|---|---|
| 1 | 18.84 / 18.93 | 6.49 / 7.10 | 9.23 / 10.53 |
| 2 | 22.16 / 22.21 | 7.60 / 8.27 | 10.36 / 11.79 |
| 3 | 17.02 / 17.15 | 5.88 / 6.47 | 8.62 / 8.50 |
| 4 | 19.95 / 20.03 | 6.86 / 7.49 | 9.61 / 10.11 |
| 5 | 22.16 / 22.21 | 7.60 / 8.27 | 10.36 / 10.18 |
| 6 | 19.95 / 20.03 | 6.86 / 7.49 | 9.61 / 9.45 |
| 7 | 21.06 / 21.12 | 7.23 / 7.88 | 9.88 / 8.63 |
| 8 | 25.01 / 25.04 | 8.55 / 9.27 | 9.90 / 9.77 |

The perimeter in cars is stable (under 1%) because it comes from the level. The switch position moves 8–10% and loop speed up to 14% with the screen; whole-level run times differ by up to about 16% (level 8, settled: 61.2 s, 61.5 s and 71.3 s on the three stages). All still win. **Conclusion:** the rules are robust to the screen, but gameplay timing is not identical across devices. Fix it by computing the geometry once at a reference stage (§4.3).

### 2.4 Soft-lock probe (R1)

Seeded headless games with a quiet-time watchdog (25 s of simulation with nothing changing) and a check of `isStuck()`. The random bot taps a random parked train; the adversarial bot prefers unwanted colours and long trains. The booster rows raise `cap` after the level starts, the way the +2 loop booster does, **without resizing the loop** (the prototype sizes it from `lv.cap + 2` only).

| Play | Games | Soft-locks (`SOFTLOCK:tunnel`) |
|---|---|---|
| No booster (random and adversarial, 20 per level each) | 320 | 0 |
| `cap` + 2 (the +2 loop booster) | 640 | **1** |
| `cap` + 3 | 480 | 0 |
| `cap` + 5 (+2 booster and +3 revive) | 800 | **2** |

Without boosters every non-win was a legitimate stuck state (`isStuck()` true). **R1 is reachable, and the +2 loop booster alone triggers it.**

**Reproduction** in the prototype: `__probe(7, "random", 187356, 2)` (level 8, `cap` 9). Accepted taps (tick:train): `25:4 102:3 139:1 157:5 308:8 501:6 795:7 1159:2`. Final state: load 9 of 9. Three white trains (3 cars, 2 cats left each) circle the loop and no open station wants white. The ginger train (4 cells) waits in the tunnel and needs a gap of `L + 1.6 + 1` = 6.6 cars; the largest gap on the loop is 6.51. The loop rotates rigidly, so that gap never grows. Two trains stay in the yard. `isStuck()` stays false because a train is in the tunnel, so there is **no fail panel, no booster toast and no progress**.

Two consequences:
1. The loop sizing (`cap + 2`, 92% fill) does not guarantee a gap even at exactly the cap the +2 booster allows.
2. **The +2 booster and the Extra-track revive (+3 cap, GDD §7.2) cannot fix this state.** They raise `cap`, not the physical gap, so the promise that one revive always unsticks the player (§7.2) does not hold here.

See S1 and S2.

---

## 3. Settle before coding (spec items)

| ID | Question | Proposed answer |
|---|---|---|
| S1 | Tunnel soft-lock (R1), reproduced in §2.4 | **APPROVED by Ari (2026-11-20). Add the tunnel-stuck rule.** The stuck check ignores a tunnel train only while the tunnel head can still emerge at some rotation of the loop (the largest gap between loop cars is at least `L + 1.6 + 1` cars). If it cannot, and nothing can unload, the level is stuck (toast, or out of moves, as in GDD §6.6). This changes §6.6, so Ari decides. The invariant and watchdog in M1 test it. |
| S2 | Capacity boosters and the revive vs the physical loop (R4) | Ari chooses before M5: (a) boosters and the revive also lengthen the physical loop (size for `cap + 2 + 3` or more); (b) they stay logical, and a tunnel-stuck state is resolved another way (for example the revive sends one loop train home); (c) accept the loss and a Retry. S1 is needed in every case. Decide after the M1 probe shows how often it happens. |
| S3 | A golden replay fails in Unity | Run the same replay in the oracle (§2.2). On levels 1–8 it passes, so the port is wrong. For new levels, a failure in both means the level needs retuning. |
| S4 | Hint (R3) | Phase 2: copy the prototype's heuristic. Later: back it with the stored solution. |
| S5 | Fixed time step | 60 Hz tick. Timers are integer ticks, rounded **up** to the next tick (0.38 s → 23, 0.7 s → 42, 0.9 s → 54, 0.6 s → 36). At most 3 ticks per rendered frame (the prototype's 0.05 s cap), so a slow frame or resuming the app slows the game rather than jumping ahead. Simulation time stops while a panel or pause is open. |

---

## 4. Architecture

### 4.1 Layers

```
Assets/CatExpress/                    (folder name pending D10)
  Scripts/Core/      CatExpress.Core     noEngineReferences = true. Rules, state, simulation, paths, bots.
  Scripts/Game/      CatExpress.Game     MonoBehaviours, views, input, level loading (JSON).
  Scripts/Editor/    CatExpress.Editor   level tools, validators, debug windows.
  Tests/EditMode/    CatExpress.Tests.EditMode   rules, golden replays, probes.
  Tests/PlayMode/    CatExpress.Tests.PlayMode   a loaded level plays to a win.
  Data/Levels/       one file per level (lvl-0001.json …) and Playlist.json (milestone M0.1).
```

### 4.2 Core design

- `Simulation` owns all state. Public surface: `Tick()`, `Tap(trainId)`, `ArmCrane()`, `UseExtraLoop()`, `RequestHint()`, and a read-only snapshot. Nothing else mutates state.
- Output to the views is a **queue of events** (`TrainDeparted`, `Toot`, `NoRoom`, `CatHopped`, `StationDone`, `StationOpened`, `TrainHome`, `Stuck`, `OutOfMoves`, `Won`, ...). Views never feed results back.
- **Anything with a simulation counterpart is drawn from simulation state, never tweened on its own clock.** That covers train positions, the 0.38 s cat hop, the crane lift and emerging from the portal. Otherwise a cat lands on screen at a different moment from `have++`. Tweens are only for cosmetics with no simulation counterpart (bubbles, sparkles, UI).
- Rule classes (GDD §19.2): `ExitChecker`, `TapResolver`, `LoopEntryGate`, `MergeGate`, `DropResolver`, `StationFlow`, `StuckChecker`, `WinChecker`, `HintFinder`, `LoopSizing`, `ReferenceLayout`.
- Tie-breaks (two cars crossing a drop point in one tick, two trains at the merge) are written down and tested.

### 4.3 Units and layout (P3, decided by the measurements in §2.3)

Port the prototype's `layout()` as a **pure function** `ReferenceLayout` in Core, evaluated at a fixed reference stage (390.4 × 723, what a 390×844 phone gives). It produces, from the level alone: loop perimeter, entry point, switch point, the six drop points, loop speed, exit route lengths. All in car or cell lengths. The views scale that reference stage to the real screen (how to use extra height on tall phones is settled by a short spike at the start of M3). Gameplay is then identical on every device, and CI replays on desktop.

**Camera update (2026-11-20, Ari's decision, following Pixel Pop; GDD §19.1).** The world is 2.5D: an orthographic camera pitched 70° (rotation 70°, 0°, 0°) over a mesh and prefab world, with Overlay UI above it (values in `.claude/rules/unity-scenes-prefabs.md` and `unity-ui.md`). This does **not** change `ReferenceLayout`: it stays a pure function in car and cell lengths at the reference stage, and the views map those lengths onto the board plane in world units. Two consequences for the M3 spike below: (1) the 390.4 × 723 stage is now a **logic reference only**, no longer a screen size; the camera fits the board using a base orthographic size and the 9:19.5 aspect compensation; (2) at a 70° pitch, distances along the board's depth axis are drawn at about sin 70° ≈ 0.94 of equal distances across it (computed, not yet seen in the Editor), so the spike should also check readability of cells and the loop at that foreshortening. Hit testing still maps the pointer to a grid cell with no colliders (M3 step 4); with a tilted camera that means a ray-plane intersection with the board plane, not a flat screen-to-cell scale.

### 4.4 Paths

**One** `PathModel` in Core (polyline plus cumulative length, rounded corners, arcs), mirroring the prototype's `makeRoute` / `routeAt` / `loopPos` and the "carriages follow the engine's path history" method (`behind`). Game references Core, so there is no copy in Game that could drift. **Recommended: do not add Unity Splines** for phase 2 (decision P2); they can come later for authoring.

### 4.5 Data

JSON, extracted from the prototype, loaded in `CatExpress.Game` into plain `LevelDef` objects. Core never reads files. Newtonsoft.Json is already installed. ScriptableObjects only for config such as prices and balance (decision D9).

### 4.6 Tweening convention (D5)

DOTween for code-driven cosmetic motion. Feel (MMF_Player) for authored feedback and haptics. Never both for the same effect, and neither for anything in §4.2's "drawn from simulation state" list.

---

## 5. Milestones

Each milestone is its own branch from `master` (`feat/<name>`), merged by Ari. Commits follow the format in `CLAUDE.md`. `PROJECT.md` is updated in the same commit.

### M0. Foundations (no Project Settings change)

- Branch `chore/foundations`.
- `Docs/reference/`: the GDD and the prototype `index.html` (D1), next to `prototype-oracle.js` (already written). Extract the levels from the prototype (done; M0.1 then converted them to the v2 format).
- Create the asmdefs and the folder skeleton from §4.1. This is an assembly change: **approval requested by this plan**.
- Test scaffolding: one trivial EditMode test, run through the MCP `run_tests` tool, to prove the pipeline.
- Optional, if Ari agrees (D7): `.claude/rules/*.md`, `README.md`.
- **Done when:** the Console is clean, the trivial test passes, `git diff --stat` shows only the new files, and `PROJECT.md` §2 and §6 are updated.
- **Status: done on branch `chore/foundations` (2026-11-20), with these deviations:** (1) only `CatExpress.Core`, `CatExpress.Game` and `CatExpress.Tests.EditMode` were created. The Editor and PlayMode assemblies wait for their first code, because an asmdef with no scripts makes a Console warning, and Git cannot track empty folders. (2) `Core` and `Game` each hold a one-line marker class for the same reason. (3) The trivial test became three smoke tests: Game sees Core, Core has no Unity references, and `levels.json` holds 8 stored solutions (replaced by the level-file tests in M0.1). (4) `.claude/rules/` and `README.md` (D7) are not created: Ari has not decided. All 3 tests pass; the Console is clean apart from one MCP reconnect message (`PROJECT.md` §7).

### M0.1. Level data format (side milestone, added at Ari's request)

Design first, then build. The design is in [`LEVEL_DATA_DESIGN.md`](LEVEL_DATA_DESIGN.md) (v0.2, reviewed with the advisor): a level data structure that helps a tool generate, validate, solve, rate and reproduce levels. **Ari answered its decisions on 2026-11-20 and accepted every recommendation** (L10 is still open). The build has not started. After approval: a Newtonsoft spike, the new `CatExpress.Levels` assembly (reader, formatter, hash, format validator), `LevelDef` and the semantic validator in Core, the v1 to v2 conversion with a lossless test, and tests. It sits before M1 because M1's golden replays read levels through this format. It does not touch the simulation, the solver or the generator.

**Status: built on branch `chore/foundations` (2026-11-20)**, at Ari's choice to keep M0.1 with M0 on one branch. Delivered: Newtonsoft as a direct dependency (package change, approved), assemblies `CatExpress.Levels` and `CatExpress.Editor`, the level model and validator in Core, reader, formatter, hash and file checks, the v1 to v2 conversion (lossless, tested), the 8 levels and a playlist in the new format, JSON schemas, the GDD §14.1 update, and passing EditMode tests (68 on 2026-11-20). What was built and where it differs from the design: `LEVEL_DATA_DESIGN.md` §15. Not built: spec files, the `LevelDatabase` asset (with loading, in M3), the import-time check, V9 replay (M1).

### M1. Core rules in plain C#

**Step 0, the oracle.** This plan recorded summaries only (§2). In M1, regenerate with the saved harness, per level: the full golden event trace (taps, train state changes, hops, station done, going home, win) and the `ReferenceLayout` numbers, and store them next to the level files (`Assets/CatExpress/Data/Levels/`). The Unity tests compare **event order and outcome exactly, and event ticks within a small tolerance (about ±2 ticks) at the reference stage**, because the oracle already steps 1/60 s at that stage. Order alone would miss a wrong loop speed or switch position; a tick comparison catches both.

**Step 0 status: done (2026-11-20) on branch `feat/core-rules`.** The prototype copy matched the pinned SHA-256 and was served on `127.0.0.1` only. The stage was set to **390.4 × 723** (390×844 viewport, stage width forced to 390.4 px; a plain 390 px stage differs by 0.01 car in levels 1 and 2), which reproduced §2.3's numbers exactly. All **16 runs** (8 levels, settled and asap) end in a win, and repeat runs gave identical output (3 spot checks). Results are in `Assets/CatExpress/Data/Levels/Golden/`: `reference-layout.json` (the `ReferenceLayout` numbers per level) and `trace-NNNN-settled.json` / `trace-NNNN-asap.json` (tap ticks, train and station state changes, hops, gone ticks, max load). Settled run lengths in ticks: 1104, 1277, 1544, 1908, 2092, 2460, 2864, 3673 (level 8: 61.2 s, as in §2.3). The `Golden` folder is a subfolder because the level-file check rejects other `.json` files in `Levels/`. The traces are generated from the prototype, are not level files, and are not formatted by the level formatter.

**Port decisions after review (2026-11-20).**
- **Internal units are reference-stage pixels, as doubles**, mirroring `layout()`, `makeRoute`, `gapFree` and `mergeClear` expression by expression. This is for fidelity: the prototype has pixel-valued thresholds (0.2 px minimum point step, `cs * 0.7` merge zone, `rr_ < 1`) and a loop speed that depends on `cs`, not on the car length. §4.3's "all in car or cell lengths" applies to the public surface only. The reference stage is the one recorded in the traces: **390.3999938964844 × 723**.
- **The station "done" pause is 42 or 43 ticks in the prototype** (measured in all 16 traces, alternating). It uses a strict `now - t > 700` on accumulated float milliseconds, so it is float noise around exactly 42 ticks. S5's 42 stays, and the replay's ±2 tick tolerance covers it. If event order ever differs because of it, that is reported to Ari as a correction, not hidden. The 0.38 s hop is 23 ticks (hop at tick 246, cat counted at 269).
- **Prototype quirks are ported literally and listed here, not fixed.** A fix changes outcomes, so it needs a new `simVersion` and Ari's decision. Known: `mergeClear` contains `o.rd > t.rd - 1e9`, which is always true. The tunnel-stuck rule S1 is the one approved deviation (the prototype's `isStuck` differs); `Stuck` events are excluded from the golden comparison.
- **The golden comparison is a per-tick snapshot diff** in the oracle's own event format (train states, `state:color:have`, need drops as hops), not the simulation's event queue.

Then, in order:
1. Data types and `LoopSizing` (knapsack).
2. `ExitChecker` and `TapResolver` (GDD §6.1), in the prototype's order.
3. Movement: exit routes, merge turn-taking, tunnel queue, `LoopEntryGate`, loop movement, depot.
4. `DropResolver` (crossing with wrap-around), `StationFlow`, flight timer, done pause.
5. `StuckChecker` (GDD §6.6) and `WinChecker`.
6. Boosters: Crane, +2 loop, Hint.
7. Bots: `ReplayBot` (two policies below), `RandomBot`, `AdversarialBot`.

**Tap policies.**
- *Golden (settled):* tap the next solution train only when the simulation is **settled**: no cat in flight, no station in its done pause, nothing in exit/tunnel/emerge/depot, and no loop train that can unload or is about to go home (stuck-check conditions 1–3). This is what the solver assumes.
- *Stress (as soon as legal):* tap the next solution train as soon as it fits the loop and its path is free. Both policies pass on all 8 levels in the oracle.

**Tests (EditMode):**
- Unit tests per rule, with the GDD section in the test name.
- **Golden replay** with the settled policy and the stress replay with the other. A failure on levels 1–8 is a port bug (S3). Never weaken the test.
- **Invariant, every tick:** if the stuck conditions hold except for a train waiting in the tunnel, then either some gap around the loop meets the entry rule (`L + 1.6` cars behind, 1 ahead) or the stuck check (with S1) has fired. A silent hang fails the test.
- **Regression for the §2.4 state:** a hand-built unit scenario (three 3-car trains on the loop, a 4-cell train at the tunnel, largest gap 6.51 against 6.6 needed) must be reported as stuck, never as a hang. Plus the recorded tap list as a supplementary replay.
- **Soft-lock probe:** seeded random and adversarial bots on all 8 levels, with `cap` raised by 0, 2, 3 and 5, and the quiet-time watchdog as a backstop. Without S1 it must find the §2.4 case; with S1 it must find none.
- Bot win rates vs the prototype's `rate` values (informational).

**Done when:** all of that passes, or each failure is explained and agreed with Ari.

**M1 status: built on `feat/core-rules` and included in `master`.** The M1 verification passed with a clean Console.
- **Built:** `Core/Layout` (`LoopSizing`, `ReferenceLayout` with exit and emerge routes, `Route`), `Core/Sim` (`Simulation`, state types, `SimTuning`), `Core/Bots` (`ReplayBot` with the settled and asap policies, `SoftLockProbe` with random and adversarial play and the prototype's random number generator). Boosters (crane, +2 loop) and the hint (S4 heuristic) are in `Simulation`. `HintFinder` is a method on `Simulation`, not a class.
- **Checked against the oracle:** `ReferenceLayout` reproduces `reference-layout.json` for all 8 levels (cell size, car size, perimeter, portal join, depot switch, straights, radius, both drop-point lists, loop speed, car-size limit) and every exit route length. All **16 golden replays** (8 levels, settled and asap) win with the oracle's events and ticks within ±2.
- **S1 regression:** the prototype's recorded §2.4 game (level 8, seed 187356, +2 capacity) replays with exactly the 8 recorded taps (`25:4 102:3 139:1 157:5 308:8 501:6 795:7 1159:2`), ends with a 4-cell train in the tunnel and a largest gap of 6.51 cars against 6.6 needed, and is reported **stuck**. The 1,280-game probe (8 levels, capacity +0, 2, 3, 5, both bots, 20 seeds) finds **no silent freeze**; without boosters every non-win is a reported stuck state.
- **Deviations to know about:**
  1. The golden comparison is **per stream** (each train, each station, the taps, the hops): content and order exact, every tick within ±2. Events of different streams within that window may swap. Needed because the oracle's 0.7 s pause is 42 or 43 ticks (float noise): level 7 settled has a station close and a hop one tick apart in the opposite order. Events more than twice the tolerance apart keep their order. **Checked that it still catches bugs** (each change made temporarily, then reverted): loop speed factor 1.3 to 1.25 fails all 16 replays; the done pause 42 to 46 ticks fails all 16; the entry gap 1.6 to 1.5 cars fails 14 of 16 (the two that pass never hit the gap rule). **Agreed by Ari on 2026-11-20**, together with deviations 2 to 4 and the decision that V9 and the `simVersion` hash of the sim timings wait for M6 (deviation 5).
  2. The §2.4 regression is the **recorded game**, not a hand-built three-train scenario: the simulation's internal state cannot be set from outside, and the recorded game reaches the same state.
  3. There is **no separate per-tick invariant test**. The quiet-time watchdog in the probe and the S1 regression cover the silent hang. A dedicated test can be added if wanted.
  4. Bot win rates against the prototype's `rate` values were **not compared** (informational).
  5. The level validator's V9 (stored solution replays to a win) is **not wired in yet**; the replay tests cover the 8 shipped levels. `SimTuning` and the layout speeds are **not yet part of `simVersion`** (decision 9). No end-of-level speed-up exists (trigger and amount undecided).
  6. **No Play-mode check:** nothing Unity-facing exists yet. Re-entering Play mode is first relevant in M3.
  7. **Tie-breaks (§4.2):** the order is deterministic (trains are processed in id order; a carriage hops to the first matching station by index). One is **tested**: two mirror-image trains reaching the input lane together take turns, lower id first, neither stalls. The other, two carriages crossing drop points in the same tick, is **not tested on its own**; the 16 golden replays cover real crossings.
- **Prototype quirks ported literally** (a fix changes outcomes, so it needs a new `simVersion` and Ari's decision): `mergeClear`'s `o.rd > t.rd - 1e9` (always true); the prototype's unused `wait` state is dropped; trains in the depot no longer count toward the loop load; the +2 loop booster raises `cap` but not the physical loop (S2, open); a closed station keeps its last `have` count; `tapTrain` in the prototype never checked that the train was parked (the simulation ignores such taps, as the input code did).
- **Approved deviation S1** is the only rule that differs from the prototype: `IsStuck` counts a tunnel train as progress only while the largest gap on the loop fits its entry window.

### M2. Project setup pass ⚙ (decision D4)

One itemised approval, then one branch `chore/project-setup`:
- Editor default mode to 2D, portrait orientation, Android platform switch (iOS module not installed), player identity.
- URP 2D (package, 2D Renderer asset, Graphics and Quality assignment). Recommended, because GDD §19.1 wants it for soft shadows. Alternative: stay on Built-in.
- Import the art and sound as Sprites and AudioClips. **All 45 files are already published with the prototype** (35 sprites and 10 sounds, matching GDD §23.3 and §23.4 by name and count), so no folder is needed from Ari. They are small (for example the train engine is 300×153 px and the grass mat 256×254 px), so one question: **are these the master files or web-sized copies?** Nothing is imported until M2 is approved. Pixels-per-unit is agreed here.
- Verify the haptics define on mobile (KI-7).
- Optional cleanup (D6): TCP2, Visual Scripting, Timeline, collab-proxy, Feel demo folders.

**Done when:** the Console is clean, Play mode works, and a 2D scene shows a sprite correctly.

**M2 status: committed as `5c6348f` and included in `master`.** Ari's 2.5D/3D decision and D4 answers define the delivered setup:
- **URP 14.0.12 with the 3D (Forward) renderer** instead of URP 2D; `CatExpress_URP.asset` and `CatExpress_URP_Renderer.asset` in `Assets/CatExpress/Settings/`, assigned as the Graphics default and on all six Quality levels. **Splines 2.9.2** added (Ari chose it; plan P2 had recommended against). The Editor stays in **3D mode** (2D mode was dropped).
- **Portrait only**, **temporary identity** (company "TempStudio", Android bundle id `com.tempstudio.catexpress`). The **Android target** was already active (Ari switched it). The **haptics define** (KI-7) was added to Android by Feel itself.
- **Not done, by decision:** art and sound import (postponed to M3/M4, confirmed by Ari; the sprite-master question stays open); package cleanup D6 (Ari: not now). Ari also accepted the substitute done-when below and the package-made side effects.
- **Done when, as met:** Console clean (only the MCP reconnect line), 110 tests pass, Play mode entered and exited twice, and a lit probe cube rendered correctly under URP in a preview scene (no project scene touched). Side effects of URP, all from the package itself: debug axes in `InputManager.asset`, new `URPProjectSettings.asset`, `ShaderGraphSettings.asset` and a URP global settings asset, and 9 Feel demo materials upgraded. A third TCP2 `CS0618` warning appears on a full recompile (baseline, `PROJECT.md` §7). Not checked: iOS (module absent), a device build, and the TCP2 toon shaders under URP (they may need their URP shader variants; first use is M3/M4).
- **Rail kit under URP (checked with a render probe over all 43 materials):** 41 render (the `Railbound/*` placeholder shaders draw flat placeholder colours, as the kit's README already says). **Two `Standard` materials, `defaultMat` and `M_Cat`, render magenta.** They are used by 4 of the 23 curated prefabs (`CarriageVariant0`, `CarriageVariant1`, `EngineVariant1`, `StationPlatform`) and by the broad sanitised sets. The kit's README claim of "zero missing/error shaders" was true under Built-in only. The kit is immutable reference, so nothing was edited and the URP material converter was not run; the production materials are rebuilt with TCP2 or URP shaders anyway.

### M3. Greybox game (the playable vertical)

1. Short spike: how the reference stage maps onto a tall phone (§4.3). Compare against screenshots of the HTML prototype at a phone size.
2. `Game.unity` (the one scene change), built from prefabs: `Yard`, `Loop`, `StationView`, `TrainView`, `LoopMeter`, `BoosterBar`, `Panels`.
3. `GameController`: real time into fixed ticks (S5), drain events, drive views.
4. Input: pointer to grid cell (no colliders), like the prototype.
5. Placeholder win and fail panels.
6. A debug "autoplay solution" component.

**Done when:** the 8 levels play start to finish in the Editor, the autoplay run matches the golden replay's event order, a scene reload and re-entering Play mode leave no leaked state, and a PlayMode test plays level 1 to a win.

**M3 status: built on `feat/m3-greybox` and included in `master` (2026-11-21).** Open `Assets/CatExpress/Scenes/Game.unity` and enter Play mode. The `GameController` Inspector context menu has **Autoplay Stored Solution**. Continue advances the playlist, Retry restarts the same level, and Play again returns to level 1 after level 8.

- The level database is generated from the canonical playlist. The 60 Hz controller drives the unmodified M1 simulation, using its routes and state to place trains, stations and passengers. World and UI prefabs use simple original placeholder geometry and an existing Lato TMP font.
- The 70° orthographic camera starts at 4.5 world units at the 9:19.5 target. Board input maps taps onto the XZ plane. HUD and popup content fit the safe area and the centred play column.
- Runtime tests open the real scene, win the eight settled replays, compare each event stream to the golden trace, and cover carriage taps, boosters, refused and blocked taps, the fail panel, Retry, restart and scene reload. The existing EditMode suite still checks both replay policies.
- Checked portrait framing against the local Mode B prototype. Verified the portrait HUD in the Game View and fresh state after leaving and re-entering Play mode. See `PROJECT.md` §7 for the test and Console results.

### M4. Juice, audio, haptics (GDD §12)

Steam, sparkles, cat hop arc (drawn from simulation state), bubbles, loop meter and loop glow, the ten SFX mapped to events, haptics through Nice Vibrations. Tween convention per §4.6.

**M4 plan (approved by Ari 2026-11-21, branch `feat/m4-juice`).**
- **Scope:** the ten SFX mapped to sim events; haptics; steam, sparkles, wiggles, train bubbles ("Toot!", "!", "No room!"); loop meter pulse and flash; loop rail glow; station sign "✓ thanks!"; separate sound and haptics switches in config (no UI). **Out:** music, settings UI (M5), the production SFX list in GDD §12.2, device builds, final art.
- **Event map** (from the prototype source; `FeedbackDirector` listens to `GameController.EventDispatched` and never writes to the sim):

| Event | Sound | Visual | Haptic |
|---|---|---|---|
| TrainDeparted | `whistle` | 3-puff steam burst | clickety-clack |
| Toot | `brake` | wiggle, "Toot!" on the train, "!" on the blocker (`SimEvent.Other`) | warning |
| NoRoom | `brake` | wiggle, "No room!", meter and loop flash red | warning |
| TrainEmerged | `chuff` | — | clickety-clack |
| TrainOnLoop | `clack` | — | light click |
| CatHopped | `mew`/`mew2` alternating, pitch 0.95–1.10 | (hop arc exists in `BoardView`) | soft |
| CatLanded | — | 2 sparkles | — |
| StationDone | `bell` | 8 sparkles, sign "✓ thanks!" | medium |
| TrainHome | `home` | — | — |
| Won / OutOfMoves | `win` / `jam` | — / loop flashes red | success / failure |

- **Clickety-clack** (Ari's request): a short pattern of light transients in a rail-joint rhythm on departure and emerge, not a continuous rumble. Pattern in config.
- **Steam:** a puff every 0.26–0.34 s from moving engines (exit, emerge, loop, depot), skipped inside portals and the cat house (prototype `puff` rules). Particle billboards of `fx_steam1–3` and `fx_sparkle`. Bubbles on an Overlay canvas over the train's projected position, Raycast Target off. Loop glow by `MaterialPropertyBlock` tint (green, amber, red; pulse when full).
- **Config** (`Data/Config/`): an audio cue table (clip, volume, pitch range, per-family voice limit, cooldown, fixed voice pool; CF-12, validated per CF-7) and a feedback config (steam timing, sparkle counts, bubble durations, pulse period, haptic presets, the two switches). Up to 3 ticks per frame, so voice limits apply per frame.
- **Tools:** haptics through Feel MMF players (one per moment); wiggles, bubbles, pulses through DOTween; sound through the pooled cue player.
- **Assets:** the ten `sfx/*.mp3` and `fx_steam1–3`, `fx_sparkle`, `ui_bubble` from the pinned prototype artifact (placeholders). Ari allowed the `RailReference` kit for this private prototype phase (2026-11-21); KI-8 remains a release blocker.
- **Order:** imports and the plain C# mapping with EditMode tests, then MonoBehaviours, then prefabs and config assets, then one scene change (the `Feedback` prefab in `Game.unity`).
- **Done when:** existing tests and the 16 golden replays pass unchanged; new EditMode tests cover the event map (one per GDD §12.1 row), voice limits and config validity; a PlayMode autoplay of levels 1 and 8 with feedback on logs the cues with no exceptions; portrait capture of steam, bubbles and glow; scene reload and Play re-entry leak nothing; Console clean; `PROJECT.md` updated. **Not checkable here:** audio feel and haptics (no device).

**M4 status: built on `feat/m4-juice` (2026-11-21).** Done-when met in the Editor (`PROJECT.md` §7, "After M4"); audio and haptic feel not checked (no device). Deviations: the Crane lift plays `whistle` and the +2 loop booster plays `bell` (prototype parity); the blocker also wiggles; the station sign reads "thanks!" because the placeholder font has no "✓"; bubbles live on their own `Canvas_Banners` prefab (order 20). Placeholders to tune on a device: clickety-clack timings, voice limits, burst spacing, bubble pop. Follow-ups: `PROJECT.md` KI-9, KI-10.

### M4.1. Two-cell engine spike (side milestone, added at Ari's request, 2026-11-24)

**Status (2026-11-24): built and committed on `spike/engine-lab`. Ari adopted two-cell engines (`PROJECT.md` D15).** The eight converted drafts showed that straight conversions don't work (levels 1–5 became trivial, 6–8 very hard), so a new set of two-cell levels is being designed for Ari's approval.

**Goal.** Find out whether an engine that **really takes two yard cells** makes better puzzles: longer blockers, more burying, a different feel. This is a gameplay change, not a visual one. The spike makes it possible **per level**, plays 2 or 3 such levels, and ends with Ari's decision. The GDD (§5.2, and its 18 Nov "1.1 cells" decision) is updated only after that decision.

**Approach: a per-level field, `rules.engineCells`, default 1.** A level that leaves the field out behaves exactly as today, so the 8 prototype levels, their golden traces and the oracle (S3) keep working unchanged.

- **Hashes stay put (verified in code).** `LevelHash` puts a later field into its input only when the value differs from the default. `LevelWriter` already leaves `rules.stations` out when it equals its default, and `engineCells` follows the same pattern. So all 8 files and their `solution.for` and `metrics.for` hashes stay byte-identical, and the existing levels need no `simVersion` bump.
- **Moving length.** Each cell is one car slot when the train moves, so a 2-cell engine is naturally two car lengths on the ring, in the tunnel and on the loop. The gap rule (`L + 1.6` cars) and loop sizing then use the true length. This is the consistent choice and needs no special case (Q2).
- **Engine direction** stays `cells[0] − cells[1]`. Two neighbouring cells always lie in a straight line, so the engine can't bend. A train needs at least one carriage, so its minimum length becomes `engineCells + 1`.

**Every place that turns cells into carriages today (found by a code search, 2026-11-24).** All must read one `EngineCells` source; if one is missed, the back half of the engine silently drops a cat.

| Where | Today |
|---|---|
| `Core/LevelData/LevelModel.cs:61` | `Carriages => Cells.Count - 1` |
| `Core/LevelData/LevelValidator.cs:93, 172–177` | train length limits; each colour's carriages = 3 × its requests |
| `Core/Sim/SimTypes.cs:143–147, 164` | `Pass = Length - 1`; cats in cars `j ≥ 1`; `Carriages => Length - 1` |
| `Core/Sim/Simulation.cs:643` | drops check cars `i ≥ 1` |
| `Core/Sim/Simulation.cs:691` | cat-house entry uses `(Length - 1)` car lengths |
| `Core/Layout/LoopSizing.cs:33` | knapsack `units = cells - 1` |
| `Core/Layout/ReferenceLayout.cs:239, 313` | tunnel route and loop sizing from `Cells.Count` (true length, stays) |
| `Core/Bots/ReplayBot.cs:73`, `SoftLockProbe.cs:157` | read `Carriages` (fixed by the model change) |
| `Game/BoardView.cs:75, 169, 173, 238` | car 0 is the engine; links `Length - 1`; `i == 0` picks the engine model and the hint |
| `Levels` reader, writer, schema `level-v2.schema.json` | the new optional field |

**View.** `BoardView` makes one `TrainCarView` per cell. For a 2-cell engine, car slots 0 and 1 become **one rigid engine model**. It sits at their midpoint and turns along the car 1 → car 0 direction, so it reads right on corners and at the portal and cat-house edges. `TrainCar.prefab` is hand-tuned, so the long engine gets **its own prefab or a variant** and the 1-cell look doesn't change (Q4). The kit engine is about 2.26 carriages long, which fits two cells almost natively.

**Steps (CLAUDE.md §5 order).**
1. Core and Levels: the field, `EngineCells` used everywhere in the table above, the validator rules, and the schema. EditMode tests for a 2-cell engine: carriage count, which cars drop cats, loop sizing, minimum length, a round trip and the hash staying the same when the field is left out.
2. Game: the rigid long engine in `BoardView`, plus the new engine prefab or variant (Editor).
3. A 2-cell smoke level, converted by Claude from one prototype level and marked `timetabled` (not `ready`, so it can't ship). Played through the Level Lab (M4.2).
4. Ari designs 2 or 3 two-cell levels in the Level Lab, plays them and decides: adopt, adopt for some levels only, or drop.

**Done when:** all 16 golden replays, the 8 scene replays and every existing suite pass **unchanged**. The new tests pass. A 2-cell level plays to a win in Play mode with cats dropping only from carriages. Captures show the engine on a straight, on a corner and at a portal. Scene reload and Play re-entry leak nothing. Console clean. `PROJECT.md` updated. Then Ari's decision is recorded.

**Risks.** A missed `- 1` site, mitigated by the table above and a test that counts cats per car. Loop sizing on 2-cell levels gives a different car size and speed (expected; prototype levels are unaffected). Fewer trains fit on a 6×7 board (that is the thing being tested). The glow-strip work (G0) touches `BoardView.cs` and `Board.prefab`, so M4 must be closed first.

### M4.2. Level Lab v0 (side milestone, added at Ari's request, 2026-11-24)

**Status (2026-11-24): built and committed on `spike/engine-lab`**, tested in the Editor and in Play mode (the window's Play path loads drafts from `Data/Levels/Drafts/`). `LEVEL_DATA_DESIGN.md` §9 already names the tool "Level Lab" (planned for M6). This is its first, small version, built so the spike levels can be made and tried. M6 grows it.

**What it does** (an Editor window in `CatExpress.Editor`, idempotent and undoable per `unity-editor-tools.md`):
1. **New, open and save** level files in `Data/Levels/`. Saving goes **through the `Levels` formatter and writer**, never a JSON writer of its own, so files stay canonical. New ids continue the sequence (`lvl-0009`…) and are never reused.
2. **Paint the yard:** grid size, then trains drawn cell by cell from the engine back, colour per train, `engineCells`, `cap`, the timetable and the name. An ASCII-style preview of the board.
3. **Check** with the existing validator and file checks, issues listed with their codes (V1–V13). The stage is set from what the file has (`layout` → `coloured` → `timetabled` → `solved` → `ready`).
4. **Play in the Editor:** opens `Game.unity` with this level through an Editor-only test-direct path (SC-15). The shipping playlist and `LevelDatabase.asset` are not touched.
5. **Record a solution from play:** the accepted taps of a winning run become `solution.taps` with its `for` hash. They are then replayed with the settled `ReplayBot` to confirm a win (the solver's assumption). If that replay fails, the tool says so and doesn't save the solution.
6. **Measure:** random and adversarial win rates from `SoftLockProbe` (seeded), written to `metrics` as `realtime` with the bot and seed. Soft-locks are reported.

**Out (M6):** the solver, the generator, spec files, difficulty rating, the import-time check, special elements.

**Steps.** Pure helpers first (paint model, id allocation, solution recording, all EditMode-tested), then the window, then the test-direct path in `GameController` (Editor-only, `#if UNITY_EDITOR`), then the formatter round trip on every save.

**Done when:** a level made from scratch in the window saves, validates, plays in `Game.unity`, records a solution that the settled replay confirms, and gets measured metrics. The formatter leaves a saved file unchanged. Opening and saving a prototype level leaves it byte-identical. Existing suites pass. The Console stays clean. `PROJECT.md` and `LEVEL_DATA_DESIGN.md` §9 and §15 are updated.

**Risks.** Hand-recorded taps can win in real time but fail the settled replay (GDD R2): the tool reports it rather than storing a doubtful solution. Editor-only play must never leak into a build (`#if UNITY_EDITOR`, Editor assembly). The window writes level files, so it must never overwrite a file it didn't open (it asks first).

### Questions for Ari on M4.1 and M4.2 (each with a recommendation)

1. **Per-level field or a global switch?** **Recommend per level** (`rules.engineCells`, default 1). The prototype levels and the oracle stay intact.
2. **Is the engine also two car lengths while moving?** **Recommend yes.** It falls out of one cell = one car slot, keeps the gap rule honest, and needs no special case.
3. **Who designs the spike levels?** **Recommend you, in the Level Lab.** Claude converts one prototype level as a smoke test only.
4. **The long-engine look:** a separate prefab or variant, with today's 1-cell look unchanged? **Recommend yes.** `TrainCar.prefab` is hand-tuned.
5. **Editor-only test-direct play** overlaps decision 11 (level hot-reload, "ask before building"). **Recommend yes**, Editor-only, for both the Lab and M5.
6. **Order:** M4.2's window before the M4.1 view work, or after? **Recommend** Core first (M4.1 step 1), then the Lab (M4.2), then the long-engine view, then your levels. You can paint levels while the view is being made.
7. **Engine width:** still one cell wide? **Recommend yes** (2 long × 1 wide).
8. **Branches:** `feat/engine-cells` and `feat/level-lab`, each from `master` after M4 is merged. **Recommend** this split, so you can drop the spike without losing the tool.

### M5. Game flow (GDD §4.4, §7, §8, §11.4, §13, §16, §17.1, §19.6, §20)

**M5 status (2026-11-25).** The app shell on `feat/m5a-game-flow` adds Boot, Splash, MainMenu, a train-themed loading cover and a versioned progress save. Ari imported Sand Drop's MainMenu at `Assets/CatExpress/Scenes/MainMenu.unity`. It is the app-flow destination for returning launches and Game's Home actions. Its Play button opens the saved Cat Express level through the existing transition. MainMenu has Home, Shop and locked Gallery tabs, demo purchase confirmations, coin-priced booster offers, refill options, and saved settings. Game supports in-scene Retry and Continue, consumes saved booster stock, charges a heart after a final loss or confirmed in-progress exit, and returns Home after the final win. Revive, guided onboarding, and the remaining outcome work below are still open.

**Goal.** Turn the one-scene greybox into a game you can play session after session. The game boots, routes to a home screen, starts a level with a start card, ends in real win or fail panels, and keeps progress, hearts, coins, tickets and boosters between levels. Levels 1 to 3 teach themselves. A player can finish the 20-level production playlist, quit, come back and continue.

#### Gates before M5 starts

| # | Gate | Why |
|---|---|---|
| G0 | **Close M4.** Verify the loop glow strip (KI-10 item 1, uncommitted on `feat/m4-juice`): compile, run both suites, capture level 8 at five fill states, QA, commit. Then Ari merges `feat/m4-juice` into `master`. | One branch per milestone, cut from `master` (§5). M5 touches `GameController`, `GameHud` and `Board.prefab`, which M4 also changes. |
| G1 | **Ari decides S2** (§3). The revive can't be designed without it. | Options and their costs are in question Q1 below. |
| G2 | **Ari picks the cut** of M5 into sub-milestones (proposal below), and answers the questions that block the first one. | The outline is too big for one reviewable branch. |
| G3 | **M4.1 (two-cell engine spike) decided and M4.2 (Level Lab v0) merged.** | The M5c tutorial levels depend on the level layouts, and so on whether engines take two cells. |

#### Proposed cut (one branch each, from `master`, in order)

| Sub-milestone | Content | Branch |
|---|---|---|
| **M5a. Boot, services, save** | Boot and Splash scenes, `Bootstrap` and `Services` (SC-1 to SC-4), scene loader (SC-6), `LevelSession` (SC-5), versioned JSON save (SC-12, SC-13), `PerformanceConfig` (SC-11, CF-13), placeholder home screen with Play and a level list (decision 5), "which screen next" as a pure function (SC-7), Continue and Quit wired through it | `feat/m5a-boot-save` |
| **M5b. Economy and outcomes** | Hearts with refill (§16), coins and tickets on a win (§17.1), booster inventory across levels (§8), revive per S2 (§7.2), real panels: Level start, Win, Fail, Out of hearts (§11.4), with the `AD` paths through a fake ads service | `feat/m5b-economy` |
| **M5c. Onboarding and settings** | Tutorial for levels 1 to 3 plus booster unlocks (§13.2, §8), idle hint (§10), settings popup with sound, music, haptics and reduce motion (§20), the production TMP font (R8: restores "✓ thanks!") | `feat/m5c-onboarding` |

Each sub-milestone has its own done-when (below) and is merged by Ari before the next starts.

#### Scope

**In:** everything in the cut above. All real-money and ad moments go through **fake services** (`FakeAds` grants the reward instantly; no IAP).
**Out:** LevelPlay, Unity IAP, analytics and consent (M7). The Town and build tasks (M8; M5 only shows a ticket count). New levels, special elements and the generator (M6). Final art and the GDD §12.2 production SFX. Music content (only the switch). Device builds. Pre-level boosters (§8, TBD). Interstitials (§17.2, from level 12). The end-of-level speed-up (D14), unless Ari settles it (Q8).

#### Architecture

- **Services** (SC-3): one static `Services` lookup. Interfaces and their pure logic live in `Core` (no engine references): `ISaveService`, `SaveData`, `HeartClock`, `Wallet`, `BoosterInventory`, `FlowRules`, `TutorialScript`. Unity adapters live in `Game/Services/`: `JsonFileSave`, `MemorySave`, `FakeAds`, `UnityClock`. `Bootstrap` registers the adapters.
- **Every scene plays alone** (SC-2). `GameController` calls an idempotent `EnsureServices()`. Opening `Game.unity` directly still works, uses an in-memory save unless told otherwise (SC-15 test-direct toggle), and the existing PlayMode tests keep opening it directly.
- **Simulation changes, all defaulting to today's behaviour:**
  1. The starting booster counts come in through the constructor, defaulting to 1 Crane and 1 +2 loop. Today they are hard-coded in `Simulation`'s constructor. Changing a count changes no timing.
  2. A revive call whose effect depends on S2 (Q1). It clears `Ended`, resets the stuck timer to zero (§7.2) and emits a new `SimEventKind` appended at the end (enums are append-only).
  3. A hint limit (Q4), only if Ari picks a counted or cooldown hint. Hint time counts in ticks, so it pauses with the simulation.
- **Pure rules with EditMode tests** before any MonoBehaviour (CLAUDE.md §5):
  - `HeartClock`: count, max, next refill time, from a passed-in UTC now. Tests cover offline gaps, a clock set backwards, the cap and refill while full.
  - `Wallet`: coins and tickets, with the win reward and the perfect-run rule (no toots).
  - `BoosterInventory`: carry-over, the `AD` path at 0, and the unlock levels.
  - `FlowRules`: which screen next, covering first launch, a win, a fail, a quit, out of hearts and the last level.
  - `TutorialScript`: steps per level, what they wait for, and which input they allow.
  - `SaveData`: round-trip, migration, a corrupt file and the `.tmp` write (SC-12).
- **Panels** follow UI-15 and UI-16: a `PopupManager` on `Canvas_Popups` (order 30) with a shared `Dim`. The panels are saved inactive and built from the UI kit (decision 12). The simulation clock stops while a panel is open (S5), and boosters are disabled then (§8).
- **Config** (decision 8, CF-1 to CF-6): a new `EconomyConfig` holds rewards, prices, heart count and refill time, revive limits and unlock levels. A new `PerformanceConfig` holds the frame rate and keep-screen-on. Both are created in the Editor. **Every GDD TBD value goes in as a placeholder, labelled TBD in its tooltip,** until Ari sets it.
- **Copy:** panel titles and bodies come from GDD §7.3 and §11.4. English only (§20).

#### Steps (M5a shown in full; M5b and M5c follow the same order)

1. Pure `Core`: `SaveData`, `ISaveService`, `FlowRules`, `LevelSession` data, plus EditMode tests.
2. `Game/Services`: `Services`, `Bootstrap`, `JsonFileSave`, `MemorySave`, `SceneLoader` with the Editor fallback (SC-6), and the static resets (SC-4).
3. `GameController`: `EnsureServices()`, reading the level from `LevelSession`, and writing the result to the save through `FlowRules`. The existing autoplay and Retry paths stay unchanged.
4. Prefabs: `Bootstrap`, splash view, home screen view (Play, level list, coin and ticket counts), loading overlay only if a load is visible.
5. Scenes, last and minimal: `Boot.unity` and `Splash.unity` use prefab instances. The imported `Assets/CatExpress/Scenes/MainMenu.unity` uses Cat Express's EventSystem prefab and app services. Game uses the updated HUD prefab.
6. ⚙ **Build Settings scene list** (Boot, Splash, `Assets/CatExpress/Scenes/MainMenu.unity`, Game). This is a Project Settings change and needs Ari's explicit OK. Until then the SC-6 Editor fallback loads the scenes.
7. PlayMode tests for fresh Boot → Splash → Game, returning Boot → Splash → MainMenu, Game → Continue or Retry, Game → MainMenu → saved level and final win → completed MainMenu. Check direct Game isolation and run the save file tests in a temporary directory.

#### Files affected (expected)

| Kind | Files | Editor needed |
|---|---|---|
| Code, `Core` | new `Save/`, `Flow/`, `Economy/` and `Tutorial/` folders. `Sim/Simulation.cs` and `SimTypes.cs` get the starting counts, the revive and one appended event kind | no |
| Code, `Game` | new `Services/`, `Flow/` and `UI/` folders (popup manager, panels, home screen, settings). `GameController.cs` and `GameHud.cs` change | recompile |
| Tests | new EditMode files per rule. New PlayMode flow tests. Existing tests unchanged | run |
| Config assets | new `EconomyConfig.asset`, `PerformanceConfig.asset` | yes |
| Prefabs | new `Bootstrap`, `Canvas_Popups`, `PopupManager`, panels, home screen, tutorial hand and coach. `GameHud.prefab` changes (hearts and coins, and settings later) | yes |
| Scenes | new `Boot`, `Splash`, `Menu`. `Game.unity` minimal | yes |
| ⚙ Settings | Build Settings scene list (step 6) | yes, Ari's OK |
| Assets | production TMP font (M5c) | yes |
| Docs | this plan's status, `PROJECT.md` §2, §3 (scenes, content loading), §6, §8 (KI-5), §10 | no |

#### Risks

| Risk | Mitigation |
|---|---|
| A sim change shifts the golden replays | Every new sim input defaults to today's behaviour. Run every production level?s stored solution on the paired layout in EditMode and through the Game scene, plus the paired-layout soft-lock checks. Revive tests are separate. |
| S2 option (a) resizes the loop for every level | The loop, car size and timing would change, and all 16 traces and the parity fixtures would break. If chosen, apply the larger loop only after a revive, or regenerate the traces with Ari's OK and a `simVersion` bump. |
| Tests or the Editor write to the real save | Tests use `MemorySave` or a temporary folder. `persistentDataPath` is never touched by a test. |
| Statics leak across Play-mode runs or scene loads | SC-4 resets, plus a Play re-entry check in every done-when |
| Wall-clock cheating or clock changes refill hearts | Refill time comes from a passed-in clock. A clock set backwards never grants hearts (tested). |
| `Game.unity` stops playing alone | `EnsureServices()` plus a PlayMode test that opens it alone |
| Panel input leaks into the board | Popups block raycasts. The board ignores taps while a panel is open (tested). SC-8's restart safety net. |
| Three scene files and new prefabs are hard to review | Prefab-first, scenes made of instances only, every scene change listed in words |
| GDD values are TBD | Placeholders in `EconomyConfig`, marked TBD. No TBD is reported as decided. |

#### Done when (per sub-milestone)

- **All:** Console clean beyond the §7 baseline. All EditMode and PlayMode tests pass, including the production playlist replays on the paired layout. New pure rules have EditMode tests named with their GDD section. Scene reload and Play re-entry leak nothing. `git diff --stat` shows only intended files, and `EditorSettings.asset` is restored after PlayMode runs. `PROJECT.md` is updated.
- **M5a:** Fresh Boot → Splash → Game and returning Boot → Splash → MainMenu work in Play mode. A regular win advances the saved level and the final win returns to MainMenu. Quit and re-enter Play resumes from the save. A corrupt save starts fresh and keeps a `.corrupt` copy. `Game.unity` still plays alone.
- **M5b:** a fail costs a heart and a quit counts as a fail. At 0 hearts the Out of hearts panel blocks the level. A win pays coins and tickets. Boosters carry over and show `AD` at 0. The revive works per S2, once per attempt via the fake ad, and a PlayMode test unsticks the §2.4 state (or shows the agreed fallback if Q1 is (c)).
- **M5c:** levels 1 to 3 play through their tutorial with only the allowed taps. The unlocks fire at their levels. The settings switches work and persist. "✓ thanks!" renders.
- **Not checkable here:** feel on a device, the real ad and IAP flows (M7), and the 5 outside testers from GDD §21 phase 3.

#### Questions for Ari (each with a recommendation)

1. **S2: how the revive and the +2 loop interact with the physical loop.** (a) Lengthen the loop: changes car size and timing on every level, so the traces must be regenerated. (b) Keep both logical, and have the revive also resolve a tunnel-stuck state, for example by sending one loop train home: a new sim rule with a `simVersion` bump. (c) Accept the loss: no code, but it breaks the §7.2 promise. **Recommend (b):** it keeps every trace and level as it is and keeps the promise.
2. **The cut M5a / M5b / M5c.** **Recommend as proposed.**
3. **The home screen form** (decision 5). **Recommend** a placeholder Menu scene with Play, a level list and coin and ticket counts. The Town is M8.
4. **Hint:** free with a cooldown, or counted (§8, §22.3)? **Recommend** free with a 10 s cooldown (the GDD's suggestion), counted in sim ticks.
5. **Do restart and quit cost a heart** (§10, §22.3)? **Recommend:** quit costs one (GDD §4.4). Restart costs one only after a move.
6. **Heart count, refill time, rewards and prices** are all TBD in the GDD. **Recommend** the GDD suggestions as placeholders: 5 hearts, 30 min, 20 coins per win, +10 for a perfect run, revive 150, Crane 120, +2 loop 100, refill 300. Tickets have no suggestion yet.
7. **Unlocks:** the GDD unlocks +2 loop at level 9, but only 8 levels exist. **Recommend** Hint from level 1, Crane at 6, +2 loop at 8 until M6 adds levels.
8. **The end-of-level speed-up** (D14). **Recommend** leaving it out of M5 unless you settle its trigger and amount now. It is a sim rule and needs a `simVersion` bump.
9. **Dev panel** (decision 11: approved in principle, ask before building). **Recommend** building it in M5a (go to level, force win or fail, set hearts and coins, reset save), compiled out of release.
10. **Tutorial details** (§13.2 is TBD). **Recommend** the §13.2 table as written: a hand, dimming and one coach line per level, with the board accepting only the pointed train.
11. **Phase 3 gap.** §1 maps GDD phase 3 to M4 + M5, but phase 3's exit criteria need 20 levels and final art, which M5 won't deliver. **Recommend** recording that phase 3 closes only after M6 content and an art pass.
12. **Fake ads.** **Recommend** that the `AD` buttons grant the reward at once in M5, behind `IAdsService`, with LevelPlay replacing it in M7.

### M6–M9 (outline only)

| Milestone | Content | GDD |
|---|---|---|
| M6 Content pipeline | Generator and solver as an Editor tool (port or call the Python tools, D9), level format, the special elements one at a time (crates, freight, luggage, locked, gates, mixed, express, busy platform), each with solver support, stuck-check impact and a golden replay | §9, §14 |
| M7 Monetization and analytics | LevelPlay, Unity IAP, events, consent | §17, §18 |
| M8 Whisker Junction | Town, tickets, build tasks | §15 |
| M9 Soft launch | Device tests, performance (60 fps on mid-range Android), builds, store assets, CPI test | §17.5, §19.7, §21 |

---

## 6. Verification strategy

- **Rules:** EditMode tests, GDD section in the test name. No rule is done without one.
- **Golden replays:** stored solutions through the real simulation, with both policies. Run with `unity test` (Editor closed) or through the MCP (Editor open).
- **Soft-lock:** the per-tick invariant, the adversarial bot and the watchdog.
- **Oracle:** the prototype itself decides whether a failure is a port bug (S3).
- **Views:** PlayMode test per milestone, plus screenshot comparison with the prototype (built-in browser pane for the HTML, `manage_camera` for Unity).
- **Always:** Console baseline in `PROJECT.md` §7, scene-reload and re-enter-Play-mode checks (`AGENTS.md` §7).
- **Not covered until a device exists:** touch feel, haptics, performance on phones.

---

## 7. How the work is run

- One agent at a time changes the Editor, scenes and prefabs. Core code and tests are plain files, so they can be written in parallel without the Editor.
- Sub-agents (Haiku or Sonnet, per `CLAUDE.md`): spec extraction from the prototype, test writing, review of finished code. A stronger model only after asking.
- Every sub-agent report is verified before use.
- **Editor and tests (checked during M0).** The Unity Editor (2022.3.62f3) can be open or closed. With it open, run tests through the MCP `run_tests` tool; the CLI `unity test` then refuses ("already open in a running Editor"). With it closed, use `unity test --mode EditMode`. The MCP drops its connection briefly during a refresh or domain reload and recovers by itself.

---

## 8. Risks

| Risk | Mitigation |
|---|---|
| Golden replay fails in Unity | Port bug on levels 1–8 (the oracle passes). Fix the port; never weaken the test. |
| Tunnel soft-lock (R1) | Reproduced in the prototype with the +2 booster (§2.4). S1 rule, invariant, bots with raised `cap`, and watchdog in M1. |
| Loop shape and timing differ across devices | Reference layout (§4.3), settled by the M3 spike for tall phones |
| Variable-to-fixed time step changes feel | Compare event order exactly, timing roughly; calibrate speeds on one level and record the constants |
| Sprites too small (256–300 px) | Ask whether masters exist (M2) before agreeing pixels-per-unit |
| Asset import settings (Sprite mode, PPU) are hard to change later | Agree once in M2 |
| Game name still pending (D10) | Keep folder and namespace names in one place so a rename is cheap |
| URP migration breaks Feel or TCP2 | Own branch (M2), after M1 |

---

## 9. Decisions and inputs needed from Ari

| ID | Decision | Recommendation |
|---|---|---|
| P1 | Approve this plan and the order (core before project setup) | **Approved by Ari (2026-11-20).** M1 needs no setting change. |
| P2 | Splines | Skip for phase 2 |
| P3 | Reference layout in the core (§4.3) | Yes, now backed by measurements |
| P4 | Fixed 60 Hz tick, integer-tick timers rounded up, float distances, 3 ticks per frame at most, pause stops simulation time (S5) | Yes |
| S1, S2 | Rule changes from §3 | S1: **approved** (the tunnel-stuck rule). S2: choose (a), (b) or (c) before M5. |
| D1 | Copy the GDD and prototype source into `Docs/reference/` | Yes |
| D4 ⚙ | Project setup pass (M2) | Approve as one batch before M2 |
| D5 | Tween convention (§4.6) | As written |
| D7 | `.claude/rules/` and `README.md` | Create in M0 |
| D9 | Level format | JSON for levels, ScriptableObjects for balance. The Python tools (`gen_train.py`, `retune_b.py`, `make_sfx.py`) are only needed from M6. |
| D10 | Namespace and folder name | `CatExpress` for now |
| Question | Are the sprites and sounds published with the prototype the master files? | Needed before M2 |
