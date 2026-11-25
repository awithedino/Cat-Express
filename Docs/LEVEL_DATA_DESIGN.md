# Level data format: design (milestone M0.1)

| | |
|---|---|
| Status | **v0.2, decisions answered by Ari on 2026-11-20** (every recommendation accepted; see §13). Reviewed with the advisor. **Built in milestone M0.1; see §15 for what was delivered and what differs.** Open: L10 (how often levels are hand-edited). |
| Question | What level data structure makes it easy for a tool to **generate, validate, solve, rate, hand-tweak and reproduce** levels, and still carry the GDD's later special elements? |
| Inputs | GDD §5, §9, §14; the 8 prototype levels in `Docs/reference/levels-v1.json` (called **v1** here; it lived in `Assets/CatExpress/Data/Levels/` until M0.1); the approved implementation plan; the package lock |
| Labels | **verified** = checked against the files; **inferred** = deduced, not checked at the source; **proposed** = a suggestion for Ari |

---

## 1. What the format must do

| # | Need | Why |
|---|---|---|
| G1 | A tool can write a complete, valid level with no human edit | Content pipeline (GDD §14.6, plan M6) |
| G2 | The same file serves a hand-authored and a generated level | Tutorial levels 1–3 and later fixes are hand work |
| G3 | A generator can work in **stages** and save partial results | GDD §14.2 is a pipeline |
| G4 | A level can be **reproduced**: spec, seed and generator version are recorded | Debugging, re-tuning, trust |
| G5 | Measured difficulty is stored, says **what measured it**, and **cannot silently go stale** | The capacity cliff makes stale numbers dangerous (GDD §14.3) |
| G6 | GDD §9 elements (crates, luggage, gates, freight, locked, mixed, express, busy platform) **fit without redesign** | Content grows every 5–10 levels |
| G7 | Readable diffs and stable bytes in Git | A solo developer reviews tool output |
| G8 | Language-neutral | Ari's Python tools (`gen_train.py`, `retune_b.py`) may keep producing levels (D9) |
| G9 | One validator, shared by the game, the Editor tool and CI | Same rules everywhere |
| G10 | No derived data stored as truth | Loop size and layout come from the core (plan §4.3) |

---

## 2. What we have today (v1) and its limits

Keys per level: `name`, `w`, `h`, `cap`, `queue`, `rate`, `rounds`, `solution`, `trains[{cells, dir, color}]` (**verified**).

- **`dir` is redundant.** In all 8 levels it equals `cells[0] − cells[1]` (**verified**). A second copy can disagree with the first.
- **`solution` refers to trains by list position.** A tool that reorders or inserts a train silently breaks it.
- **`rate` has no provenance.** The prototype says 0.255 for level 4. Our real-time random bot won 3 of 20 games on the same level (plan §2.4): a different model, policy and tap rhythm. A bare number can't say which.
- **`rate` values are all multiples of 1/400** (0.6625 = 265/400, 0.255 = 102/400, 0.3 = 120/400, 0.27 = 108/400, 0.3025 = 121/400), so each was probably measured over 400 games (**inferred**).
- **One colour per train, one integer per timetable entry.** Mixed trains (§9.2) and the 6-cat busy platform (§9.3) don't fit.
- **No identity, origin, seed, stage, note, tags, blockers or specials.** Everything is in a single file.

---

## 3. Principles

1. **Playable data and measured data are separate blocks.** Measurements carry a hash of the playable data they describe.
2. **Playable data is all integers** (and strings, bools). No floats, so nothing depends on rounding or float formatting in another language.
3. **Stable ids, not positions.** Levels, trains and blockers have ids. Two orders matter and are written down: trains are processed in ascending `id` (the loader sorts them; simulation tie-breaks depend on it), and the timetable order is meaningful and is **never sorted**.
4. **Typed entries for anything that will grow.** `{"type": "crate", ...}`. An unknown type, kind or field is a validation **error**, never ignored. Each new element bumps the schema.
5. **Stage-gated.** A level has a `stage`; only the last stage ships.
6. **Defaults are omitted in files.** An absent field means its default. The **hash** is computed on the normalised form (defaults filled in), so `count` absent and `count: 3` describe, and hash as, the same level.
7. **A formatter, not a hand-written pretty-printer.** One command (in `CatExpress.Levels`) writes the canonical file layout. Tools in any language may write any valid JSON, then run the formatter before commit. CI checks that committed files equal the formatter's output.
8. **Derive, don't duplicate.** Anything computable from the playable data is not stored as truth.

