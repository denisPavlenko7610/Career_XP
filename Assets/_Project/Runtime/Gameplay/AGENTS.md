# AGENTS.md: Gameplay

Assembly `CareerXP.Gameplay`. Pure C# rules and state, no `UnityEngine`.

## Folders

| Folder | Holds |
|--------|-------|
| `Characters` | Character state: money, XP, karma, satiety, energy, legal reputation status |
| `Time` | Game clock in whole minutes, day and month boundaries |
| `Actions` | Action definitions: duration, requirements, effects, cooldown |
| `Careers` | 10 ranks, jobs (21 side jobs in stage A), promotion rules, tournaments |
| `Economy` | Wallet in cents, income formula, XP and reward calculation, bank |
| `Inventory` | Owned PC parts, software, courses, items |
| `Equipment` | PC slots (CPU, GPU, RAM, SSD, monitor, internet) and PC rating |
| `Education` | Courses and the 4 education levels |
| `Business` | 9 businesses, corporation, passive income, upkeep |
| `Simulation` | Time advance, need decay, period processing |
| `World` | Classic living world: year, news, topic demand, vacancies, choices; a pure function of the game seed and clock |

Stage B adds `Skills`, `Projects` and `Events`; stage D extends `World` and adds `Eras`, `Technology` and `Legacy`. Do not create
them before their stage starts.

## Rules

- Never reference Unity, `RD.DependencyInjection`, UI, save formats, SDKs or ads. `noEngineReferences` enforces the first.
- Time and randomness are injected. No static mutable state, no `DateTime.Now`.
- Income = base pay × equipment modifier (1.0 to 1.5) × skill modifier (1.0 to 1.3) × condition efficiency (0.5 to 1.0),
  with the total multiplier capped at 2.0. Compute it in one place.
- Satiety drops 3 points per game hour with the fractional remainder carried over. Heavy work is blocked below 20
  satiety or 15 energy; free rest and free food stay available.
- Legal status by karma: Offender (below -30), Unreliable (-30 to -1), Citizen (0 to 29), Reliable (30 to 69),
  Exemplary (70 to 100).
- Selling PC parts returns 40 percent of the price. Property and vehicle resale must not create arbitrage.
- Every rule gets an EditMode test: day and month boundaries, repeated commands, deposits, purchases, determinism.
