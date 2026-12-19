# AGENTS.md: Content

Data and balance. Code reads it through immutable typed catalogs built in Infrastructure.

## Folders

| Folder | Holds |
|--------|-------|
| `GameData/Definitions` | Nested structures as JSON (decision A02.04): PC presets, requirement trees; later events and business models |
| `Catalogs` | Flat CSV tables: actions, careers, jobs, items, equipment, courses, businesses |
| `Balance` | Prices, XP thresholds, income curves, growth targets |
| `Editions` | Per-platform or per-edition overrides (for example Windows Premium) |

`GameData` holds the CSV and JSON data (catalogs, definitions, balance, eras, localization, settings;
`validate_gamedata.py` checks it). The Editor menu `Career XP/Content/Sync GameData Addressables` puts every CSV and JSON
in the Addressables group `GameData` with the address equal to its path inside `GameData`, for example
`Catalogs/Classic/Actions.csv` or `Definitions/Classic/PcPresets.json`. Run it after adding or removing a data file.
Addressables settings live in `Settings/Addressables`.

## Catalog fields

| Catalog | Key fields |
|---------|------------|
| Actions | id, durationMinutes, costMinor, rewardMinor, requirements, effects, cooldown |
| Careers / Jobs | id, professionId, rank, xpRequired, pay, skillRequirements |
| Items / Equipment | id, slot, tier, priceMinor, stats, unlockRequirements |
| Courses | id, costMinor, duration, rewards, prerequisites |
| Businesses | id, setupCost, upkeep, incomeModel, requirements |

## Rules

- Ids are stable lowercase `snake_case` and independent of display names. Never reuse a released id. From stage D they
  carry an era prefix, for example `modern.prof.programmer`.
- Stage D only: era packs live in `Eras/<era_id>/` with a manifest, careers, actions, items and events, and are validated
  for references, prerequisite cycles, localization and a reachable path to every main goal (GDD section 23). Loading a
  pack must not change Classic behavior.
- Prices are integer minor units (cents). Display names and descriptions are localization keys, not text.
- CSV for flat tables, JSON or ScriptableObject for nested ones. Do not build a generic DSL when a plain handler is
  simpler.
- The Editor validator checks unique ids, resolvable references, value ranges and reachability of progression.
- Stage A content targets: 10 ranks, 21 side jobs, 9 businesses, 10 vehicles, 10 housing levels, 4 education levels, 10+
  courses, 30+ tournament questions, 6 PC slots.
- Tournament questions are original, safe, fictional IT quizzes with no real attack instructions.
- All balance numbers are initial values. Change them in batches and re-check GDD section 07 milestones.
