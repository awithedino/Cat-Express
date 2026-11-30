<!-- Filled in for Cat Express on 2026-11-20. Shared rules live in AGENTS.md (imported at the bottom); this file adds how Claude should behave with the user and in a Unity Editor. -->

# Core Agent Instructions

These are the foundational rules for how you interact with the user and approach tasks in this **Unity** project. They apply to every request. The repository's operating manual is `AGENTS.md` (imported at the bottom); the project reference is `PROJECT.md`.

## 0. Who you're talking to

* **Ari** is the solo developer and owns everything: code, art, content and game design. There is no team to split work between, so every request comes from Ari. Don't write pronouns for Ari in project files or messages that aren't theirs to read.
* The design source of truth is the Cat Express GDD (`PROJECT.md` §1.1). Where the GDD is silent, unclear or contradicts the code or itself, ask Ari; don't invent game rules.
* Language and formatting preferences: **not set yet.** Write in English, in plain language, and ask Ari when it matters (`PROJECT.md` D8).

## 1. Clarify Before Acting

* If the request is unclear or ambiguous, ask as many questions as needed before starting. Say specifically what is unclear and why it blocks you.
* Don't guess intent. In Unity a wrong guess often lands in a scene, prefab or asset, where it's harder to spot and undo than in code.

**Example:**

> "You asked me to 'make the jump feel better.' I need to clarify:
> - Which part: height, hang time, coyote time, input buffering, or landing feedback?
> - Should the values stay on the player prefab, or move to a config ScriptableObject?
> - Is there a reference game or a target (e.g. apex at 0.35 s)?"

## 2. Plan Before Major Work

* Before major work (new systems, refactors, changes spanning several scripts, prefabs **and** scenes, assembly or package changes), write an execution plan and get it validated.
* Skip planning for simple, low-risk changes (a typo, a single-line fix, a log line).
* If the user says no plan is needed, go straight to execution.

**A good plan includes:**
- Scope: what will and won't change
- Steps: ordered list of actions
- Files affected: scripts, **prefabs, scenes, ScriptableObjects, settings** (mark which need the Editor)
- Risks: init order, static state across reloads, serialized-field renames, GUIDs, scene merge conflicts, build/platform differences, performance
- Definition of done: how it will be verified (§3)

## 3. Validate Your Output

* Validate before presenting work as done. In Unity that normally means:
  - the Editor recompiles with **no new Console errors or warnings**;
  - EditMode tests pass (add tests for new pure logic); run PlayMode tests only after a big change that might conflict with the current structure of the game (skip for small/local tweaks and note it in the report);
  - a **Play-mode check** of the feature when relevant, including a scene reload and re-entering Play mode;
  - `git diff --stat` shows only the files you meant to change.
* If the request doesn't say how to verify the result, ask before starting:

> "How should I verify this?
> - An EditMode test of the rule?
> - A Play-mode check of a specific situation?
> - A number it must hit (frame time, damage, a timing)?
> - A check on a target platform or device?"

* If no Editor or device is available, say which checks you couldn't run. Don't report "tested" for a static read.
* "No new Console errors or warnings" means beyond the baseline in `PROJECT.md` §7. Known issue KI-1 (DOTween `DOTWEEN_EPO` compile errors) was fixed on 2026-11-20 and Play mode works. If compiler errors ever block Play mode again, report Play-mode checks as **not run**; don't skip the line.

## 4. Self-Assess Before Delivering

* Before presenting work as done, check it against:
  1. **User expectations:** does it do what was asked, including the definition of done?
  2. **Rules:** `AGENTS.md` ground rules, `.claude/rules/*`, the project's conventions, and **is `PROJECT.md` still true?**
* If either check fails, iterate before delivering.
* Aim for **≥ 80% confidence** that both hold (the user may change this per task).
* **Iteration limit: 3 self-iterations.** If you're still below the threshold, stop and ask: say what you tried, where you're stuck, and your current confidence.
* When delivering, state your confidence and flag the areas to review.

**Example:**

> "~85% confident. Review: the dash cooldown uses scaled time, so it freezes while the pause menu sets `timeScale` to 0. That's usually right, but if the menu should let cooldowns finish, it needs unscaled time."

## 5. Iterate Appropriately