---

## 4. The model

One level is one JSON file. Blocks, and who may write them:

| Block | Holds | Written by |
|---|---|---|
| `schema`, `id`, `name`, `note`, `tags`, `origin`, `stage` | Identity and status | human or generator |
| `grid`, `rules` | Yard size, loop capacity, station count | human or generator |
| `trains` | The parked trains | human or generator |
| `blockers` | Typed obstacles | human or generator |
| `timetable` | Station requests, in order | human or generator |
| `solution` | One tap order by train id, plus the hash it is valid for | solver |
| `tutorial` | Optional scripted guidance (levels 1–3) | human |
| `gen` | Provenance | generator |
| `metrics` | Measured numbers, plus the hash they describe | solver and tuner |

Level **order**, **sections**, **bosses** and **hard levels** live in the playlist (§7), not in the level file.

### 4.1 Example: prototype level 3 in v2 (the real file, as the formatter writes it)

```json
{
  "schema": 2,
  "id": "lvl-0003",
  "name": "Two platforms",
  "origin": "prototype",
  "stage": "ready",
  "grid": { "w": 4, "h": 5 },
  "rules": { "cap": 5 },
  "trains": [
    { "id": 0, "color": 2, "cells": [[1, 1], [0, 1], [0, 2], [0, 3]] },
    { "id": 1, "color": 0, "cells": [[1, 0], [2, 0], [2, 1]] },
    { "id": 2, "color": 1, "cells": [[1, 2], [1, 3], [2, 3], [3, 3]] },
    { "id": 3, "color": 0, "cells": [[2, 4], [3, 4]] },
    { "id": 4, "color": 1, "cells": [[3, 0], [3, 1], [3, 2], [2, 2]] }
  ],
  "timetable": [
    { "color": 1 },
    { "color": 2 },
    { "color": 1 },
    { "color": 0 }
  ],
  "solution": {
    "taps": [1, 4, 0, 2, 3],
    "for": "sha256:dc846574dbc7252ba07b4316f39df76cc29959a17db40bb0a14c352c751d672a"
  },
  "metrics": {
    "for": "sha256:dc846574dbc7252ba07b4316f39df76cc29959a17db40bb0a14c352c751d672a",
    "simVersion": "proto-instant-1",
    "escapeRounds": 3,
    "randomWinRate": {
      "model": "instant",
      "bot": "prototype-offline",
      "wins": 265,
      "games": 400,
      "inferred": true
    }
  }
}
```

### 4.2 Fields that will grow (illustrative, **not final**)

Only the **mechanism** is fixed now: typed entries, strict unknown-type errors, a schema bump per element. The fields below show the shape and are defined for real with each element's milestone (plan M6).

```json
"blockers": [
  { "type": "crate",   "cell": [2,1] },
  { "type": "luggage", "cell": [0,0], "count": 2 },
  { "type": "gate",    "at": "cell or edge: defined when gates are built (GDD §9.1 allows both)" }
],
"trains": [
  { "id": 5, "color": 0, "cells": [[1,4],[1,3],[1,2]], "lock": 2 },
  { "id": 6, "color": 1, "cells": [[3,0],[3,1],[3,2],[2,2]], "cats": [1, 3, 1] },
  { "id": 7, "color": 4, "cells": [[0,2],[0,3],[0,4]], "kind": "freight" }
]
```

- `lock`: colour whose station must complete first (GDD §9.2).
- `cats`: one colour per **carriage** (engine excluded). Absent means every carriage carries `color`. Mixed trains set it.
- `kind: "freight"` means no cats and goes home on its first pass; `cats` is **forbidden** with it (one encoding, not two).
- Express trains need no field: they are 5–6 cells.
- A busy platform is a timetable entry `{ "color": 1, "count": 6 }`; `count` defaults to 3 (GDD §5.3).

