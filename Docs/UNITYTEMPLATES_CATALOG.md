# UnityTemplates Catalog

Quick index of what `../UnityTemplates` offers, so a need is checked against it before new code is written. Source:
`../UnityTemplates/Assets/UnityTemplates/Documentation/ModulesCatalog.md` (generated there, checked 2026-12-16). Read the module
`README.md` before using one. The decision for each selected or rejected module is in [UNITYTEMPLATES_AUDIT.md](UNITYTEMPLATES_AUDIT.md).

Status: `linked` = listed in `UnityTemplates.txt`. `-` = not linked. Linking needs Unity closed and `../UnityTemplates/Tools/Link-UnityTemplates.ps1`.
Gameplay and Application never reference these assemblies.


## Base and tools

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `EditorTools` | Editor-only toolbar scene switcher with an optional boot scene for Play Mode. Excluded from Player builds. |  | linked |
| `Foundation` | Shared domain-neutral base for RD modules: Result, disposable ownership, AsyncGate, validated ids, guards, timers, pause and spatial helpers. Also holds optional demo support used by module samples. |  | linked |

## Genre kits

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Kits/CityBuilder` | City-builder construction kit: paid building placement and owned demolition over a wallet, with a connected prefab and playable demo. | building-placement, foundation, map-camera, wallet | - |
| `Kits/EnemyAI` | Enemy NPC kit built from one state machine: patrol, detect, chase, attack and search, with a playable NavMesh demo. | detection-sensor, foundation, nav-mesh-movement, patrol, state-machine | - |
| `Kits/Melee` | Top-down melee arena kit: combo strikes, dodge rolls, knockback, hit feedback and enemy waves in a connected prefab and playable demo. | combat-core, foundation, health, hit-feedback, melee-combat, spawner, top-down-character, wave-spawner | - |
| `Kits/Platformer` | 3D side-view platformer starter: character prefab with responsive jump and dash, following camera and a playable course. | dash, foundation, responsive-jump | - |
| `Kits/Puzzle` | First-person puzzle room kit: lever, pressure plate, pushable crate and door wired into a connected prefab and playable demo. | first-person-character, foundation, interactable, switches | - |
| `Kits/Racing` | Arcade time-trial kit: circuit, ordered checkpoints, laps and timing with a connected prefab and playable demo. | foundation, top-down-character | - |
| `Kits/Roguelike` | Roguelike room-clear kit: wave encounters across configurable rooms with rewards, a connected prefab and playable demo. | foundation, health, horde, spawner, top-down-character, wallet, wave-spawner | - |
| `Kits/RPG` | RPG errand kit combining inventory, quests and wallet into a configurable fetch-and-deliver workflow with a playable demo. | foundation, inventory, quests, wallet | - |
| `Kits/Shooter` | First-person arena shooter kit: rifle and shotgun with ammo, reloads, recoil and spread against enemy waves in a playable demo. | combat-core, first-person-character, foundation, health, hit-feedback, spawner, wave-spawner, weapons | - |
| `Kits/Stealth` | Top-down stealth kit: patrolling guards with vision cones and last-known-position pursuit, doors and a playable level. | chase-target-memory, detection-sensor, foundation, patrol, switches, top-down-character | - |
| `Kits/Strategy` | Strategy unit-command kit: unit selection and move-order delivery with a playable map demo. | building-placement, foundation, map-camera | - |
| `Kits/Survival` | Survival encounter kit: a connected arena prefab with wave-spawned hordes and a playable two-wave scene. | foundation, health, horde, spawner, top-down-character, wave-spawner | - |
| `Kits/TopDown` | 3D top-down starter: independent XZ movement and cursor aiming with a following map camera and a playable demo. | foundation, map-camera, top-down-character | - |
| `Kits/TowerDefense` | Tower-defense battle kit: authored enemy path, sequential waves, player-placed towers, target selection and a base that wins or loses. | building-placement, foundation, health, map-camera, spawner, wave-spawner | - |

## Modules / AI

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/AI/ChaseTargetMemory` | Remembers the last observed position of one target for an AI actor and drives chase, search and give-up timing. | foundation | - |
| `Modules/AI/DetectionSensor` | Field-of-view and line-of-sight sensor that reports which targets an observer currently sees. | foundation | - |
| `Modules/AI/NavMeshMovement` | Owned wrapper around one NavMeshAgent with explicit MoveTo, Tick and arrival semantics. |  | - |
| `Modules/AI/Patrol` | Waypoint patrol for moving objects with loop and ping-pong modes and an optional NavMesh driver. | foundation, nav-mesh-movement | - |
| `Modules/AI/Spawner` | Prefab spawner with spawn points, a live-instance limit and owned instance tracking, driven by the caller. | foundation | - |
| `Modules/AI/StateMachine` | Small synchronous and asynchronous finite state machines with explicit ownership of registered states. | foundation | - |
| `Modules/AI/WaveSpawner` | Sequential waves over one or more Spawners: fixed counts at intervals, waiting for each wave to clear. | foundation, spawner | - |

