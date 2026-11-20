<!-- Filled in for Cat Express on 2026-11-20. Keep project-specific facts in PROJECT.md; this file is about HOW to work, PROJECT.md is WHAT the project is. -->

# AGENTS.md: Instructions for AI Agents

This file is the operating manual for AI coding agents (Claude Code, Codex, Cursor, Copilot, etc.) working in this Unity repository. Humans should start with README.md (not created yet; `PROJECT.md` D7). The project reference (what the game is, how it is built, current values, known issues, roadmap) lives in **[`PROJECT.md`](PROJECT.md)**. This file assumes you will read the parts of it you need.

Claude Code also loads the rule files in `.claude/rules/` (nine files created 2026-11-20 from `Docs/conventions/`; `PROJECT.md` D7, D14). Other agents should read them before writing C# or touching Unity assets. Where they differ from this file, **this file describes the team standard**.

## Project facts

Checked on 2026-11-20. Details, versions and open decisions: `PROJECT.md`.

| Fact | Value |
|---|---|
| Unity version | `2022.3.62f3` (matches `ProjectSettings/ProjectVersion.txt`). A Unity 6 Editor (`6000.3.14f1`) is also installed on the dev machine: **never open this project with it**, it would upgrade the project. |
| Render pipeline | **URP 14.0.12, 3D (Forward) renderer** since M2 (2026-11-20); assets in `Assets/CatExpress/Settings/`. The world is 2.5D/3D (tilted orthographic camera); see `.claude/rules/unity-scenes-prefabs.md`. |
| Input | Legacy Input Manager. The Input System package is not installed. Tap is the only gameplay input. |
| Target platforms | iOS and Android phones, portrait only (Player orientation locked in M2). Active build target: **Android**; the iOS module is not installed. Temporary company "TempStudio" and bundle id `com.tempstudio.catexpress` until the name is final. |
| Scenes | `Assets/Scenes/SampleScene.unity` only (default template scene, not in Build Settings). No boot scene yet. |
| Content loading | `Resources/` only (`DOTweenSettings.asset`). No Addressables. |
| Key packages | TextMeshPro 3.0.7, uGUI 1.0.0, Timeline, Visual Scripting, Test Framework 1.1.33, Newtonsoft.Json 3.2.1 (a direct dependency since M0.1), Unity MCP. Add-ons: Feel v3.12 (with Nice Vibrations), DOTween, Toony Colors Pro 2. Full list with versions: `PROJECT.md` §4. |
| Assemblies | `CatExpress.Core` and `CatExpress.Levels` (pure C#, `noEngineReferences`; Levels reads JSON through Newtonsoft), `CatExpress.Game`, `CatExpress.Editor` (Editor-only), `CatExpress.Tests.EditMode`. A PlayMode assembly comes with its first test (`PROJECT.md` §3, §6). Third-party asmdefs come with Feel, DOTween and TCP2. |
| Tests | Test Framework 1.1.33. `CatExpress.Tests.EditMode` covers every level rule and the committed level files (all pass). Run them with the MCP `run_tests` tool; `unity test` refuses while the Editor has the project open. |
| Level data | One JSON file per level plus `Playlist.json` in `Assets/CatExpress/Data/Levels/`, canonical layout written by the formatter. After editing or generating a level file, run **CatExpress > Levels > Format all level files**, then the tests. Never hand-format. Format and rules: `Docs/LEVEL_DATA_DESIGN.md`. |
| Editor automation | Unity MCP (CoplayDev, HTTP) connected. Unity CLI `1.0.0-beta.13` on the PATH, without the Pipeline package. Details in `CLAUDE.md`. |
| Version control | Git + LFS (images, audio and models go to LFS via `.gitattributes`) · main branch `master` (Ari committed the base there on 2026-11-20; `PROJECT.md` KI-4) |
| People and ownership | Ari, solo developer. Owns code, art, content and design. |
| Project reference doc | `PROJECT.md` |
| Design document | Cat Express GDD v1.0, in `Docs/reference/Cat-Express-GDD.md` (`PROJECT.md` §1.1). |

---

## 1. Ground rules

These rules are not optional. Unity projects break quietly: a lost GUID, a stray scene save, or a serialized value that silently reverts doesn't fail to compile. It ships a broken game, and it is often noticed days later by someone else.

**You MUST:**

- **Keep `PROJECT.md` true.** If your change makes a statement in it false (a value, a class, a rule, a known issue, a decision, the roadmap), update it **in the same commit**. Say in your final report which sections you changed, or why none needed it.
- Read the relevant parts of `PROJECT.md` and the code before writing. Match existing patterns.
- **Prefer the live Editor over raw files.** When an Editor is connected (Unity MCP, or the Unity CLI with the Pipeline package), inspect and change scenes, prefabs and assets through it. Hand-edit `.unity` / `.prefab` / `.asset` / `.meta` YAML only when no Editor is reachable, and say so ("no live Editor, editing the file directly").
- Keep every asset's **`.meta` file with it**. Move and rename assets in the Unity Project window, or move the `.meta` alongside, so the GUID survives.
- Work on a branch from an up-to-date main branch (§8). Never commit to the main branch.
- Before every commit: the project compiles, the Console shows **no new errors or warnings**, relevant tests pass, and `git status` shows only the files you meant to change (§7).
- Build new things as **prefabs**. Keep scene edits minimal, and list every scene change in your report.
- State assumptions and uncertainties. Ask before acting when the request is ambiguous. Label claims as verified in code, verified in the Editor/Play mode, or unverified.
- **Delegate within limits.** An agent may hand work to sub-agents or sub-models at or below its own capability tier without asking. It needs the user's (or the reviewing advisor's) OK, with a reason, before using a stronger one. Sub-agents follow this file. Two agents never write the same files, and only one agent at a time changes the live Editor, a scene or a prefab. A sub-agent's report is input, not proof: verify it before relying on it. (Claude-specific details: `CLAUDE.md`.)

