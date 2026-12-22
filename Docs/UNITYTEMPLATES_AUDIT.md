# UnityTemplates Audit

Backlog tasks: A01.04 and UI-A01.02. Source: `../UnityTemplates/Assets/UnityTemplates` (ModulesCatalog.md and module
READMEs), checked on 2026-12-16. Selection is in `UnityTemplates.txt`. Modules are linked as junctions, never edited here.

Decisions: reuse = use as is, adapt = use behind an own adapter or wrapper, omit = not used now.

| Module | Version | Assembly | Depends on | Decision | Used from | Reason |
|--------|---------|----------|------------|----------|-----------|--------|
| Foundation | 1.0.0 | `RD.Foundation` | none | reuse | Infrastructure, Presentation, Bootstrap | Shared primitives such as `Result`. Has engine references, so Gameplay and Application never use it. |
| Foundation Pause | 1.0.0 | `RD.Pause` | Foundation | reuse | Presentation, Bootstrap | Pause for UI and the app. Game time pauses by not advancing the own clock. |
| Foundation Timers | 1.0.0 | `RD.Timers` | none | adapt | Presentation | UI timing only. Never drives the game clock (minutes, own clock in Gameplay). |
| Foundation Spatial | 1.0.0 | `RD.Foundation.Spatial` | Foundation | omit | none | 2D UI game, no world space. |
| Csv | 1.0.0 | `RD.Csv` | none, `noEngineReferences` | reuse | Infrastructure, Editor | Flat catalog import (A02.03). Verify UTF-8, quotes and invariant culture there. |
| Save | 1.0.0 | `RD.Save` | Foundation | adapt | Infrastructure | Wrap behind an Application port. Atomic write, backup slot, `schemaVersion` and migrations are checked in A05. |
| Settings | 1.0.0 | `RD.Settings` | Foundation | reuse | Infrastructure, Presentation, Bootstrap | Sound, language, reduced motion. Uses PlayerPrefs store. |
| Startup | 1.0.0 | `RD.Startup` | Foundation | reuse | Bootstrap | Startup pipeline. No DI dependency. |
| SceneFlow | 1.0.0 | `RD.SceneFlow` (+ Editor) | Foundation | reuse | Bootstrap | Boot and Main scenes. Paths in the catalog need reconfiguring after import (README note). |
| Localization | 1.0.0 | `RD.Localization` | Foundation | reuse | Infrastructure, Presentation | `ILocalizationProvider` for en, uk, ru. |
| Localization Unity adapter | 1.0.0 | `RD.Localization.Integration` | Localization, `com.unity.localization` 2.0.0, Addressables 4.2.0 (module README) | omit for now | none | The project uses the CSV provider. Its locked Addressables 5.0.0 differs from the adapter README's 4.2.0; verify compatibility before enabling the adapter. |
| Audio | 1.0.0 | `RD.Audio` | Foundation | reuse | Infrastructure, Presentation, Bootstrap | UI sound and music, volume settings. |
| Input | 1.0.0 | `RD.Input` | Input System, Foundation | reuse | Infrastructure, Presentation | Mouse, touch, keyboard focus. UI Toolkit handles most pointer input itself. |
| Haptics | 1.0.0 | `RD.Haptics` | none | adapt | Presentation | Optional and disableable. README targets Android and iOS; no Web or Windows behavior is documented, so wrap and no-op there. |
| ScreenNavigation | 1.0.0 | `RD.ScreenNavigation` | Foundation | reuse | Presentation | Screen ids and intents, UI Toolkit view adapter. |
| Tutorials | 1.0.0 | `RD.Tutorials` (+ Editor) | Foundation | reuse | Presentation | First-10-minutes onboarding. |
| Notifications | 1.0.0 | `RD.Notifications` | Foundation, uielements | reuse | Presentation | Toast queue with a UI Toolkit stack for save, reward and error messages. Text comes from localization tables. Uses unscaled time, so it never drives the game clock. |
| Cheats | 1.0.0 | `RD.Cheats` | Foundation, uielements | adapt | Bootstrap (development builds only) | Balance and playtest panel for A15 (add money, skip time). Registered behind a development-build guard and compiled out of release players. Never called from Gameplay. |
| EditorTools | 1.0.0 | `RD.EditorTools.Editor` | none | reuse | Editor only | Scene switcher with a boot scene. |

## Not selected, checked for reuse

| Module | Decision | Reason |
|--------|----------|--------|
| Wallet, Progression, Inventory, Equipment, Stats, Rewards, Conditions | omit | Own pure C# Gameplay is required (money in integer cents, one XP calculator). They reference Unity, so they cannot enter Gameplay. |
| Tween | not found | No tween module exists in the library. Use USS transitions and a small own animator. Record the choice in A06. |
| Analytics | omit for now | Analytics and ads belong to stage B or release (B10). |
| Menus | omit | Main, pause and settings screens follow the own UI specification; Settings and ScreenNavigation already cover the logic. |
| Action card widget | omit | No UnityTemplates module provides a data-driven UI Toolkit card for the project's localized action query and command contract; implement the thin widget in Presentation and keep availability rules in Application. |
| Generic UI components | omit | The catalog has no reusable UI Toolkit card, stat tile, section, separator, status-icon or NeedBar module; use built-in UI Toolkit elements with project-owned semantic USS classes. |
| UI icon registry | omit | No catalog module maps stable UI icon keys to textures or a fallback; use a small Presentation catalog over the existing CC0 icon assets, with a visible fallback and diagnostics. |
| Events | omit | AGENTS.md forbids a global event bus. |
| Attributes, Extensions | omit | Editor and inspector helpers not needed for a UI-only game. |
| Addressables | omit | Own 30-line `AddressablesTextSource` calls the native API: one startup load per CSV, each handle released right after the text is copied, so the module's leases add nothing. Linking needs Unity closed. Revisit when prefabs or remote content are loaded. |
| Achievements | omit | Achievements are part of Gameplay, which stays free of engine and library references. Revisit only if the module proves engine-free. |

