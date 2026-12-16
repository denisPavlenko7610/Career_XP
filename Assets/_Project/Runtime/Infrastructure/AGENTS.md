# AGENTS.md: Infrastructure

Assembly `CareerXP.Infrastructure`. Implements Application ports. May reference Application, Gameplay and `RD.*`.

## Folders

| Folder | Holds |
|--------|-------|
| `Persistence` | Save store over `RD.Save`: atomic local write, backup slot, migrations, Web browser adapter |
| `Content` | Loading and mapping CSV, JSON and ScriptableObject data into immutable catalogs. `AddressablesTextSource` reads CSV text through Addressables, `ClassicCatalogProvider` builds `ClassicCatalog` from it |
| `Localization` | `RD.Localization` and Unity Localization adapters for EN, UK, RU |
| `Platform` | Android, Web and Windows specifics, safe areas, haptics, input |
| `Advertising` | Ad adapter: rewarded only in stage A, interstitial disabled |
| `Purchases` | Remove Ads and Supporter entitlements, kept apart from in-game money |
| `Analytics` | Event adapter, no personal data |

## Rules

- Never leak SDK types outside this assembly. Every adapter can return `Unavailable`.
- Rewarded ads: voluntary, at most 3 per day at the start, granted only after SDK confirmation and idempotently.
- The Windows Premium build must not include ad dependencies; isolate ad code so it can be excluded.
- Web persistence confirms a write before reporting success. Recover from corrupt saves through the backup slot.
- Give every wait on an external system a timeout and check ownership of every async result.
- Verify the platform support of each linked module before using it (Android, Web and Windows).
