# UnityTemplates Audit

Backlog task: A01.04. Source: `../UnityTemplates/Assets/UnityTemplates` (asmdef files and module READMEs), checked on
2026-12-16. Selection is in `UnityTemplates.txt`. Modules are linked as junctions, never edited here.

Decisions: reuse = use as is, adapt = use behind an own adapter or wrapper, omit = not used now.

| Module | Assembly | Depends on | Decision | Used from | Reason |
|--------|----------|------------|----------|-----------|--------|
| Foundation | `RD.Foundation` | none | reuse | Infrastructure, Presentation, Bootstrap | Shared primitives such as `Result`. Has engine references, so Gameplay and Application never use it. |
| Foundation Pause | `RD.Pause` | Foundation | reuse | Presentation, Bootstrap | Pause for UI and the app. Game time pauses by not advancing the own clock. |
| Foundation Timers | `RD.Timers` | none | adapt | Presentation | UI timing only. Never drives the game clock (minutes, own clock in Gameplay). |
| Foundation Spatial | `RD.Foundation.Spatial` | Foundation | omit | none | 2D UI game, no world space. |
| Csv | `RD.Csv` | none, `noEngineReferences` | reuse | Infrastructure, Editor | Flat catalog import (A02.03). Verify UTF-8, quotes and invariant culture there. |
| Save | `RD.Save` | Foundation | adapt | Infrastructure | Wrap behind an Application port. Atomic write, backup slot, `schemaVersion` and migrations are checked in A05. |
| Settings | `RD.Settings` | Foundation | reuse | Infrastructure, Presentation, Bootstrap | Sound, language, reduced motion. Uses PlayerPrefs store. |
| Startup | `RD.Startup` | Foundation | reuse | Bootstrap | Startup pipeline. No DI dependency. |
| SceneFlow | `RD.SceneFlow` (+ Editor) | Foundation | reuse | Bootstrap | Boot and Main scenes. Paths in the catalog need reconfiguring after import (README note). |
| Localization | `RD.Localization` | Foundation | reuse | Infrastructure, Presentation | `ILocalizationProvider` for en, uk, ru. |
| Localization Unity | `RD.Localization.Unity` | Localization, `com.unity.localization`, Addressables | adapt | Infrastructure, Bootstrap | Unity Localization provider. Alternative is the CSV provider from `UIStrings.csv`. Decide in A16 or earlier. |
| Audio | `RD.Audio` | Foundation | reuse | Infrastructure, Presentation, Bootstrap | UI sound and music, volume settings. |
| Input | `RD.Input` | Input System, Foundation | reuse | Infrastructure, Presentation | Mouse, touch, keyboard focus. UI Toolkit handles most pointer input itself. |
| Haptics | `RD.Haptics` | none | adapt | Presentation | Optional and disableable. README targets Android and iOS; no Web or Windows behavior is documented, so wrap and no-op there. |
| ScreenNavigation | `RD.ScreenNavigation` | Foundation | reuse | Presentation | Screen ids and intents, UI Toolkit view adapter. |
| Tutorials | `RD.Tutorials` (+ Editor) | Foundation | reuse | Presentation | First-10-minutes onboarding. |
| EditorTools | `RD.EditorTools.Editor` | none | reuse | Editor only | Scene switcher with a boot scene. |

## Not selected, checked for reuse

| Module | Decision | Reason |
|--------|----------|--------|
| Wallet, Progression, Inventory, Equipment, Stats, Rewards, Conditions | omit | Own pure C# Gameplay is required (money in integer cents, one XP calculator). They reference Unity, so they cannot enter Gameplay. |
| Tween | not found | No tween module exists in the library. Use USS transitions and a small own animator. Record the choice in A06. |
| Analytics, Notifications, Cheats | omit for now | Analytics and ads belong to stage B or release (B10). Cheats may help balance in A15. |

## Findings

- No API outside the asmdef names listed above was assumed. Class-level APIs are read from each module's README when the
  task that needs them starts.
- Version gap: the library project uses Unity 6000.0.85f2 (`ProjectSettings/ProjectVersion.txt`) while its docs say Unity 7
  (verified on 7000.0.0a23). Career XP uses 7000.0.0b1. Compile the linked modules in this project before relying on them
  (A01.03 and A01.05).
- Web and Android compatibility is documented only for Haptics (device-only). Check Save on Web (write confirmation) in
  A05, and Audio and Input on Web in A01.07.
