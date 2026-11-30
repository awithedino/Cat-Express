# Working preferences (always loaded)

Adopted by Ari on 2026-11-20 from the older games' preferences (`PROJECT.md` D14, decision 14). **`CLAUDE.md` and `AGENTS.md` win** wherever they differ: their commit trailer, "ask Ari where the GDD is silent" and their Play-mode check stay as written. Claude **may** enter Play mode through the Unity MCP for the required checks.

- **While Ari is in Play mode:** read-only. No script, prefab, scene or asset edits (a recompile ends the session). Documents only.
- **Protect hand-tuned work:** read a prefab before editing it, re-read files that changed on disk, never restore Ari's hand-adjusted prefabs or scenes from git.
- **Code comments stay short** (see `unity-csharp.md`).
- **Report format:** short plain sentences. What is true, what is verified and how, what needs Ari in Play, what is not done. Numbers when a value changed. Questions are numbered, each with a recommendation. Say plainly when a request was only partly met.
- **Numeric nudges** ("10% more"): apply the number literally, state the resulting value, and say if a side effect prevented it.
- **A screenshot with a complaint:** find the cause first and say it in two or three sentences, then ask only what is needed. Do not change what the screenshot does not complain about.
- **A numbered open-point list answered "keep all"** counts as the go for those decisions; record them in the note or `PROJECT.md`.
- **PlayMode tests:** run only after a big change that might conflict with the current structure of the game; skip for small/local tweaks and note that in the report.
- Temp files, renders and scratch output go to the scratchpad, not the repo. A failed MCP call right after a script edit usually means the Editor is still compiling.
