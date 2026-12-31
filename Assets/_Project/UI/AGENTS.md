# AGENTS.md: UI

UI Toolkit assets: UXML, USS and PanelSettings. The code that drives them is in `Runtime/Presentation`.

| Folder | Holds |
|--------|-------|
| `Screens` | One UXML per screen or tab |
| `Shared` | Reusable UXML templates: card, meter, list row, button |
| `Theme` | USS variables for color, spacing and type; mobile and desktop variants |

- Define colors and sizes as USS variables in `Theme`; do not hard-code them in screens.
- Write one rule per selector: edit the existing rule instead of adding a later one or a `.shell-root X` override of `X`.
  Color literals stay in `Theme` and the room art sheets. `SessionStyleSheetTests` checks both.
- Portrait only, Android phones and tablets. No landscape or desktop layout. Tablet differences live under `.shell-root--tablet`.
- Shop, food, rest, course and side-job items use `RoomCardView`: picture, one gain badge, icon facts, and a button with
  the price or the short refusal reason. Longer explanations open on tap.
- Text uses localization bindings or keys, never literal strings.
- Verify every screen in portrait at 390×844 and 800×1280 before accepting it.
