# Reference Notes

What is known about the reference game and what is the project's own design. Source for all rows is
[Career_XP_GDD.md](Career_XP_GDD.md) section 01, section 11 and section 16. Backlog tasks: A00.01 to A00.04.

Reference (high-probability match): the archived Android game "Simulator Computer Specialist Full" (RinOS). It was not
run: no legal working copy was available (see A00.02). Nothing from it is copied: no APK, source, text, art, name or
exact layout.

## Status labels

- Confirmed: stated by an archive description, a forum post or the user's screenshot.
- Assumption: inferred from icons or comments, to be re-checked against a legal copy.
- Unknown: not available. The project sets its own value and does not present it as original.

## A00.01 Reference inventory

| Feature (GDD section 01) | Status | Source |
|--------------------------|--------|--------|
| Character card with money, IT XP, legal reputation, hunger, fatigue | Confirmed | User screenshot (GDD figure 1) |
| Six tabs | Confirmed (count) | User screenshot |
| Tab names and contents | Assumption | Icons only, GDD section 11 |
| 10 career ranks | Confirmed | 4PDA archive description |
| 21 side jobs | Confirmed | 4PDA archive description |
| 9 businesses | Confirmed | 4PDA archive description |
| 10 cars | Confirmed | 4PDA archive description |
| 10 housing types | Confirmed | 4PDA archive description |
| 4 education types | Confirmed | 4PDA archive description |
| Courses, PC upgrades, tournament | Confirmed | 4PDA, droidoff descriptions |
| Bank | Confirmed | 4PDA discussion (st=120) |
| Corporation | Confirmed | 4PDA discussion (st=120) |
| Legal reputation | Confirmed | 4PDA discussion (st=100) |
| Monotonous late game | Confirmed (player opinion) | 4PDA discussion (st=120) |
| Names of all items, prices, formulas, intervals, start values | Unknown | None |
| Time model | Unknown | None |

Per-tab matrix:

The screenshot is described in GDD figure 1 and A00.01: it confirms a character card with money, IT XP, legal reputation,
hunger and fatigue, plus six tabs. The screenshot itself is not embedded here, and no legal reference copy was available
(A00.02). The order and scopes below follow the project's proposed IA in GDD section 11; they are not confirmed original
tab names or mappings. No original per-tab actions are confirmed.

| Proposed order | Project tab (assumed name) | Proposed content | Confirmed from reference | Unknown |
|----------------|---------------------------|-----------------|--------------------------|---------|
| 1 | Profile | XP, rank, karma, money, satiety, energy, quick actions | Character-card fields listed above; tab assignment is unconfirmed | Original name, icon, position and available actions |
| 2 | Finance | Bank, balance, property, business | Six-tab count only; no mapping to this tab | Original name, icon, position, content and available actions |
| 3 | Computer | Components, internet, specs | Six-tab count only; no mapping to this tab | Original name, icon, position, content and available actions |
| 4 | Programs | Software, tools, licenses | Six-tab count only; no mapping to this tab | Original name, icon, position, content and available actions |
| 5 | Study / work | Courses, education, career, side jobs, tournaments | Six-tab count only; no mapping to this tab | Original name, icon, position, content and available actions |
| 6 | Rest / life | Food, rest, entertainment, housing, transport | Six-tab count only; no mapping to this tab | Original name, icon, position, content and available actions |

The four user-supplied screenshots (2026-12-17) additionally confirm a compact icon strip, repeated dark section headers,
light data rows, and colored need meters as visual patterns. They do not confirm exact colors, measurements, route names,
icon mappings, or the complete content of each route. Career XP borrows only this information hierarchy and uses original
icons, copy, colors, and responsive layout.

## A00.02 Availability check

Result: blocked. No legal working copy of the reference was available on 2026-12-16, and installing a third-party APK
is out of scope. There are no observations to tabulate. Re-open this task if a legal copy appears; record transitions,
requirements and action results in a table here.

## A00.03 Deliberate differences

| Area | Project design | Reason | GDD |
|------|----------------|--------|-----|
| Currency | Dollars stored as integer cents, start $20 | Exact arithmetic, no float drift; original currency unknown | 03 |
| Hunger | Shown as "Satiety", 100 is good, 80 at start, 3 points per game hour | One direction for all bars; original scale unknown | 03 |
| Fatigue | Shown as "Energy", 100 is good, 85 at start | Same reason | 03 |
| Time | Whole game minutes, a day is 24 hours, start day 1 08:00, every action advances the clock after a progress bar of a few real seconds | The usual loop of career simulators; the rules stay deterministic and testable; original model unknown | 02, 03 |
| Legal reputation | Karma -100..100 with five named statuses | Own thresholds, observed only as a concept | 03 |
| Ranks, jobs, prices, XP | Own content and numbers | Original values unknown; avoids copying | 04 to 07 |
| Dead ends | Free sleep, free minimal food, unpaid rent moves to basic housing | Player can never be locked out | 07 |
| Interest | Once per game month, 0.5 percent of the minimum balance, capped | Prevents transfer exploits | 06 |

Any new difference found while checking the reference is added here with its reason and GDD section.

## A00.04 Classic completeness matrix

| Feature | Count / scope | Epic | Verification |
|---------|---------------|------|--------------|
| Career ranks | 10 | A07 | Catalog validator, progression test (A07.08) |
| Side jobs | 21 (levels 1-3, 4-6, 7-10) | A07 | Catalog count test, validator |
| Businesses | 9, plus corporation | A14 | Catalog test, late-game check (A14.08) |
| Cars | 10 | A13 | Catalog count test, sale arbitrage test |
| Housing | 10 | A13 | Catalog count test, rent downgrade test |
| Education | 4 types | A09 | Catalog test, career link test (A09.07) |
| Courses | 10 | A09 | Catalog test, completion idempotence test |
| Bank | Wallet, deposit, monthly interest | A10 | Period tests (A10.07) |
| PC | 6 slots, presets, rating | A08 | Rating and buy/sell tests, no money creation |
| Software | 5 categories | A08 | Catalog test, unlock test |
| Tournament | 3 difficulties, 30 or more questions, 4/5 pass, 7-day cooldown | A12 | Generator, cooldown and save tests |
| Food and rest | 8 dishes, 6 rest options, entertainment | A11 | Needs check (A11.07) |
| Six tabs | Profile, Finance, Computer, Programs, Study/work, Rest/life | A06 | Vertical slice on Android, Web, Windows |
| Save and load | Atomic, backup, migrations | A05 | Save/load and migration tests |

Counts are taken from GDD sections 04 to 06 and 15. Balance gate: A15.