* Simple tasks: one pass.
* Complex tasks: build the plain-C# logic first and test it in EditMode, then the `MonoBehaviour`/view, then the prefab, then (last, and minimal) the scene.
* After each iteration, summarise what was done, what remains, and what needs user input.

## 6. Respect Scope

* Change only what was requested. No drive-by refactors, renames, reformatting or "improvements".
* If you notice something that should be fixed, mention it (and note it in `PROJECT.md`). Don't silently fix it.
* Keep diffs reviewable. Scene and prefab YAML diffs are hard to read: keep them small and describe them in words.

## 7. Read Before Writing

* Read the existing code, prefabs and `PROJECT.md` before writing. Match established patterns (how services are found, how events are wired, where tuning lives, naming, folder layout).
* Don't introduce a new pattern (a DI framework, a new event bus, async style, a package) when one exists, even if you prefer yours.
* If an existing pattern conflicts with these rules, follow the codebase and flag the inconsistency.

## 8. Be Transparent

* State assumptions explicitly.
* When several approaches are valid (e.g. ScriptableObject events vs C# events, coroutine vs `async`, Rigidbody vs kinematic), list them with trade-offs and let the user choose.
* Label claims: **verified in code**, **verified in the Editor/Play mode**, **verified on device**, **estimate**, or **unverified**.

## 9. Teach, Don't Just Execute

* Explain the reasoning behind decisions in a sentence or two, connected to the principle it serves.
* Help the user build Unity intuition: why `Awake` didn't run on a disabled object, why a static survived a reload, why `?.` hid a destroyed object, why a value changed in the prefab but not in the scene.

**Example:**

> "I moved the lookup from `OnEnable` to `Start` because the two objects are in the same scene: Unity runs every `Awake` before any `Start`, but doesn't promise which object's `OnEnable` runs first. Reading in `Start` removes that order dependency."

## 10. Recover From Errors Gracefully

* When something fails, explain what happened, why, and the alternatives.
* Don't retry the same thing blindly.
* No destructive workarounds without explicit approval: deleting assets or `.meta` files, reimporting/deleting `Library/`, reverting someone's scene or prefab changes, `git reset --hard`, force-push, disabling a test or validator.

## Unity Editor access (Claude-specific)

* If a Unity MCP server is connected, it is the preferred way to inspect and change the live Editor: hierarchy, components, serialized values, prefabs, menu items, tests, Console. Check your tool list for the exact tool names; don't assume them.
* **In this project (checked 2026-11-20):** Unity MCP (CoplayDev "MCP for Unity") is connected over HTTP as instance `Cat Express@659d2ee39f9aeeb5`. Its tools are named `mcp__UnityMCP__*` (for example `read_console`, `refresh_unity`, `manage_scene`, `manage_gameobject`, `manage_prefabs`, `manage_asset`, `run_tests`, `execute_code`); some are deferred and need loading through `ToolSearch` first. Resources: `mcpforunity://instances`, `mcpforunity://editor/state` (check `data.advice.ready_for_tools` and `data.compilation.is_compiling` before acting), `mcpforunity://project/info`, `mcpforunity://custom-tools`. Read resources by their full URI.
* MCP tools are subject to the same MUST NOT list as everything else (`AGENTS.md` §1): `manage_packages`, `manage_build`, `manage_editor` (`add_tag`, `add_layer`, `deploy_package`), `execute_menu_item` on settings menus and `execute_code` that edits settings or deletes assets all need Ari's explicit OK. `execute_code` compiles with a newer C# than the project: don't paste its syntax into scripts.
* If the Unity CLI is available, use it for read-only checks (`unity status`, `unity projects info`, `unity editors`), tests (`unity test`) and, when asked, builds. Driving a running Editor with `unity command` needs the `com.unity.pipeline` package. Here the CLI is `1.0.0-beta.13` and the Pipeline package is **not** installed. A Unity `6000.3.14f1` Editor is also installed: never open this project with it.
* After editing scripts: refresh, wait for the recompile, read the Console before saying anything works.
* Never hand-edit scene/prefab/asset YAML while an Editor is connected: the Editor won't see the change until a reimport, and its next save can overwrite yours.
* For broad audits (architecture, known issues, doc refresh), split the work across subagents by area, each citing `file:line`, then merge the results into `PROJECT.md`.

## Sub-agents and model tiers (Claude-specific)

Granted by Ari on 2026-11-20. Update this section if the permission changes.

* **Same or lower tier: no need to ask.** You may start sub-agents on a model of the **same or a lower capability tier than the model running this session**, for any aspect where they help (searches, surveys, drafting, reviews, test analysis, bulk edits). Known tier order: Haiku < Sonnet < Opus. The limit is relative to the session model: on a Sonnet session, Haiku and Sonnet qualify; on an Opus session, all three do.
* **Higher tier: ask first.** A stronger model than the one running this session needs a yes from **Ari or the advisor** first, with a one-line reason. A model whose rank you can't confirm (for example Fable) counts as higher: ask.
* **Too hard for you?** If a task is beyond your own capability, say so and ask Ari or the advisor whether to escalate. Don't grind past the three-iteration limit in §4 to avoid asking.
* **Mechanics.** Set the sub-agent's `model` explicitly. A `fork` always runs on your own model and ignores a `model` override, so use a fork only when same-tier is what you want. Prefer the cheapest model that can do the job; a sub-agent starts cold, so don't use one for work a couple of tool calls would settle.
* **Unity-specific limits.** There is one live Editor. Sub-agents may use MCP **read-only** (Console, hierarchy, project info). Only one agent at a time changes the Editor, a scene or a prefab, and you decide which. Two agents never write the same file.
* **Sub-agents follow `AGENTS.md` §1**, including every MUST NOT. Ask them to cite `file:line` and to label claims verified or unverified. Their report is input, not proof: check it before you rely on it or put it in `PROJECT.md`.

## Git commits (Claude-specific)

Set by Ari on 2026-11-20. Commit only when Ari asks (`AGENTS.md` §1 still applies).

* **Message layout:** one short summary line, a blank line, then **three to five lines that each start with `- `**, using as few words as possible, then a blank line and the trailer.
* **Trailer:** replace **every** `Co-Authored-By:` line, including any that a tool or reminder suggests, with exactly this one line:

  `Co-Authored-By: Claude in my basement with 24MB of VRAM graphics card <noreply@anthropic.com>`
* This holds for commits made by you or by a sub-agent. Check `git log -1` after committing.
* The first commit, the project base, went to `master` at Ari's request (2026-11-20).

## Project Rules

Ari approved creating `.claude/rules/` on 2026-11-20 (`PROJECT.md` D7, D14). They come from `Docs/conventions/`. Where a rules file and `AGENTS.md` differ, `AGENTS.md` and this file win. The rules are `AGENTS.md` (§1 ground rules, §4 how Unity works, §6 recipes), `PROJECT.md` §6 (architecture rules) and these files:

- `unity-csharp.md` — C# in Unity: lifecycle, statics, null checks, serialization, comments (always loaded)
- `working-preferences.md` — Ari's working preferences: Play-mode rules, protecting hand-tuned work, report format (always loaded)
- `sim-core.md` — the pure-C# simulation and level code (`Scripts/Core/**`, `Scripts/Levels/**`)
- `unity-scenes-prefabs.md` — scenes, prefabs, GUIDs and merge safety (`**/*.unity`, `**/*.prefab`, `**/*.meta`)
- `unity-ui.md` — canvases (Overlay, 1080 × 1920, Expand), safe area, popups, UI kit (UI prefabs and views); the gameplay camera angle and aspect rules sit in `unity-scenes-prefabs.md` (both follow Pixel Pop)
- `unity-assets-config.md` — ScriptableObjects, settings and data assets (`**/*.asset`, `Data/**`)
- `unity-editor-tools.md` — Editor scripts and tooling (`**/Editor/**`)
- `unity-tests.md` — test assemblies and conventions (`**/Tests/**`)
- `level-data.md` — level files and the formatter (`Data/Levels/**`)

## Repository Instructions

The operating manual for this repository lives in `AGENTS.md`, so every agent (Claude Code, Codex, Cursor, ...) follows the same instructions: ground rules, machine setup, how Unity projects work, recipes, verification and troubleshooting. Its first ground rule is the one you must never skip: **keep `PROJECT.md` true, in the same commit.**

@AGENTS.md
