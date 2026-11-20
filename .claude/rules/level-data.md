---
paths:
  - "Assets/CatExpress/Data/Levels/**"
  - "Docs/reference/level*"
  - "Docs/reference/playlist*"
---
# Level data

Source: `Docs/LEVEL_DATA_DESIGN.md` (format and rules), `AGENTS.md` project facts.

- One JSON file per level plus `Playlist.json` in `Assets/CatExpress/Data/Levels/`, in the canonical layout the formatter writes. **Never hand-format.** After editing or generating, run **CatExpress > Levels > Format all level files**, then the tests.
- File name and the internal level id must agree. `Playlist.json` must exactly match the files on disk. Every playable level stores a winning solution that is replayed.
- Derived or generated levels go to a **new folder**, never into the canonical one. Errors name the file and the field. Unknown fields are errors and a format `version` is checked.
- Per-level tuning values belong in the level file (and its hash), not in a config override.
- Tests run on every level set and are never disabled for a demo mode.