## Modules / Combat

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Combat/BreakableObject` | Destructible object that swaps an intact model for broken pieces when its health is depleted. | combat-core, foundation, health | - |
| `Modules/Combat/Checkpoint` | Ordered level checkpoints with a checkpoint set that records the active respawn point. | foundation | - |
| `Modules/Combat/CombatCore` | Shared combat glue: HealthCarrier MonoBehaviour bridge, hit routing and one-shot explosions. | foundation, health | - |
| `Modules/Combat/DamageOverTime` | Damage-over-time status effects applied to a HealthCarrier with deterministic tick counting. | combat-core, foundation, health, status-effects | - |
| `Modules/Combat/DamageZone` | Trigger volume that damages health carriers on entry and at a fixed interval while they stay inside. | combat-core, foundation, health | - |
| `Modules/Combat/ExplosiveBarrel` | Barrel that explodes when its health is depleted and damages carriers in a radius. | combat-core, foundation, health | - |
| `Modules/Combat/Health` | Plain C# health pool per actor with damage rules, healing, death events and explicit disposal. | foundation | - |
| `Modules/Combat/HitFeedback` | Hit reactions for health carriers: renderer flash and hit stop. | combat-core, foundation, health | - |
| `Modules/Combat/Horde` | Simulation of many simple melee members chasing a target with contact damage, without per-member GameObject logic. | foundation, health | - |
| `Modules/Combat/MeleeCombat` | Melee attacks with hit windows, combo buffering, dodge roll, parry and knockback. | combat-core, foundation, health | - |
| `Modules/Combat/Projectiles` | Physics projectiles, homing projectiles and grenades with impact damage and single-use lifecycle. | combat-core, foundation, health | - |
| `Modules/Combat/Respawn` | Respawns a character at the active checkpoint or a fallback point after death and restores its health. | combat-core, foundation, health | - |
| `Modules/Combat/StatusEffects` | Typed status effect service with stacking, durations and grouped dispatch. | foundation | - |
| `Modules/Combat/Targeting` | Target selection and lock-on for an observer transform with ordered switching. | foundation | - |
| `Modules/Combat/Weapons` | Instant-fire weapons with fire rate, ammo and reloads, recoil, spread, shotgun pellets, charge and weapon switching. | combat-core, foundation, health | - |

## Modules / Core

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Core/Audio` | Audio service with owned sources and volume control bound to a lifetime owner. | foundation | linked |
| `Modules/Core/Input` | Input System convenience layer: action bundles, disposable subscriptions and rebinding with persistence. Requires the Input System package. | foundation | linked |
| `Modules/Core/Save` | Versioned save slots over a serializable root DTO with atomic file storage, compression and optional encryption. | foundation | linked |
| `Modules/Core/SceneFlow` | Scene catalog with stable ids and asynchronous, cancellable scene transitions. | foundation | linked |
| `Modules/Core/Settings` | Typed application settings with keys, codecs, normalization, persistence and change notifications. | foundation | linked |
| `Modules/Core/Startup` | Ordered asynchronous startup steps with cancellation and a defined failure contract. | foundation | linked |

