# AGENTS.md: Bootstrap

Assembly `CareerXP.Bootstrap`. The only composition root; may reference every other layer.

## Folders

| Folder | Holds |
|--------|-------|
| `LifetimeScopes` | VContainer scopes and the installers that register services (application-wide and per-session) |

## Rules

- Register services through constructor injection. No service locator and no scene-wide object lookups.
- The application scope holds services that outlive a session (save store, settings, localization, audio, catalogs,
  adapters). The session scope holds state tied to one loaded save and must not leak into the application scope.
- Startup runs as an ordered pipeline (`RD.Startup`): content and localization load, save load, scope build, first
  screen. A failed step shows a recoverable error, never a blank screen.
- Reach scenes and role-based assets through catalogs under `Settings`, not serialized scene fields.
- Keep `VContainerSettings.DisableScriptModifier` on: the modifier rewrites scope scripts into empty stubs.
- Content loads asynchronously (Web has no synchronous Addressables wait): `CatalogLoadingEntryPoint` is an
  `IAsyncStartable` that calls `ClassicCatalogProvider.LoadAsync`. Consumers read `Catalog` only after it completes.
- Keep this layer thin: wiring only, no game rules.
