# AGENTS.md

Career XP is a 2D, UI-driven career and economy simulator (Programmer Simulator, later Life Simulator) for Android, Web
and Windows / Microsoft Store. Unity 7000.0.0b2, URP 2D, UI Toolkit, RD.DependencyInjection. No 3D world, no mandatory server.
Localization: EN, UK, RU.

## Language

- Write everything in English except localization: code, identifiers, this file, docs, commit messages, test names and
  assertion messages.
- Exception: [Docs/Career_XP_GDD.md](Docs/Career_XP_GDD.md) and [Docs/Tasks.md](Docs/Tasks.md)
  are written in Russian and stay that way.
- Player-visible text lives only in localization tables (`key, en, uk, ru`), never in logic or UI code.

## Code formatting

- Use tabs for indentation in C# files, with a tab width of 4, as specified in `.editorconfig`.
- Separate logical blocks of code with a blank line: between members, between groups of statements, after a closing
  brace of an `if`, `for`, `foreach`, `while`, `switch` or `try` block, and before `return`.
- Declare locals with explicit types, never `var`, even when the type is obvious from the right-hand side.
- Apply these rules to code you add or edit. Do not reformat untouched lines.
- Do not add code comments or XML docs. Put explanations in `Docs/`.

## Design source of truth

- [Docs/Career_XP_GDD.md](Docs/Career_XP_GDD.md) holds the product requirements, balance targets and the roadmap
  (sections 15 and 24). Change the GDD first, then the code and tests.
- [Docs/Tasks.md](Docs/Tasks.md) is the only task list: always take the next task from it first (main ids such as
  `A04.02`, then the UI ids `UI-A01.01`; the `[ ]` items in order, respecting gates), never from memory or other files. Every task
  stays `[ ]` until the acceptance criterion is met. Work on one id at a time: check its inputs and the existing code, name
  the files you will change, implement the task with tests for the normal path, refusal and boundaries, and report the id,
  changes, commands and results. Do not mark `[x]` before the acceptance criterion holds.
- Both files are large (GDD about 200 KB, Tasks.md about 360 KB): search for the heading or task id and read only that section. Re-read
  the exact section before editing it, and never cite a file you only searched.
- Stages: A Classic, B Programmer, C Life, D Ages. Finish A (gate A4) before B, B (gate B3) before C, and C (gate C6) before D. Do not
  create empty folders for later stages.
- Every number in the GDD is an initial design value, not data from the reference game. Rebalance prices, XP
  thresholds and payout speed in batches based on measured playtests, never with ads.
- Never copy the reference game's APK, source, texts, art, name or exact layout. All content is created from scratch.

## Architecture

- Layers: Presentation → Application → Gameplay. Infrastructure implements Application ports and may reference Gameplay.
  Bootstrap composes everything. Details and the assembly table are in [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md).
- Gameplay and Application are pure C# (`noEngineReferences`): no Unity, dependency injection, UI, save format, SDK or ad types.
- `RD.DependencyInjection` is the only DI container (linked from the sibling `../RD.DependencyInjection` checkout).
  Register every service in the installers under `Bootstrap/LifetimeScopes`, use
  `Lifetime.Singleton` for application-wide services and `Lifetime.Scoped` for per-session state, and take dependencies
  through the constructor. `[Inject]` methods only on MonoBehaviours composed by a scope. Never call `Resolve`, build
  a container, `new` a service or use a static `Instance` outside Bootstrap and tests. No service locator.
- Few large assemblies per layer, not one asmdef per mechanic. No heavy singletons. No Domain layer, ECS, global event bus
  or network server without an ADR.
- Stage D adds `World`, `Eras`, `Technology` and `Legacy` inside Gameplay and `Content/Eras/<era_id>` inside Content
  (GDD section 12). It extends the existing tree and never replaces a layer.

## Simulation rules

- One shared game clock in whole minutes drives needs, work, study and business. A day has 24 hours; never wait for
  real time.
