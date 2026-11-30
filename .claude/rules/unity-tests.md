---
paths:
  - "**/Tests/**"
---
# Tests

Source: `Docs/conventions/CONFIG-AND-TUNING.md` (CF-15); `AGENTS.md` §6 and §7.

- Game rules are plain C# so they are testable in EditMode. Name tests with the GDD section they cover. Determinism is a tested property: the same level, seed and inputs give the same result.
- Add a replay test with every rule change. Every shipped level's stored solution replays to a win through the real simulation.
- **Never disable, skip or weaken a test, validator or `OnValidate` check to make something pass.**
- Run tests through the Unity MCP `run_tests` tool while the Editor has the project open (`unity test` refuses). Run PlayMode tests only after a big change that might conflict with the current structure of the game (skip for small/local tweaks and note it in the report). When running PlayMode checks of a feature, include a scene reload and re-entering Play mode. PlayMode tests only where frames, physics or scenes matter.
- A save round-trip test and a save migration test are required once the save exists (`ISaveService`).
- Keep test counts out of docs; they go stale. `PROJECT.md` §7 holds the Console baseline.
