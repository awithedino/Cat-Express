---
paths:
  - "**/Editor/**"
---
# Editor scripts and tooling

Source: `Docs/conventions/CONFIG-AND-TUNING.md` (CF-14); `AGENTS.md` §1.

- Editor code lives in `CatExpress.Editor` (Editor-only asmdef) or behind `#if UNITY_EDITOR`. Never reference `UnityEditor` from runtime code.
- Tools are **idempotent** and **undoable** (`Undo.RecordObject`), never run on domain reload, and never change Project Settings, packages or scripting defines silently.
- Menu items use the `CatExpress/...` prefix. Level tools: after editing or generating a level file, run **CatExpress > Levels > Format all level files**, then the tests.
- Editor-only level hot-reload and the dev panel are approved in principle (decision 11); ask Ari for the go before building either. The dev panel is compiled out of release builds (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`), routes every cheat through public APIs, and has no simulation time-scale cheat.