- A command runs in this order: check requirements, reserve the cost, advance time to the next event or period
  boundary, apply the result, process overdue obligations, save. A failure leaves no partial purchase.
- Money is stored as integer cents. XP and rewards are calculated in one place. Durations are never negative.
- The player can never be locked out: free sleep and minimal free food are always available, and unpaid rent moves the
  player to basic housing instead of ending the game.
- Bank interest accrues once per game month. Buying and selling must not create money.
- Randomness comes from a seeded generator whose state is saved, so runs are deterministic.

## Data and saves

- Content is data: CSV for flat tables, JSON or ScriptableObject for nested structures, stable ids independent of
  names. See [Assets/_Project/Content/AGENTS.md](Assets/_Project/Content/AGENTS.md).
- Save after each successful command, atomically, with a backup slot, `schemaVersion` and migrations. Purchases and
  entitlements are stored apart from in-game money.

## UnityTemplates

- Reusable modules are linked from `../UnityTemplates` with directory junctions. The selection is `UnityTemplates.txt`.
  After changing it, close Unity and run `../UnityTemplates/Tools/Link-UnityTemplates.ps1` from this folder.
- Linked folders are the source checkout itself and stay out of Git. Never edit them from here unless you mean to change
  the shared library, and never also install the same module through the Package Manager.
- Before writing any reusable code (parsing, saves, settings, audio, input, navigation, toasts, timers, localization,
  startup and so on), check [Docs/UNITYTEMPLATES_CATALOG.md](Docs/UNITYTEMPLATES_CATALOG.md) (linked status) and the full
  `../UnityTemplates/Assets/UnityTemplates/Documentation/ModulesCatalog.md`, then the module README, for an existing module. Reuse or adapt it, and write own code only when no module fits (record why in
  [Docs/UNITYTEMPLATES_AUDIT.md](Docs/UNITYTEMPLATES_AUDIT.md)). Linked modules never enter Gameplay or Application.
- Read the module README before using a module. See [Assets/UnityTemplates/AGENTS.md](Assets/UnityTemplates/AGENTS.md).

## Testing

- Pure C# rules get EditMode tests. See [Assets/_Project/Tests/AGENTS.md](Assets/_Project/Tests/AGENTS.md).
- During development, check compilation on the active Editor/target. Defer the full Android/Web/Windows compile/build matrix
  until the end of development; run earlier platform-specific checks only when a change directly affects that platform or
  an active blocker requires it.
- Re-run the balance probe after changing any price, threshold or formula and compare against GDD section 07.
- Definition of done: the project compiles, tests pass, the log has no new errors, UI is localized, saves load or
  migrate, data validates and new dependencies are documented.

## Release

- Ads only through an adapter that may return `Unavailable`. Rewarded ads are voluntary, idempotent and granted only
  after SDK confirmation. Windows Premium carries no ad dependencies. No paid energy limits, loot boxes or forced
  subscription.
- Re-check store rules and trademark availability before a commercial release (GDD section 16).

## Working rules

- Do not commit unless asked.
- Report task results in the chat reply only. Never create report, summary or status files for a task (for example `*_Report.md`, `*_SUMMARY.md`, `TASK_RESULT.md`).
- Commit messages are a single short subject line: no body, no co-author or attribution trailer, no generated-by line.
- Close Unity before moving or deleting folders that contain `.meta` files, or move them together with their `.meta`.

## Asset selection

- First search the project for existing assets and use suitable ones. Only if none fits should you download free assets
  that match the project's needs and visual direction; verify from the authoritative source that the license permits
  commercial use, and retain required attribution and license records.

## Task difficulty labels

