# AGENTS.md: Tests

| Folder | Assembly | Content |
|--------|----------|---------|
| `EditMode` | `CareerXP.EditModeTests` | Pure C# rules, command handlers with fakes, saves, migrations, architecture rules |
| `PlayMode` | `CareerXP.PlayModeTests` | Navigation, responsive layout, pause, restart, reward duplication, mouse and touch input |

## Rules

- Write rules in Gameplay and Application so that EditMode tests cover them without Unity scenes.
- Required EditMode coverage: action effects, day and month boundaries, repeated commands, deposits and interest,
  purchases, saves and migrations, deterministic seed.
- Add architecture tests: Gameplay and Application reference no Unity, `RD.DependencyInjection` or SDK types, and runtime code makes no
  scene-wide object lookups.
- Balance probe: an accelerated run of several strategies that reports time to each GDD section 07 milestone, income, the
  number of actions and dead ends. Mark long probes `Explicit`.
- Test names and assertion messages are in English. Name tests `Subject_Condition_Result`.
- Never share mutable static state between tests.
