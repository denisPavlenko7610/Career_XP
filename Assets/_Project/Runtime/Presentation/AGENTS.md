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

The room is the main screen: `RoomDockView` switches Room, Work, Study, PC, Life and City in one tap, and `RoomSectionView`
shows the scene with a shop window of `RoomCardView` cards; work stays as rows. `RoomSummaryBuilder` fills the line above them. A locked row leads to the section that removes the lock (`RoomSectionMap`).
The old tabs stay behind the button at the end of a list (`RoomSectionMap.TryGetMoreKey`).

## Session shell

| Type | Owns |
|------|------|
| `SessionShellScreen` | Unity lifecycle, back input, menu and session transitions |
| `SessionShellView` | Header, room visibility and showing a projection |
| `SessionShellNavigation` | Tabs, routes and queued back requests |
| `SessionShellPanels` | Creating, displaying, localizing and disposing the panels |
| `SessionShellCommandView` | Command events from the panels and the room, busy states and command results |
| `SessionActivityCommandController` | Actions, gigs and courses |
| `SessionTradeCommandController` | Purchases, property, businesses, bank, promotion and tournaments |

A new command goes into a controller and `SessionShellCommandView`, not into the screen or the shell view.
`SessionActivityGate` refuses a second activity while one runs.

## Rules

- No business rules here. A view model reads Application queries; a button sends an Application command.
- Every card shows name, price or reward, time, effects, requirements and the reason it is locked.
- Ask for confirmation only for irreversible actions.
- All text comes from localization keys. Never concatenate translated sentences.
- Portrait only, Android phones and tablets: the room or a section scene, a bottom dock, safe areas and large touch targets.
  No landscape, Web or Windows layout. Decorative motion must stop when the Animations setting is off.
- Accessibility: text scale, keyboard and mouse, contrast, never status by color alone, sound and vibration can be off.
- Visual direction: "Midnight and amber" (GDD section 11): dark blue background, one amber accent. Readability and
  data density beat decoration.
- Create the `ScreenNavigator` once per UI lifetime and dispose it with its owner.
- Receive services through `RD.DependencyInjection` constructor injection (`[Inject]` method on MonoBehaviours only). Never resolve
  from a container or build one here; registration lives in Bootstrap.