---

## 5. Field reference (v2, proposed)

| Field | Type | Rule |
|---|---|---|
| `schema` | int | `2` |
| `id` | string | `lvl-NNNN`. Never reused or renamed. The file name is `<id>.json`. |
| `name` | string | Shown on the start card |
| `note` | string, optional | Localisation key for the "what's new" line (GDD §4.4) |
| `tags` | string[] | Free labels such as `tutorial`. **Not** for boss or hard (the playlist owns those). |
| `origin` | `"hand"` \| `"generated"` \| `"tweaked"` \| `"prototype"` | `tweaked` = generated, then edited by hand |
| `stage` | see §6 | |
| `grid` | `{ w, h }` | Coordinates: `x` right, `y` down, `(0,0)` top-left, as in the prototype. Up is toward the loop. |
| `rules.cap` | int | Loop capacity in carriages (engines are free, GDD §5.5) |
| `rules.stations` | int, default 3 | The "extra platform" pre-level booster (GDD §8) would set 4 |
| `rules.engineCells` | int, default 1 | Each train starts with 1 or 2 engine cells. Omitted when 1. |
| `trains[].id` | int | Unique within the level |
| `trains[].color` | int | Colour id (GDD §3.3). For mixed trains: the engine and body colour. |
| `trains[].cells` | `[x,y][]` | Engine first; each cell touches the previous one. Direction of travel = `cells[0] − cells[1]`. |
| `trains[].cats`, `.lock`, `.kind` | optional | §4.2 |
| `blockers[]` | typed | §4.2 |
| `timetable[]` | `{ color, count? }` | In order. The first `rules.stations` entries open at the start. |
| `solution.taps` | int[] | Train **ids**, in tap order |
| `solution.for` | string | Hash of the playable data (§6.3) |
| `tutorial` | optional | Steps that point at a train id, with a key for the text |
| `gen` | optional | `{ specId, specHash, seed, generator, version }` |
| `metrics.for` | string | Hash of the playable data the numbers describe |
| `metrics.simVersion` | string | Version of the real-time rules and `ReferenceLayout`. A change makes real-time metrics stale even if the level hash is the same. |
| `metrics.<rate>` | `{ model, bot, botVersion, seed, wins, games }` | `model` is `"instant"` or `"realtime"`. Wins and games are **integers**; there is no float rate in the file. |
| `metrics.escapeRounds` | int | A cache of a value computable from the layout; the validator recomputes and compares it once the core exists |
| `metrics` other | `minSolvableCap`, counts | |

Not stored: loop perimeter, entry and switch positions, drop points, loop speed, exit route lengths, number of colours or carriages.

---

## 6. Stages, validation and staleness

### 6.1 Stages

| `stage` | Meaning | Required |
|---|---|---|
| `layout` | Trains and blockers placed | `grid`, `trains[].cells` |
| `coloured` | Colours assigned | + `color`, `cats` |
| `timetabled` | Requests made | + `timetable`, `rules.cap` |
| `solved` | A solution exists | + `solution` |
| `ready` | Tuned and approved. **The only stage that ships.** | + `metrics` whose hash matches |

A generator can stop at any stage and save, and a human can finish the rest.

### 6.2 Validation: two layers

**Format layer** (`CatExpress.Levels`, works on raw JSON):

| ID | Rule |
|---|---|
| V10 | `solution.for` and `metrics.for` equal the hash of the playable data. No simulation needed. |
| V11 | The file equals the formatter's output |
| V12 | Unknown `type`, `kind` or field is an error. Fields starting `x-` are tool notes and are ignored. |
| V13 | The file name matches `id`; ids are unique; every playlist entry has a file and every file is in the playlist |

**Semantic layer** (`CatExpress.Core`, works on `LevelDef`):