## UI-A01.02 — UI module API review

Catalog package versions are 1.0.0 for the listed UnityTemplates modules. `linked` reflects the current
`UnityTemplates.txt`; Unity package versions below come from `Packages/manifest.json` and `Packages/packages-lock.json`.

| Capability | Module, version, link state | Verified API | Decision and constraint |
|------------|---------------------------|--------------|-------------------------|
| UI navigation | `Modules/Presentation/ScreenNavigation`, 1.0.0, linked | `IScreen`, `ScreenNavigator`, `PushAsync`, `ReplaceAsync`, `PopAsync`; `IScreenNavigator` for consumers | Reuse for screen-stack navigation. Views already exist and own their animations; the module does not instantiate views or route input. |
| UI notifications | `Modules/Presentation/Notifications`, 1.0.0, linked | `NotificationCenter`, `NotificationRequest`, `NotificationView`, `Post` | Reuse for transient toasts. Pass localized text; safe-area behavior is documented as Editor-verified, not device-verified. |
| Confirmation dialog | No matching UI Toolkit modal component in the catalog | None | Omit library module; implement one focused Presentation widget because the game requires a full-screen input shield, trapped/restored focus, Back cancellation, and one-shot confirmation callbacks. |
| Menus | `Modules/Presentation/Menus`, 1.0.0, not linked | `Menu`, `SettingsPage`, `MenuView`, `SettingsPageView` | Omit for the game-specific six-tab shell and settings UI. Do not duplicate its menu implementation; current `RD.Settings` and `RD.ScreenNavigation` cover reusable settings and navigation logic. |
| Localization | `Modules/Framework/Localization`, 1.0.0, linked | `LocalizationService.Get`, `TryGet`, `SetLocaleAsync`; `ILocalizationProvider` | Reuse the facade. `LocalizationInstaller` already wires the project CSV provider; keep table parsing and localization data project-owned. |
| Unity Localization adapter | Optional adapter in the linked Localization module, 1.0.0 | `UnityLocalizationProvider.InitializeAsync`; README names assembly `RD.Localization.Integration` | Omit until compatibility is verified: module README targets Localization 2.0.0 and Addressables 4.2.0; the project locks Localization 2.0.0 and Addressables 5.0.0. The core facade works with the existing CSV provider. |
| Input | `Modules/Core/Input`, 1.0.0, linked | `InputServices.Attach`, `Contexts.Push`, `SubscribePerformed`, `Rebinding.RebindAsync`, `Bindings.TrySave`, `InputDeviceTracker` | Reuse for action-map ownership, rebinding and device glyphs. UI Toolkit handles ordinary pointer input; project Input System is 7.0.0. |
| Tween | No module in the catalog | None | Use UI Toolkit USS transitions for simple presentation. Add a small project-owned animator only if a real requirement needs it; do not add a tween dependency now. |
| Tutorials | `Modules/Framework/Tutorials`, 1.0.0, linked | `TutorialService`, `TutorialDefinition`, `TryCompleteStep`, `TutorialOverlay`, `ITutorialProgressStore` | Reuse sequencing and overlay; gameplay owns authoritative conditions, and project code supplies localization and save-backed progress when needed. |
| Pause | `Foundation/Runtime/Pause`, 1.0.0, linked | `PauseService.RequestPause` returns an owned disposable handle; optional `UnityTimeScalePauseController` | Reuse pause ownership. The optional time-scale controller is not the game clock; pause simulation by stopping advancement of the shared game clock. |
| Save/load | `Modules/Core/Save`, 1.0.0, linked | `SaveStore.SaveAsync`, `LoadAsync`, `DeleteAsync`; `ISaveStorage`; load preparation callback | Adapt behind an Application port. The game owns the root DTO, schema version, migrations and validation; README verification is Windows Editor only, not WebGL or device builds. |

`com.unity.ui` is 2.0.0; UI Toolkit is the native UI layer, not a UnityTemplates module. The project already uses
`RD.Localization.LocalizationService` with `CsvLocalizationProvider`; no duplicate runtime implementations of the
other audited module APIs were found. Input, Save, Pause, Tutorials and ScreenNavigation remain separate from Gameplay
and Application where the architecture requires it.

## Findings

- No API outside the asmdef names listed above was assumed. Class-level APIs are read from each module's README when the
  task that needs them starts.
- The standalone `Tools/validate_gamedata.py` uses Python's standard-library `csv` module because it runs without Unity
  and cannot consume the linked C# `RD.Csv` assembly. Runtime and Unity catalog import continue using `RD.Csv`.
- Version gap: the library project uses Unity 6000.0.85f2 (`ProjectSettings/ProjectVersion.txt`) while its docs say Unity 7
  (verified on 7000.0.0a23). Career XP uses 7000.0.0b1. Compile the linked modules in this project before relying on them
  (A01.03 and A01.05).
- Web and Android compatibility is documented only for Haptics (device-only). Check Save on Web (write confirmation) in
  A05, and Audio and Input on Web in A01.07.