## Modules / Framework

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Framework/Addressables` | Addressables helpers for owned handles, download size checks and progress-reporting downloads. Requires the Addressables package. |  | - |
| `Modules/Framework/Analytics` | Routes immutable game events to one or more analytics providers. Optional provider adapters compile only when their SDK is installed. | foundation | - |
| `Modules/Framework/Attributes` | Inspector helpers: automatic component assignment, inspector buttons and scene path fields. | foundation | - |
| `Modules/Framework/Cheats` | Runtime cheat panel with pages and controls over game-owned state, built with UI Toolkit. | foundation | linked |
| `Modules/Framework/Events` | Small synchronous event bus for facts shared by independent systems. |  | - |
| `Modules/Framework/Extensions` | Static helpers for collections, Unity values and objects, and uGUI coordinate conversion. |  | - |
| `Modules/Framework/Localization` | Localization abstraction with a provider interface; an optional adapter compiles when Unity Localization is installed. | foundation | linked |
| `Modules/Framework/Tutorials` | Ordered tutorials defined in ScriptableObjects with a progress store and step validation. | foundation | linked |

## Modules / Gameplay

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Gameplay/Achievements` | Achievement progress tracking for one player profile over a catalog of immutable definitions. | foundation | - |
| `Modules/Gameplay/Equipment` | Slot-based equipment for one actor with compatible slots, atomic equip and replacement. | foundation | - |
| `Modules/Gameplay/Inventory` | Fixed-slot inventory with immutable item definitions, stacking and moves between slots. | foundation | - |
| `Modules/Gameplay/Progression` | Independent XP tracks for levels, ranks, season passes and similar bounded progression. | foundation | - |
| `Modules/Gameplay/Quests` | Quest service with sequential steps, objectives and an editor quest graph. | foundation | - |
| `Modules/Gameplay/Rewards` | Delivers typed reward bundles to separate stores that can fail independently, with a preflight check. | foundation | - |
| `Modules/Gameplay/Stats` | Numeric character stats with fixed definitions, cached values and source-owned modifiers. | foundation | - |
| `Modules/Gameplay/Wallet` | Currency wallet with balances, keyed and unkeyed add and spend, and restore events. | foundation | - |

## Modules / Interaction

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Interaction/Collectible` | World pickup with optional idle and shrink animations; the game owns acceptance and rewards. | foundation | - |
| `Modules/Interaction/ConditionLock` | Sticky gameplay lock driven by a Conditions rule. | conditions, foundation | - |
| `Modules/Interaction/Conditions` | Reusable game requirements evaluated by typed, project-owned evaluators. | foundation | - |
| `Modules/Interaction/Handling` | Carry, push and pull physics objects with explicit ownership of the held object. | foundation | - |
| `Modules/Interaction/Interactable` | Interactable targets with focus detection, instant and hold interactions. | foundation | - |
| `Modules/Interaction/Switches` | Levers, pressure plates, physics buttons and doors with animated handles. | foundation | - |

## Modules / Movement

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Movement/Dash` | Constant-speed dash bursts in any world direction with cooldown. | foundation | - |
| `Modules/Movement/FirstPersonCharacter` | First-person controller for an upright dynamic Rigidbody. | foundation | - |
| `Modules/Movement/Platforms` | Platform family: moving, falling and disappearing platforms, elevators, conveyors, jump pads and force zones. | foundation | - |
| `Modules/Movement/ResponsiveJump` | Jump with coyote time, a buffered jump request and early-release height control. | foundation | - |
| `Modules/Movement/Stamina` | Stamina resource per actor with spending and recovery. | foundation | - |
| `Modules/Movement/TopDownCharacter` | Rigidbody movement on the XZ plane with independent horizontal aiming. | foundation | - |
| `Modules/Movement/Traversal` | Traversal family: ladders, ledge grab and mantle, rope swing, wall jump, zipline and grappling hook. | foundation | - |

## Modules / Presentation

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Presentation/Haptics` | Semantic haptic presets and custom vibrations mapped from game events. |  | linked |
| `Modules/Presentation/Menus` | Main and settings menu binding for authored UI with persisted settings rows. | foundation | - |
| `Modules/Presentation/Notifications` | Toast notification center with a bounded queue, updates and dismissal, using unscaled time. | foundation | linked |
| `Modules/Presentation/ScreenNavigation` | Screen stack navigation over IScreen views with owned show and hide transitions. | foundation | linked |

## Modules / Strategy

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Strategy/BuildingPlacement` | Grid-snapped building placement with surface and obstacle checks, slope limits and previews. | foundation | - |
| `Modules/Strategy/MapCamera` | Strategy map camera with pan, zoom and bounds. | foundation | - |

## Modules / Utils

| Folder | Does | Requires | Status |
|--------|------|----------|--------|
| `Modules/Utils/Csv` | Dependency-free CSV reader with immutable records and culture-invariant type conversion. |  | linked |

## Not in the catalog table

- `Foundation` also holds Pause, Timers and Spatial helpers (`RD.Pause`, `RD.Timers`, `RD.Foundation.Spatial`).
- `Modules/Framework/Localization` has a demo-only `CsvLocalizationProvider` reading `locale;key;value`; it does not read `Assets/_Project/Content/GameData/Localization/Strings.csv`.
- No tween module exists.