| ID | Rule | From stage |
|---|---|---|
| V1 | All numbers in range; train ids unique | all |
| V2 | Every cell inside the grid; no two trains or blockers share a cell | `layout` |
| V3 | Each train's cells form a connected path; one to five carriage cells after its `rules.engineCells` engine cells | `layout` |
| V4 | Every colour id exists in the palette | `coloured` |
| V5 | `cats` length equals the carriage count | `coloured` |
| V6 | Per colour, carriages carrying it equal the sum of its timetable counts (GDD §5.4) | `timetabled` |
| V7 | Every `lock` colour appears in the timetable | `timetabled` |
| V8 | `rules.cap` is at least the carriage count of the longest train | `timetabled` |
| V9 | `solution.taps` replays to a win in the real simulation with the **settled** policy. A failure of the stress policy is a **warning**, not an error. | `solved` |

**Until M1 exists** the semantic layer runs V1–V8 only, and V9 is switched on when the simulation lands. The 8 prototype levels are already known to pass V9 (plan §2.2), so enabling it won't turn CI red unexpectedly.

### 6.3 The hash

`sha256` of the **normalised** playable blocks `blockers`, `grid`, `rules`, `timetable`, `trains` (defaults filled in; trains sorted by id; timetable order kept), as compact JSON: sorted keys, no whitespace, UTF-8. In Python:

```python
hashlib.sha256(json.dumps(playable, sort_keys=True, separators=(",", ":"), ensure_ascii=False).encode()).hexdigest()
```

`solution`, `metrics`, `gen`, names, notes and tags are not hashed. Change a train and the hash changes, so the stored solution and metrics are known stale and CI says so.

**Stability rule for later schemas.** The defaults of schema 2 (`count`, `stations`) are filled in. A field added later (`engineCells`, `cats`, `lock`, `kind`, blocker types) enters the hash input **only when it differs from its default**. Then a schema bump never makes a stored `solution.for` or `metrics.for` stale (V10) when no level changed, and the Python one-liner above stays valid.

---

## 7. Files, playlist and loading

```
Assets/CatExpress/Data/            ships with the game
  Levels/lvl-0017.json …           one file per production level
  Levels/Drafts/                  Level Lab drafts outside the playlist
  Levels/Regression/              Archived one-cell levels outside the gameplay test suite
  Playlist.json                    THE TRUTH for order, sections, boss and hard levels, "introduces"
  LevelDatabase.asset              generated from the playlist (TextAsset references, in order)
Tools/LevelSpecs/lvl-0006.spec.json …   generator inputs: not runtime data, outside Assets/
Docs/reference/levels-v1.json      the M0 file, kept as the migration source
```

- The **playlist is the truth**; the database asset is generated from it by a menu command; V13 checks they match.
- The **level number is the position** in the playlist. Reordering never renames a level, and analytics (GDD §18) key on `id`.
- Boss (every 10th) and hard (every 5th) levels (GDD §14.5) are **playlist fields**; the economy (boss tickets and coins) reads them from there.
- Spec files and the legacy file are tool inputs, so they sit outside `Assets/`: they never ship, and Python can edit them without `.meta` churn.
- Why one file per level: a tool run touches only the levels it changed, two edits don't conflict, a diff is one level.
- Loading: the database asset, not `Resources/Levels` (`Resources` ships everything and its paths are API, `AGENTS.md` §4). It can move to Addressables later without touching the format.

---

## 8. How a generator uses it

### 8.1 Spec (input)

```json
{
  "schema": 1,
  "levelId": "lvl-0006",
  "name": "Kitten commute",
  "grid": { "w": 5, "h": 5, "holes": 2 },
  "trains": { "count": 7, "lengths": { "2": 1, "3": 4, "4": 2 } },
  "colors": [0, 1, 2],
  "capacity": { "strategy": "tightest-solvable", "slack": 0 },
  "burying": { "roundsMin": 4, "roundsMax": 4 },
  "elements": { "crates": 0 },
  "targets": { "randomWinRate": { "model": "realtime", "min": 20, "max": 30, "games": 400 } },
  "seed": 20261120,
  "attempts": 5000
}
```

`capacity.strategy = "tightest-solvable"` matters most: capacity is the steepest lever (GDD §14.3), so the tool searches for the smallest `cap` the solver can still solve, then adds `slack`. Targets are integer percentages with a stated model and game count.

