# AGENTS.md: UI

UI Toolkit assets: UXML, USS and PanelSettings. The code that drives them is in `Runtime/Presentation`.

| Folder | Holds |
|--------|-------|
| `Screens` | One UXML per screen or tab |
| `Shared` | Reusable UXML templates: card, meter, list row, button |
| `Theme` | USS variables for color, spacing and type; mobile and desktop variants |

- Define colors and sizes as USS variables in `Theme`; do not hard-code them in screens.
- Portrait only, Android phones and tablets. No landscape or desktop layout. Tablet differences live under `.shell-root--tablet`.
- Text uses localization bindings or keys, never literal strings.
- Verify every screen in portrait at 390×844 and 800×1280 before accepting it.