- After a task is accepted, keep only its `[x]` status, stable ID and short title in `Docs/Tasks.md`. Remove implementation steps, file lists, acceptance criteria and completion notes from the task card. Leave separate design, validation and history records untouched.
- Every open task in [Docs/Tasks.md](Docs/Tasks.md) carries one label: `Junie Lite / Luna`, `Sonnet / Sol`, `Opus / Astra` or `Владелец`. The table and rules are in that file.
- The name after the slash is the GPT counterpart (Luna, Sol, Astra). Always write the full label.
- Add the label in the same edit that adds a task. When unsure, pick the stronger label.
- `Junie Lite / Luna` (JetBrains Junie, free Lite model): a complete task with named files (up to 5), exact steps, what not to touch and a
  console check. No decisions and no Unity Editor work. Anything less complete is `Sonnet / Sol`.
- `Sonnet / Sol`: a feature that follows an existing pattern, with tests; content with clear criteria. `Opus / Astra`: architecture, saves and migrations,
  simulation, economy and balance, large refactoring, visual design, gates.
- `Владелец`: only what an agent may not do: money, accounts and secrets, the final publish button, inviting live testers. Opus makes every
  other decision, including removing unused files that are in Git, and records it in the task as "Решение:".
- Split mixed tasks: the decision goes to `Opus / Astra`, the mechanical part becomes a `Junie Lite / Luna` task.
- Take the first open, unblocked task with your own label. A label never overrides task order between stages, dependencies or gates.
- Name what a task waits for by ID inside its card, one sentence: `Зависит от A04.02, A05.01–A05.03.` Use exact IDs or ranges. The task counter reads only this form
  (dependency tables with an `ID` column work too), so a blocker described only in prose counts as free.
- `Docs/Tasks.md` starts with hidden `<!-- stage-order: ... -->` lines: `этап A = A, UI-A → gate A4 = A4:` means that the next stage waits until every open task of the
  previous one is closed. Update them in the same edit that adds an ID prefix, a stage or a gate, or changes their order.
- After two failed checks, or when the task needs a decision or files it does not name, a weaker model stops, reverts its own edits,
  raises the label by one level and records why. If only a Unity check is left, Junie Lite keeps its edits and sets the label to `Sonnet / Sol`.
- Never present a check without live testers or a real device as feedback from people or a device run.

## Folder guides

| Folder | Guide |
|--------|-------|
| `Docs` | [AGENTS.md](Docs/AGENTS.md) |
| `Assets/_Project` | [AGENTS.md](Assets/_Project/AGENTS.md) |
| `Assets/_Project/Runtime/Gameplay` | [AGENTS.md](Assets/_Project/Runtime/Gameplay/AGENTS.md) |
| `Assets/_Project/Runtime/Application` | [AGENTS.md](Assets/_Project/Runtime/Application/AGENTS.md) |
| `Assets/_Project/Runtime/Infrastructure` | [AGENTS.md](Assets/_Project/Runtime/Infrastructure/AGENTS.md) |
| `Assets/_Project/Runtime/Presentation` | [AGENTS.md](Assets/_Project/Runtime/Presentation/AGENTS.md) |
| `Assets/_Project/Runtime/Bootstrap` | [AGENTS.md](Assets/_Project/Runtime/Bootstrap/AGENTS.md) |
| `Assets/_Project/Content` | [AGENTS.md](Assets/_Project/Content/AGENTS.md) |
| `Assets/_Project/Localization` | [AGENTS.md](Assets/_Project/Localization/AGENTS.md) |
| `Assets/_Project/UI` | [AGENTS.md](Assets/_Project/UI/AGENTS.md) |
| `Assets/_Project/Editor` | [AGENTS.md](Assets/_Project/Editor/AGENTS.md) |
| `Assets/_Project/Tests` | [AGENTS.md](Assets/_Project/Tests/AGENTS.md) |
| `Assets/UnityTemplates` | [AGENTS.md](Assets/UnityTemplates/AGENTS.md) |

## Partial types

- Do not use `partial` types. Allow `partial` only when a framework or source generator requires it (for example attributes or Unity/source-generated code); otherwise keep each type in one file.

## No side branches

- Commit directly to `master`. Do not create feature or task branches unless the user asks for one.