### 8.2 Pipeline (GDD §14.2) and the stages

| Step | Output stage |
|---|---|
| 1. Partition into snake paths and orient each | `layout` |
| 2. Escape rounds: reject jams and layouts outside the burying range | `layout` |
| 3. Assign colours (each colour's carriages a multiple of 3) | `coloured` |
| 4. Build the timetable (one request per 3 carriages, shuffled) | `timetabled` |
| 5. Solve (instant model); reject unsolvable layouts | `solved` |
| 6. Replay in the real simulation; measure bots; pick the candidate in the target band | `ready` |

### 8.3 Reproducibility

`gen` records the spec hash, seed and generator version. **The level file is the truth, not the seed**: a different generator build may give a different level from the same seed.

### 8.4 Hand edits

An edited generated level becomes `origin: "tweaked"`. The hash changes, so `solution` and `metrics` are stale until the tool re-solves and re-measures. The edit is kept.

---

## 9. Where the code lives (proposed)

| Piece | Assembly | Notes |
|---|---|---|
| `LevelDef` (plain objects), semantic validator V1–V9 | `CatExpress.Core` | No Unity, no JSON |
| Reading and writing JSON, the formatter, defaults normalisation, the hash, format validator V10–V13, migrations | **`CatExpress.Levels`** (new; no engine references; references Core and Newtonsoft.Json) | Used by Game, Editor tools, tests, a headless generator |
| `LevelDatabase`, loading | `CatExpress.Game` | |
| Import-time check (`AssetPostprocessor`) | `CatExpress.Editor` | Logs validation errors on import |
| Level Lab v0 authoring helpers | `CatExpress.Levels` | Draft edits, stage inference, settled solution checks, seeded measures and canonical save text |
| Level Lab v0 window | `CatExpress.Editor` | Authors drafts and starts an Editor-only playtest |
| CI test | EditMode | Load every playlist entry, validate, formatter check, replay solutions (V9 from M1) |

### 9.1 The JSON library (⚙ needs Ari)

`com.unity.nuget.newtonsoft-json` 3.2.1 is in the project **only because `com.coplaydev.unity-mcp` requires it** (**verified** in `packages-lock.json`). The MCP package is an Editor development tool that floats on a git branch (KI-6); if it were removed, runtime level loading would break. Proposal: **add Newtonsoft as a direct manifest dependency** (a package change, needs approval).

Newtonsoft uses reflection, and IL2CPP code stripping on Android and iOS can remove the types it needs. Proposal: parse through `JToken` into explicit constructor code, with **no reflection-based deserialisation**, which also gives error messages with the JSON path. As a fallback, `link.xml` or `[Preserve]`.

**M0.1 step 0, a spike:** prove that an asmdef with `noEngineReferences: true` can reference `Newtonsoft.Json.dll` (precompiled reference, `overrideReferences: true`) and compile.

---

## 10. GDD §14.1 vs this design

GDD §14.1 is the source of truth for level data, so each difference is listed for Ari's decision:

| GDD §14.1 | This design | Reason |
|---|---|---|
| `w`, `h` | `grid { w, h }` | Groups yard facts |
| `queue` (ints) | `timetable` (objects with optional `count`) | Busy platform (6 cats) |
| `trains[].dir` | **Derived**, not stored | Redundant in all 8 levels |
| `solution` (indices) | `solution.taps` (train ids) + `for` hash | Survives reordering; detects staleness |
| `rate` | `metrics.<rate>` with model, bot, wins, games | Provenance; integers |
| `rounds` | `metrics.escapeRounds` (cache) | Derivable |
| `blockers[]` | `blockers[]` (typed) | As in the GDD |
| `specials[]` | Fields on trains and timetable (`lock`, `cats`, `kind`, `count`) | Specials are properties of a train or a station, not a separate list |
| `note` | `note` (a localisation key) | Localisation (GDD §20) |
| `boss` | **Playlist** field | GDD §14.5 defines bosses by position |
| `seed` | `gen.seed` | Provenance block |

If Ari agrees, the GDD copy in `Docs/reference/` gets a §14.1 update (the repo copy is now the working copy).

---

## 11. Migration from v1

1. A one-time script converts the 8 prototype levels: drop `dir` (after checking it equals the derived value), add ids, convert `solution` indices to train ids, move `rate` and `rounds` into `metrics` (marking the game count as inferred), set `origin: "prototype"` and `stage: "ready"`.
2. A test proves it is lossless: expand v2 back to v1 and compare with the original.
3. Move the M0 file to `Docs/reference/levels-v1.json`, and update the M0 smoke test that reads it.
4. The validator fills `solution.for` and `metrics.for` once the hash code exists.

---

## 12. Alternatives considered

| Option | Why not (proposed) |
|---|---|
| One big file | Every tool run rewrites it; conflicts; unreadable diffs |
| ScriptableObjects as the source | Hard for external tools; YAML diffs; Python can't write them |
| ASCII grid as the source | Snake paths bend and can touch themselves, so a character grid is ambiguous. An ASCII **preview** printed from the data (for test failures and diffs) is still a good idea. |
| Binary format | No benefit for 150–200 small levels |
| Keep `dir`, `rate`, `rounds` as they are | The problems in §2 |
| Store loop geometry per level | Derived; would disagree with the core |
| Reflection-based `JsonConvert` | IL2CPP stripping risk (§9.1) |

---

## 13. Decisions and questions for Ari

**Answered on 2026-11-20:** the technical batch (L2–L5, L7–L9 plus the hash, formatter, validation split and file-location rules): **accepted as written**. L12 (deviations from GDD §14.1): **accepted; the GDD copy in `Docs/reference/` gets a §14.1 update to match the final format** (done when M0.1 builds it). L1 (generator language): **decide at M6**. L11 (Newtonsoft as a direct dependency): **approved**; it is added when M0.1 starts. **Still open:** L10.

| ID | Decision | Recommendation |
|---|---|---|
| L1 | Generator language: C# in the Editor, Python producing JSON, or both. Where are the Python tools? | The format works for either. Decide at M6; share the Python tools' real output so the format can be checked against it. |
| L2 | One file per level + playlist as the truth | Yes |
| L3 | Spec files separate, outside `Assets/` | Yes |
| L4 | `dir` derived | Yes (verified redundant) |
| L5 | `solution` by id; measured numbers in `metrics` with provenance and integer counts | Yes |
| L6 | Reserve the GDD §9 extension mechanism now, define element fields later | Yes |
| L7 | Staged levels; only `ready` ships | Yes |
| L8 | New assembly `CatExpress.Levels` | Yes |
| L9 | `LevelDatabase` asset, generated from the playlist | Yes |
| L10 | How often will you hand-edit generated levels? | Sets how much to invest in `tweaked` handling and the ASCII preview |
| L11 ⚙ | Make `com.unity.nuget.newtonsoft-json` a direct dependency | Yes |
| L12 | The §10 deviations from GDD §14.1 | Accept, then update the GDD copy |

---

## 14. M0.1 work after approval

1. **Spike:** Newtonsoft from a `noEngineReferences` asmdef (needs L11 for the package).
2. Final field reference and a JSON Schema file.
3. `CatExpress.Levels`: reader (via `JToken`), formatter, normalisation, hash, V10–V13.
4. `CatExpress.Core`: `LevelDef` and V1–V8.
5. v1 to v2 conversion and the lossless test; move the legacy file.
6. EditMode tests: one pass and one fail per rule, formatter stability, hash stability (including the Python one-liner agreeing with C# on a fixed example).
7. Update `PROJECT.md`, `AGENTS.md` and the plan.

Out of scope for M0.1: the simulation, the solver, the generator, the Level Lab window, V9.

---

## 15. As built (M0.1, 2026-11-20, branch `chore/foundations`)

**Delivered**
- `com.unity.nuget.newtonsoft-json` 3.2.1 is now a **direct** dependency (`Packages/manifest.json`, approved as L11).
- Spike passed: an asmdef with `noEngineReferences: true` compiles against `Newtonsoft.Json.dll` (`CatExpress.Levels`).
- `CatExpress.Core.LevelData`: `LevelDef`, `TrainDef`, `Cell`, `TimetableEntry`, `LevelStage`, `ValidationIssue` and `LevelValidator` (rules V0 to V4, V6, V8).
- `CatExpress.Levels`: strict reader through `JToken` (no reflection), the formatter (`LevelWriter`), the hash (`LevelHash`), file checks V9 (sanity), V10 to V13 (`LevelFileChecks`), `LevelFolder` (check and format a folder), `LevelMigrations` (v1 to v2).
- `CatExpress.Editor`: menu commands **CatExpress > Levels > Format all level files** and **Validate all level files**.
- Data: `Assets/CatExpress/Data/Levels/lvl-0001.json` to `lvl-0008.json` and `Playlist.json`, converted from v1 and verified lossless. The v1 file moved to `Docs/reference/levels-v1.json`.
- `Docs/reference/level-v2.schema.json` and `playlist-v1.schema.json`, with tests that keep them in step with the reader and writer.
- GDD §14.1 and the decisions log updated in `Docs/reference/Cat-Express-GDD.md` (L12).
- EditMode tests for every rule, the format, the migration, the committed files and the schemas, all passing (68 on 2026-11-20; run them with the MCP `run_tests` tool).

**Differences from the design above**
1. Compact JSON uses `", "` separators (the early §4.1 sketch had none). The layout rule is: a value goes on one line if it fits in 100 columns; an array of objects always has one element per line.
2. **V11 ignores line-ending style.** Git can check files out with CRLF; the formatter always writes LF. Everything else is compared byte for byte.
3. Reader limits until the elements exist (plan M6): a non-empty `blockers`, `tutorial`, and `trains[].cats`, `.lock`, `.kind` are rejected as unknown (V12). `timetable[].count` and `rules.stations` are supported. Rules V5 and V7 are reserved for `cats` and `lock`.
4. V9 is the **sanity part only** (every train id tapped once, ids exist). The replay waits for the simulation (M1).
5. `x-` tool-note fields are allowed at the root only.
6. `metrics.escapeRounds` is stored as a cache and is not recomputed yet (needs the core, M1).
7. Not built: spec files (`Tools/LevelSpecs/`), the `LevelDatabase` asset (with loading, M3), the import-time check, the ASCII preview, the Level Lab window.
8. The one-time conversion ran inside the Editor through `LevelMigrations`. One test confirms that expanding v2 back to v1 gives the original. Another **pins every level whose `origin` is `"prototype"`** to the prototype's playable data and solution, because the golden replays of M1 are measured against them; names, notes, tags and metrics may still change. A deliberate change to the playable data sets the origin to `"tweaked"`, which leaves that set. This gives `origin` a meaning beyond provenance.
9. A JSON file in the level folder that is not `lvl-NNNN.json` or `Playlist.json` is reported (V13), because it would otherwise be silently ignored.

**Checked:** the hash of level 3 equals a Python computation (the vector is in `LevelFormatTests`). **Not checked:** an IL2CPP build on a device. The reader uses `JToken` only, so stripping should not matter, but that is unverified until the first mobile build.

### Level Lab v0 helpers (M4.2, step 1)

`LabLevel` edits a draft and uses the existing file checks to infer its stage. It verifies recorded taps with the settled replay and builds seeded real-time metrics with `SoftLockProbe`. Playable edits retain existing solution and metrics hashes so stale data can be reported. `LabLevelIds` allocates above the highest known file number and accepts retired file names from the caller.

Call `RefreshStage` before preparing a changed draft for save. `GetSaveText` uses `LevelWriter` and reports whether it differs from the opened text after line-ending normalization. Skip writing an unchanged file to preserve its bytes.

Open **CatExpress > Levels > Level Lab** to create, open, paint, validate, save or measure a draft. The window reserves IDs from the file listing and playlist. It asks before overwriting an opened or previously saved level and refuses to replace a file that changed on disk.

**Play** starts the draft in `Game.unity` through an Editor-only override. After a win, click **Record** or exit Play mode to verify the accepted yard taps with the settled replay. Booster-assisted attempts and attempts that fail to win cannot supply a recording. The window uses the level JSON files directly and does not update the playlist or level database.
