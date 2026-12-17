# AGENTS.md: Editor

Assembly `CareerXP.Editor` (Editor platform only).

| Folder | Holds |
|--------|-------|
| `Content` | Import and validation command (`Career XP/Content/Import and Validate`, also run before every build) |
| `Build` | Build scripts for Android, Web and Windows |
| `Localization` | Localization table sync and missing-key checks |

- Editor code never ships in a player build and is never referenced from runtime assemblies.
- The validator fails on duplicate ids, broken references, out-of-range values and unreachable progression.
- Build tools must be repeatable from the command line.