**You MUST NOT, unless the user explicitly asks for that specific action in this conversation:**

- Push, open PRs, merge into the main branch, delete branches, rebase shared branches or force-push.
- Change the Unity version (`ProjectSettings/ProjectVersion.txt`), or add, remove or upgrade packages (`Packages/manifest.json`, `Packages/packages-lock.json`, embedded packages).
- Change Project Settings: Player, Quality, Graphics, Input, Tags & Layers, Physics/Physics 2D, Time, **Script Execution Order**, Editor (serialization mode, Enter Play Mode Options), build profiles, scripting defines.
- Hand-edit `guid` or `fileID` values, delete or regenerate `.meta` files, or delete assets/scripts that something may reference (missing references don't fail the build).
- Rename or reorder serialized enum members, rename serialized fields without `[FormerlySerializedAs]`, or rename assets whose names are used as keys (saves, `Resources.Load` paths, Addressables addresses).
- Change values in shared configuration assets (balance/tuning ScriptableObjects, settings assets) that have an owner. Propose the diff instead.
- Save a scene with incidental changes (moved objects, toggled actives, open UI, Play-mode leftovers).
- Disable, skip or weaken a test, validator or `OnValidate` check to make something pass.
- Touch `.gitattributes`, `.gitignore`, LFS tracking, or run `git lfs migrate`.
- Commit `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build*/`, `*.csproj`, `*.sln` or other generated files.
- Make release builds, sign builds, upload builds, or touch keystores, provisioning profiles, signing keys or service credentials.

Read-only actions are always fine: `git status/diff/log/show`, reading files, Editor inspection through MCP (hierarchy, components, Console), `unity --version`, `unity editors`, `unity projects info`.

**These rules cover every route to the same change.** The Unity MCP and the Unity CLI can do things this list forbids (for example `manage_packages`, `manage_build`, `manage_editor` with `add_tag`/`add_layer`/`deploy_package`, `execute_menu_item` on a settings menu, `execute_code` that edits settings or deletes assets). Using a tool instead of the file or the menu does not change whether you need the user's explicit OK.

## 2. Machine setup (do this first)

1. **Install the exact Unity version** in `ProjectSettings/ProjectVersion.txt`, with the modules for the target platforms. Unity Hub, or the Unity CLI:
   ```bash
   unity projects info . --format json                 # read "editorVersion"
   unity editors --installed --format json             # is it installed?
   unity install <version> --module <webgl|android|ios|…> --yes --accept-eula
   ```
   Opening a project with a different version upgrades it. Don't do that unasked.
2. **Git LFS** (if `.gitattributes` uses `filter=lfs`):
   ```bash
   git lfs install
   git lfs pull
   ```
3. **UnityYAMLMerge driver.** If `.gitattributes` routes scenes/prefabs/assets to `merge=unityyamlmerge`, each clone needs the driver configured, or git silently falls back to a text merge that can corrupt scenes. Use your Editor's path:
   ```bash
   # Windows: C:/Program Files/Unity/Hub/Editor/<version>/Editor/Data/Tools/UnityYAMLMerge.exe
   # macOS:   /Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/Tools/UnityYAMLMerge
   # Linux:   ~/Unity/Hub/Editor/<version>/Editor/Data/Tools/UnityYAMLMerge
   git config merge.unityyamlmerge.name "Unity SmartMerge"
   git config merge.unityyamlmerge.driver "\"<path-to-UnityYAMLMerge>\" merge -p %O %B %A %A"
   git config merge.unityyamlmerge.recursive binary
   git config --get merge.unityyamlmerge.driver        # verify
   ```
   **State in this repo (2026-11-20):** the driver is **not configured**. The tool exists at `C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data/Tools/UnityYAMLMerge.exe`. Configuring it is a `git config` change: ask Ari first (`PROJECT.md` D2).
4. **Check the Editor settings** (read-only; report if wrong, don't change): Edit > Project Settings > Editor > Version Control **Visible Meta Files**, Asset Serialization **Force Text**.
5. **Editor automation** (optional but strongly preferred): a Unity MCP package for live inspection/editing, and/or the Unity CLI (`unity status`, `unity command`, which need the `com.unity.pipeline` package to drive a running Editor). Installing either is a package change: ask first.
6. Open the project once and wait for the import to finish before running anything. The first import can take a long time; don't interrupt it.

## 3. The Editor connection

You usually **cannot open or click the Unity Editor yourself**. When a tool says no Editor is connected:

1. Check: does the MCP respond, or does `unity status` show a ready Editor?
2. If not, ask the user to open the project in the right Unity version and connect the bridge.
3. Wait for them to confirm, then retry.

Don't fall back to YAML edits for scene/prefab work just because the Editor is closed: ask first. An unfocused Editor may throttle or pause; for Play-mode checks ask the user to keep it focused, or enable *Run In Background* for the session.

## 4. How Unity projects work (read before writing code)

Most Unity bugs agents introduce come from the items below. They are true in every project.

| Topic | What to know | What to do |
|---|---|---|
| **GUIDs and `.meta`** | Every asset is referenced by the GUID in its `.meta`, not by path | Move/rename in the Editor; never edit or regenerate `.meta` |
| **Serialized data wins** | A field's C# initialiser is only the default for *new* instances. Values saved in scenes, prefabs and assets override it | To change a live value, change the asset/prefab/scene, not the C# default |
| **Field renames** | Renaming a serialized field drops its saved value everywhere | `[FormerlySerializedAs("oldName")]` |
| **Enums** | Serialized as integers (and sometimes saved by name) | Append only; never reorder, rename or delete members |
| **Lifecycle order** | `Awake` → `OnEnable` → `Start`. All `Awake`s run before any `Start` in a load, but order *between* scripts is not guaranteed | Set up yourself in `Awake`; read other objects in `Start` |
| **Inactive objects** | A GameObject saved inactive (or under an inactive parent) doesn't run `Awake`/`OnEnable` until activated | Don't assume a disabled panel's singleton exists; queue state it applies on wake |
| **Fake null** | A destroyed `UnityEngine.Object` compares `== null` but is not a C# null | Use `!= null`, never `?.` / `??` on Unity objects |
| **Statics and domain reload** | Statics survive scene loads, and survive Play-mode restarts if *Enter Play Mode Options* skip domain reload | Reset mutable statics in a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` hook and on `sceneLoaded` if they are per-run |
| **ScriptableObjects in Play mode** | Changes to an SO asset during Play mode **persist** in the Editor (they are assets), unlike scene objects | Never mutate shared SO assets at runtime; copy runtime state into plain objects |
| **Play-mode edits** | Changes to scene objects in Play mode are lost on exit | Make edits outside Play mode |
| **Prefabs and overrides** | Scene instances store only overrides; nested and variant prefabs inherit | Change the prefab asset, not a pile of scene overrides |
| **Main thread** | Most Unity APIs only work on the main thread | No Unity calls from `Task.Run`/threads; marshal back |
| **Async lifetimes** | `async` methods and coroutines can outlive the object or Play mode | Use `destroyCancellationToken` or stop coroutines in `OnDisable`; no `async void` except event handlers. (`Awaitable` needs Unity 2023.1+: not available in 2022.3.) |
| **Time** | `Time.timeScale = 0` stops `deltaTime`, `FixedUpdate` and scaled coroutines, not input or UI | Choose scaled vs unscaled time on purpose |
| **Assemblies** | `Editor/` folders and Editor-only asmdefs don't ship; `UnityEditor` APIs in runtime code break builds | Wrap Editor-only code in `#if UNITY_EDITOR` or put it in an Editor assembly |
| **Resources / Addressables** | `Resources` folders ship everything inside them; Addressables keys are strings | Don't dump large assets into `Resources`; treat keys and paths as API |
| **Physics** | Physics runs in `FixedUpdate`; moving Rigidbodies via `transform` fights the solver | Use the Rigidbody API in `FixedUpdate` |
| **Language level** | Unity 2022.3 compiles C# 9. The MCP `execute_code` tool can compile newer syntax, which then fails in project scripts | No C# 10+ features (file-scoped namespaces, global usings, record structs, and so on) in project scripts |

Project-specific architecture (services, scenes, data flow, tuning assets): `PROJECT.md`.

## 5. Repository map

What exists on 2026-11-20 is marked **exists**. The `CatExpress/` tree is partly created (M0); its name still depends on the final game name (`PROJECT.md` D10, §6). Git cannot track empty folders, so a folder appears with its first file.

```
Assets/
  Scenes/SampleScene.unity       exists: default template scene (no boot scene yet)
  Resources/                     exists: DOTweenSettings.asset only
  Feel/                          exists, third-party: Feel v3.12 + Nice Vibrations (don't edit)
  Plugins/Demigiant/             exists, third-party: DOTween (don't edit)
  JMO Assets/Toony Colors Pro/   exists, third-party: TCP2 shaders (don't edit)
  CatExpress/                    exists (M0)
    Scripts/Core/                exists: pure C# rules and solver (asmdef, no engine references); LevelData/ = level model + validator
    Scripts/Levels/              exists: level JSON reader, formatter, hash, checks, migration (asmdef, no engine references)
    Scripts/Game/                exists: MonoBehaviours and views (asmdef)
    Scripts/Editor/              exists: level menu commands (Editor-only); the Level Lab window comes in M6
    Tests/EditMode/              exists: level, format and schema tests (rule tests from M1). Tests/PlayMode/ is PLANNED
    Data/Levels/                 exists: lvl-0001.json to lvl-0008.json and Playlist.json (canonical format; use the formatter)
    Prefabs/ Scenes/ Art/ Audio/ PLANNED: prefabs (build new things here), scenes, art and audio (LFS)
Packages/manifest.json           packages (don't change unasked)
ProjectSettings/                 settings (don't change unasked)
PROJECT.md AGENTS.md CLAUDE.md   exist: reference, this manual, Claude entry point
.claude/rules/                   exists: 9 rule files (PROJECT.md D7, D14)
README.md                        not created (PROJECT.md D7)
Docs/                            exists: IMPLEMENTATION_PLAN.md (approved v0.3), LEVEL_DATA_DESIGN.md, conventions/ (UI, scene and config conventions, answered by Ari 2026-11-20 except decision 1; `PROJECT.md` D14; mirrored in `.claude/rules/`), and reference/ (GDD, prototype source, prototype-oracle.js, levels-v1.json, JSON schemas)
```

## 6. Recipes

### Change gameplay code

```bash
git switch master && git pull                 # no remote yet: skip the pull (PROJECT.md KI-4)
git switch -c <type>/<short-description>      # e.g. feat/dash-ability
# edit Assets/.../*.cs
```

Let the Editor recompile, read the Console, run the tests (§6 "Run tests") and a Play-mode check (§7). Commit with the `PROJECT.md` update. Push/PR only when the user asks.

### Add or change a tunable value

1. Find where tuning lives in this project (`PROJECT.md`). Put the value there (a config ScriptableObject, a serialized field on a prefab), not as a literal in logic.
2. New field: `[SerializeField]` with a `[Tooltip]` (and `[Range]`/`[Min]` where useful); default = the intended value. Existing assets need to be re-saved in the Editor to serialize it.
3. Changing a live value in an owned asset: propose `field · old → new · why` and let the owner apply or approve it.

### Add a component (MonoBehaviour)

- One class per file, **file name = class name**, in the right assembly/folder.
- `[SerializeField] private` fields, cached component references (`GetComponent` in `Awake`, not every frame), `[RequireComponent]` for hard dependencies, `[DisallowMultipleComponent]` where two would break it.
- Subscribe in `OnEnable`, unsubscribe in `OnDisable`. Stop coroutines/tweens you own in `OnDisable`.
- Add it to a **prefab**, not straight into a scene.

### Add a ScriptableObject type

`[CreateAssetMenu(menuName = "CatExpress/<Category>/<Name>")]` (the `CatExpress` prefix may change with the final game name, `PROJECT.md` D10), data only (no runtime mutation of the asset), validate inputs in `OnValidate` without side effects. Create instances in the Editor (or via MCP), never by writing YAML.

### Create or change a prefab

Edit the prefab asset (Prefab Mode). Prefer prefab variants over copies. Check the diff of every prefab that nests it. Don't leave unintended overrides on scene instances (Overrides dropdown → Revert).

### Edit a scene safely

1. Tell the owners if the scene is shared.
2. Exit Play mode, close transient UI, reset anything you moved while inspecting.
3. Make the change through the Editor or MCP. Prefer adding a prefab instance over loose objects.
4. Before saving, check `git diff --stat` touches only that scene (and intended prefabs).
5. List the scene changes in your report (object path, component, field, old → new).

### Rename or move a script or asset

In the Unity Project window (keeps GUIDs). For a script, keep file name = class name. For serialized fields, `[FormerlySerializedAs]`. Search for string references: `Resources.Load` paths, Addressables keys, `nameof`, animation event names, UnityEvent method names in scenes/prefabs (these break silently).

### Add a package or an assembly definition (only when asked)

Packages: through Package Manager or the user's chosen tool; commit `manifest.json` **and** `packages-lock.json`. asmdefs: map dependencies first (a new asmdef can't see `Assembly-CSharp`), set platform includes for Editor assemblies, check nothing in runtime code references `UnityEditor`.

### Run tests

- Unity Test Framework (`com.unity.test-framework`): EditMode tests for pure logic, PlayMode tests for behaviour that needs frames, physics or scenes.
  ```bash
  unity test . --mode EditMode --output ./test-results.xml --timeout 600   # Unity CLI (exit 6 = failures)
  # or batch mode (no -quit with -runTests):
  "<Unity>" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults ./test-results.xml -logFile -
  ```
  Batch mode can't run while the same project is open in an Editor. With an Editor open, run tests through the Test Runner window or MCP.
- Put game rules in plain C# classes (no `MonoBehaviour`) so they are testable in EditMode.
- Project-specific test entry points: none yet (`PROJECT.md`). With the Editor open, the MCP `run_tests` tool runs EditMode and PlayMode tests.
- GDD §19.5 requires that every shipped level's stored solution replays to a win through the real simulation. Treat that replay test as mandatory once levels exist.

### Make a build (only when asked)

Through the Editor's Build Settings (Build Profiles is a Unity 6 feature, not in 2022.3), or a build script the project already has (none yet). The MCP `manage_build` tool is the same route and follows the same rule:
```bash
unity build . --target <WebGL|StandaloneWindows64|Android|…> --execute-method <Builder.PerformBuild>
```
Never upload, sign or publish a build.

### Investigate performance

Profile before changing anything (Profiler, Frame Debugger, Memory Profiler; on device for mobile). Common wins: no allocations in `Update` (LINQ, string concat, boxing, `new` lists), cache components, pool frequently spawned objects, avoid `Find*`/`GetComponent` in hot paths, batch UI canvas rebuilds. Report numbers before and after.

## 7. Verifying your work

Your change is not done until all of these hold:

1. The project compiles; the Console shows **no new errors or warnings** after a recompile and after a Play-mode run. "New" means beyond the baseline in `PROJECT.md` §7. Play mode works as of 2026-11-20 (KI-1 fixed); if it is blocked again by compiler errors, say that Play-mode checks could not run.
2. Tests pass (existing + new ones for new logic). Validators/self-checks the project has still pass.
3. **Play-mode check** of the feature, including the path back through a restart/reload of the scene (state must not leak between runs) and a quit/re-enter of Play mode.
4. `git status` / `git diff --stat` show only intended files: no stray scene/prefab churn, no `Library/`, every new asset has its `.meta`, no `.meta` without its asset.
5. No new `?.` on Unity objects, unreset mutable statics, Unity API calls off the main thread, `UnityEditor` references in runtime code, or tuning literals in logic.
6. `PROJECT.md` updated.

If you couldn't run a check (no Editor connected, no device), say which ones and why. A static read is not "tested".

## 8. Workflow

- **Branches:** one per feature from an up-to-date main branch; never reuse a merged branch; don't stack feature branches. Naming: `<type>/<short-description>`, with type one of `feat`, `fix`, `chore`, `docs`. Ari (solo) merges. The merge method is not decided (`PROJECT.md` D2).
- **Commits:** small and focused; the message says what and why. Scene/prefab changes are described in words in the message or PR (YAML diffs are hard to review).
- **Shared binary/scene files:** if the team uses LFS file locking (`git lfs lock`) or Unity Version Control locks, lock before editing a shared scene/prefab and unlock after. Never break someone else's lock.
- **Reports** at the end of a task or a plan checkpoint: done · files changed (mark scene vs prefab vs code vs asset) · tests and results · deviations and why · problems found but not fixed · assumptions · evidence (Console, screenshots, test output) · questions · `PROJECT.md` sections updated.
- Don't fix unrelated bugs inside a feature change; note them in `PROJECT.md`.

## 9. Troubleshooting

| Symptom | Cause / fix |
|---|---|
| `NullReferenceException` at startup on another object's reference | Read in `Awake`/`OnEnable` before the other object initialised, or the other object is inactive. Read in `Start`, or queue the work |
| `MissingReferenceException` | A destroyed object is still referenced (static, event, `?.` hid fake null). Unsubscribe in `OnDisable`/`OnDestroy`, use `!= null` |
| "The referenced script (Unknown) on this Behaviour is missing" | Script renamed/moved without its `.meta`, class ≠ file name, or a compile error. Fix compile errors first; restore the `.meta` from git |
| Value "won't change" in play | You edited the C# default; the serialized value in the scene/prefab/asset wins |
| Value reset to default after a rename | Missing `[FormerlySerializedAs]` |
| State from the last run leaks into the next | Mutable static not reset (domain reload disabled, or per-run state across scene loads) |
| ScriptableObject values changed after playing | Runtime code mutated the asset. Copy to runtime state instead |
| Scene/prefab merge conflict full of `fileID` noise | UnityYAMLMerge not configured (§2.3). Don't hand-merge; stop and ask (usually: take one side, redo the other change in the Editor) |
| Textures/audio are tiny text files | LFS not pulled: `git lfs install && git lfs pull` |
| Works in Editor, fails in build | `UnityEditor` API or `#if UNITY_EDITOR` path, stripping (`link.xml`), missing scene in build list, `Resources`/Addressables not built, platform-specific code |
| Coroutine/async keeps running after the object is gone or Play mode exits | Stop it in `OnDisable`; use `destroyCancellationToken` |
| Physics jittery or objects tunnel | Moving Rigidbodies via `transform`, physics in `Update`, or fast objects with discrete collision |
| UI clicks ignored | No `EventSystem`, a raycast-target image on top, wrong Input Module for the input system, `CanvasGroup.blocksRaycasts` |
| Batch mode / `unity test` fails immediately | The project is open in another Editor, wrong Unity version, or license not active (`unity license status`) |
| Agent tools say no Editor connected | Ask the user to open the project and connect the bridge (§3) |
| Play mode blocked by compiler errors, or `CS0246 EPOOutline` in `DOTweenModuleEPOOutline.cs` | Was known issue KI-1 (fixed 2026-11-20 by removing the `DOTWEEN_EPO` define; `PROJECT.md`). If it returns, a define was re-added: check scripting defines against `PROJECT.md` KI-1. Don't change scripting defines without Ari's approval. |
