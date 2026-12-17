# AGENTS.md: Presentation

Assembly `CareerXP.Presentation`. UI Toolkit screens and navigation. References Application and Gameplay.

## Folders

| Folder | Holds |
|--------|-------|
| `UI` | Root document, theme application, layout switching (mobile and desktop) |
| `Screens` | One class per screen (the 6 tabs and their subscreens) |
| `Widgets` | Reusable cards, meters, buttons, lists |
| `ViewModels` | State prepared for views from Application queries |
| `Navigation` | `RD.ScreenNavigation` registration and tab switching |
| `Audio` | UI sound and haptic triggers |

## Stage A tabs

Profile, Finance, Computer, Programs, Learning and Work, Rest and Life. Career and work are reachable in one or two
taps from Profile. Hide unopened features in stage B instead of showing dead buttons.

## Rules

- No business rules here. A view model reads Application queries; a button sends an Application command.
- Every card shows name, price or reward, time, effects, requirements and the reason it is locked.
- Ask for confirmation only for irreversible actions.
- All text comes from localization keys. Never concatenate translated sentences.
- Android is portrait with a compact horizontal tab strip directly below the fixed top bar for money and time, safe areas and large touch targets.
  Web and Windows use a side panel, central content and a right-hand stats panel when wide, and fall back to the mobile
  layout when narrow.
- Accessibility: text scale, keyboard and mouse, contrast, never status by color alone, sound and vibration can be off.
- Visual direction: dark graphite-blue background, teal accent, green for income, amber for warnings. Readability and
  data density beat decoration.
- Create the `ScreenNavigator` once per UI lifetime and dispose it with its owner.
- Receive services through `RD.DependencyInjection` constructor injection (`[Inject]` method on MonoBehaviours only). Never resolve
  from a container or build one here; registration lives in Bootstrap.
