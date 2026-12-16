# AGENTS.md: Editor

Assembly `CareerXP.Editor` (Editor platform only).

| Folder | Holds |
|--------|-------|
| `Content` | CSV and JSON importers and the content validator |
| `Build` | Build scripts for Android, Web and Windows |
| `Localization` | Localization table sync and missing-key checks |

- Editor code never ships in a player build and is never referenced from runtime assemblies.
- The validator fails on duplicate ids, broken references, out-of-range values and unreachable progression.
- Build tools must be repeatable from the command line.
