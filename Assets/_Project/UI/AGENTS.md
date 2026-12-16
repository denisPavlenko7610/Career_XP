# AGENTS.md: UI

UI Toolkit assets: UXML, USS and PanelSettings. The code that drives them is in `Runtime/Presentation`.

| Folder | Holds |
|--------|-------|
| `Screens` | One UXML per screen or tab |
| `Shared` | Reusable UXML templates: card, meter, list row, button |
| `Theme` | USS variables for color, spacing and type; mobile and desktop variants |

- Define colors and sizes as USS variables in `Theme`; do not hard-code them in screens.
- Build for portrait mobile first, then widen for Web and Windows.
- Text uses localization bindings or keys, never literal strings.
- Verify every screen on Android, Web and Windows layouts before accepting it.
