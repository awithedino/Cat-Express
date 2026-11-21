# Cat Express: implementation plan for Unity

| | |
|---|---|
| Status | **v0.3, approved by Ari on 2026-11-20**, including S1 (the tunnel-stuck rule). M0 through M2 are in `master`. M3 implementation and verification are recorded below. See `PROJECT.md` §10 for current decisions. |
| Inputs | GDD v1.0 (2026-11-19), the HTML prototype "Mode B" **source** (read in full for its rules code) and **run headless as an oracle**, `PROJECT.md`, the live project |
| Rule | Items marked ⚙ change a package or a Project Setting and need Ari's explicit OK (`AGENTS.md` §1). |
| Scope | M0–M4 are planned in detail. M5–M9 are outlined and get their own plan when reached. |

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

### M5–M9 (outline only)

| Milestone | Content | GDD |
|---|---|---|
| M5 Game flow | Boot scene, level select, real panels and copy, hearts, coins and tickets, save data, revive (S2), booster inventory, tutorial levels 1–3, settings | §4.4, §7, §11, §13, §16, §19.6 |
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
