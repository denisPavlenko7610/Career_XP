# Simulation

Clock, command order and formulas for stage A. Numbers are initial design values from
[Career_XP_GDD.md](Career_XP_GDD.md) sections 03, 06 and 07; the GDD wins on any difference. Backlog task: A01.06.

## Clock

- One shared game clock counts whole minutes. Start: day 1, 08:00. A day has 24 hours, a month has a fixed number of days
  defined in the GDD when the bank is built (A10).
- Needs, work and study all read this clock. Nothing runs while the game is closed.
- Business income does not use this clock. It drips once per real second while the game is open; the menu, an ad and a
  suspended app pause it. `BusinessIncomeTicker` in Presentation measures the time and passes milliseconds to
  `BusinessIncomeCommandHandler`. `BusinessIncomeState` keeps the exact remainder, so frame rate and saves do not change the
  total. The journal gets one income and one expense entry per 5 minutes of accrual; the save is written once per minute.
- An action that takes game time first fills a progress bar for `1.5 + 1.5 * sqrt(game hours)` real seconds (GDD section 02).
  `ActivityRunner` in Presentation owns that wait; the command runs when the bar is full. Gameplay and Application never
  read real time, so the clock jumps by the whole duration at that moment. Purchases, transfers and promotions have no bar.
- An unfinished bar is not saved. A new, loaded or cleared session cancels it without any cost.
- Durations are never negative. A command that would advance time by less than zero is rejected.
- Long commands advance through the next hour, day, month boundary or saved rent due minute in chronological order.
  Each boundary is processed once; bank interest is credited when each month closes, rent is charged at its saved due
  minute, then owned property and active transport maintenance is charged at month close. The command result is applied
  at the end of elapsed time.

## Command order

Every player action is a command handled by Application in this order:

1. Check requirements (rank, items, courses, needs, money). On failure return a refusal and change nothing.
2. Reserve the cost.
3. Advance time in slices and process periodic boundary events as they are reached, including interest at month close,
   scheduled rent payments and monthly property/transport maintenance.
4. Apply the result (XP, money, needs, items).
5. Process any remaining overdue obligations (rent and periodic costs).
6. Save.

A failure at any step leaves no partial purchase: the reserved cost is released and the state is unchanged. A repeated
command with the same id is applied once.

## State ownership

| State | Owner | Changed by |
|-------|-------|------------|
| Clock, character, wallet, bank, housing, items, courses, businesses, corporation | `Gameplay`, held by the session in `Application` | Command handlers only |
| Catalogs (actions, careers, items) | Built by Infrastructure, immutable in runtime | Never at runtime |
| View models | `Presentation` | Read-only projections of session state |
| Save data | `Infrastructure` | Written after each successful command |

UI never changes Gameplay state. It sends commands and renders query results.

## Errors

- Expected failures (not enough money, requirement missing, cooldown, blocked by needs) are returned as a result with a
  reason code that Presentation maps to a localized message. They are not exceptions.
- Exceptions mean a bug or a broken environment. Guard clauses use `ArgumentNullException` or `ArgumentOutOfRangeException`.
  Catalog errors stop the build or startup with the id and field name (A02.05).
- Save and load failures surface through a port as a result; a damaged save falls back to the backup slot.

## Formulas (first iteration)

| Rule | Value |
|------|-------|
| Pay | base pay x equipment modifier (1.0 at PC rating 10, linear to 1.5 at 120; clamped outside) x skill modifier (1.0 to 1.3) x state efficiency (0.5 to 1.0) |
| Total multiplier cap | 2.0, applied in one function |
| Rounding | money to whole cents, XP to whole numbers |
| Satiety | falls 3 points per game hour, fractional remainder carried |
| Heavy work blocked | satiety below 20 or energy below 15 |
| Bank interest | once per game month, 0.5 percent of the minimum monthly balance, up to $1,000 per month |
| PC, property and transport resale | 40 percent of the original price; property and transport rates are configured per catalog row |
| Tournament | 5 questions, pass at 4 of 5, reward once per 7 game days |

## Corporation capital

- Required capital is $1,000,000 (`100,000,000` cents), calculated as the player's current wallet balance plus bank deposit balance.
- Count only liquid funds; business purchase prices and upgrades, property, transport, unreceived income and borrowing do not count.
- Opening requires at least three distinct businesses owned by the player and capital at or above the threshold. Exactly three businesses and exactly $1,000,000 qualify.
- Opening is instantaneous, does not advance the game clock or spend capital, and records the corporation milestone once. The result is saved; repeat attempts cannot award it again.

## Never locked out

- Free sleep and a minimal free meal (+15 satiety per 60 minutes) are always available.
- Unpaid rent moves the player to basic housing; unaffordable maintenance is skipped for that month without debt or a
  repeated attempt. Neither can create a negative wallet balance.
- Buying and selling must not create money, and repeated transfers must not repeat interest.

## Randomness

One seeded generator, state saved in the save file, so a run with the same seed and the same commands gives the same result.
No call to `UnityEngine.Random` or system time in Gameplay and Application.

## Tests

- EditMode tests cover every handler: normal path, refusal, boundary values, repeated command, day and month boundaries,
  and rent due dates.
- `ArchitectureTests` keep Gameplay and Application free of engine and SDK types.
- The balance probe (A15) runs accelerated strategies and reports time to each GDD section 07 checkpoint; mark long runs `Explicit`.

## Commands

Run from the project folder with the Unity Editor closed. `Tools/Invoke-Check.ps1` wraps `unity test` and `unity build`,
writes the Editor log to `Logs/` and the test report to `TestResults/`, and returns the Unity exit code (non-zero on any
failure; `6` when the project is already open in an Editor).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Invoke-Check.ps1 -Task EditMode
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Invoke-Check.ps1 -Task PlayMode
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Invoke-Check.ps1 -Task Build -Target WebGL
```

Build targets are `StandaloneWindows64`, `Android` and `WebGL`; `-Output` overrides the default under `Builds/`.
The build runs `CareerXP.Editor.Build.BuildCommand.Build`, which first validates GameData (the C# catalog and JSON checks
plus `Tools/validate_gamedata.py` when `python` is on the path; the report goes to `Logs/ContentValidation.txt`), then syncs and builds the Addressables content for the
requested target, builds the enabled Build Settings scenes and exits with a code (`unity build` reports any failed build as its own non-zero code, `6`; the table is the Editor code in `BuildErrors.txt`):

| Code | Meaning |
|------|---------|
| 0 | Success |
| 1 | Player build failed |
| 2 | Missing or invalid `-buildTarget` or `-buildOutput` |
| 3 | Active build target differs from the requested one (the CLI passes `-buildTarget`, so this means a bad launch) |
| 4 | No enabled scenes in Build Settings |
| 5 | Addressables content build failed |
| 10 | GameData validation failed; every issue is listed with its file and line in `Logs/BuildErrors.txt` and `Logs/ContentValidation.txt` |

If a batchmode run exits with code 1 and `Logs/Editor.log` shows `NU1105` restore errors for `*.gen.csproj`, delete
`Library/MSBuild` and `Main.EntryPoint.csproj` (both generated) and run again.

On any failure the reason is written to `Logs/BuildErrors.txt`. `Logs/`, `TestResults/` and `Builds/` are ignored by Git.
