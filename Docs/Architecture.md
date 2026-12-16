# Architecture

Career XP is a UI-only simulator on Unity 7 with UI Toolkit and VContainer. The design source of truth is
[Career_XP_GDD.md](Career_XP_GDD.md), sections 12 and 23.

## Layers

| Assembly                  | Holds                                                                         | May reference                           |
|---------------------------|-------------------------------------------------------------------------------|-----------------------------------------|
| `CareerXP.Gameplay`       | Pure rules and state: characters, time, actions, careers, economy, business    | nothing                                 |
| `CareerXP.Application`    | Use cases: sessions, commands, queries, simulation steps and ports             | Gameplay                                |
| `CareerXP.Infrastructure` | Persistence, content loading, localization, platform, ads, purchases, analytics | Application, Gameplay, `RD.*`           |
| `CareerXP.Presentation`   | UI Toolkit screens, widgets, view models, navigation, UI audio                  | Application, Gameplay, `RD.*`           |
| `CareerXP.Bootstrap`      | VContainer lifetime scopes and the startup pipeline                            | everything                              |

- Dependencies point inward: Presentation → Application → Gameplay. There is no separate Domain layer.
- Gameplay and Application have `noEngineReferences`. They know nothing about Unity, VContainer, UI, save formats, SDKs
  or ads.
- Infrastructure implements the ports declared in `Application/Ports`.
- Bootstrap is the only composition root.
- Editor code lives in `CareerXP.Editor`. Tests live in `CareerXP.EditModeTests` and `CareerXP.PlayModeTests`.

## Folder layout

The GDD tree (section 12) shows the layers directly under `Assets/_Project`. This project groups them under
`Assets/_Project/Runtime`, like Planet_IO, so Editor and Tests stay beside them. The layers, names and dependency
direction are unchanged.

## Rules

- One assembly per layer. Do not add an asmdef for a single mechanic.
- No global event bus, heavy singleton, ECS or network server.
- Content reaches the game as an immutable, typed catalog built by Infrastructure from files in `Content`.
- UI shows state from view models and sends intents as Application commands. It never changes Gameplay state directly.
- Every platform difference (Android, Web, Windows) hides behind a port and an Infrastructure implementation.
- Ad SDK types stay in `Infrastructure/Advertising` behind `#if UNITY_ANDROID`; other platforms register `UnavailableAdvertising`. The package `com.unity.external-dependency-manager` resolves the Android libraries.

## Stage D extension

Ages adds `World`, `Eras`, `Technology` and `Legacy` to Gameplay, era commands and queries to Application, era package
loading to Infrastructure, era screens to Presentation and `Content/Eras/<era_id>` to Content. It extends the layers
above and creates no new top-level layer. Do not create these folders before stage D. Availability of professions and
actions is enforced in Gameplay and Application through an `EraContext`, not only by hiding UI.

## Reusable modules

Linked from UnityTemplates (see `UnityTemplates.txt`): Foundation (Timers, Pause), Audio, Input, Save, SceneFlow,
Settings, Startup, Localization, Tutorials, Haptics, ScreenNavigation, Notifications, Cheats (development builds only), Csv and EditorTools. Each is used from
Infrastructure, Presentation or Bootstrap; Gameplay and Application never reference them.

## Composition

```
Root prefab (Settings/ApplicationLifetimeScope.prefab, set in Settings/VContainerSettings.asset)
  ApplicationLifetimeScope   (singletons for the whole app, parent of every scene scope)
    save store, settings, localization, audio, content catalogs, ad and purchase adapters
    startup pipeline (RD.Startup)
Main scene
  SessionLifetimeScope       (one per loaded save)
    clock, character, wallet, command handlers, simulation
    screens, view models and navigation (RD.ScreenNavigation)
```

`ApplicationInstaller` and `SessionInstaller` hold the registrations, so EditMode tests build the same containers without
scenes. `GameSession` is `Lifetime.Scoped`: one per `SessionLifetimeScope`, disposed with it. Subscriptions are handed to
`GameSession.Track` and released on dispose, so reloading Main never duplicates them. `VContainerSettings` has
`DisableScriptModifier` on, because the modifier overwrites scope scripts with empty stubs on import. Ports with no
adapter yet (advertising, purchases, analytics) are bound to `Unavailable*` adapters.

## Persistence

`SaveData` holds `schemaVersion`, `contentVersion`, `gameSeed`, RNG state, character, clock, wallet, bank, items,
completed courses, businesses, events, achievements and settings. Saves are local and atomic, with a backup slot and
migrations. On Web the adapter confirms the write before reporting success.
