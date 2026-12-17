# AGENTS.md: Application

Assembly `CareerXP.Application`. Pure C# use cases. References only Gameplay.

## Folders

| Folder | Holds |
|--------|-------|
| `Sessions` | Session lifetime: new game, load, save, reset |
| `Commands` | State-changing use cases (work, study, eat, rest, buy, bank, promote) and their results |
| `Queries` | Read models for the UI: card lists, availability, lock reasons |
| `Simulation` | Orchestration of clock advance and period processing |
| `Ports` | Interfaces implemented by Infrastructure |

## Rules

- A command validates requirements, reserves the cost, advances time, applies the result, processes overdue
  obligations and then asks the save port to persist. A failed command changes nothing.
- Commands are idempotent against double submission. A one-time reward is recorded as completed and never granted twice.
- Return a result object with a machine-readable reason (for example `NotEnoughMoney`, `RequirementNotMet`), not an
  exception. The UI maps the reason to a localized message.
- Ports: save store, content catalog, localization, advertising, purchases, analytics, platform. Declare them here and
  implement them in Infrastructure. A port may report `Unavailable` without breaking the game.
- Queries never mutate state.
- No Unity types, no `RD.DependencyInjection` attributes, no async calls to external systems without a timeout owned by the caller.
