# AGENTS.md: Assets/_Project

All project-owned assets live here. Reusable code comes from `Assets/UnityTemplates` (linked, not edited here).

| Folder | Holds |
|--------|-------|
| `Runtime/Gameplay` | Pure C# rules and state |
| `Runtime/Application` | Pure C# use cases and ports |
| `Runtime/Infrastructure` | Persistence, content loading, platform, ads, purchases, analytics |
| `Runtime/Presentation` | UI Toolkit screens, view models, navigation |
| `Runtime/Bootstrap` | RD.DependencyInjection composition root |
| `Content` | Data tables and balance (CSV, JSON, ScriptableObject) |
| `Localization` | Unity Localization locales and tables, `UIStrings.csv` |
| `UI` | UXML, USS and PanelSettings assets |
| `Art`, `Audio`, `Prefabs`, `Scenes` | Visuals, sound, prefabs and scenes |
| `Settings` | Catalogs, scene flow and rendering assets |
| `Editor` | Editor-only importers, validators and build tools |
| `Tests` | EditMode and PlayMode tests |

- Code layers follow [Docs/ARCHITECTURE.md](../../Docs/ARCHITECTURE.md). A folder under `Runtime` equals one assembly.
- Keep `.meta` files with their assets. Move assets inside the Unity Editor, or move the `.meta` with the file.
- Reach role-based assets (scenes, prefabs, sprites, audio cues) through ScriptableObject catalogs in `Settings`, not
  through `Resources` or path strings.
