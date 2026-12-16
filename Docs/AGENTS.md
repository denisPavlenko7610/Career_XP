# AGENTS.md: Docs

- [Career_XP_GDD.md](Career_XP_GDD.md) is the product source of truth. Change it before changing behavior in code.
- [Tasks.md](Tasks.md) is the task list derived from the GDD.
  Keep the two in step: a changed mechanic updates the GDD, then the affected backlog tasks.
- [ARCHITECTURE.md](ARCHITECTURE.md) holds the layers, assembly rules and composition.
- [UNITYTEMPLATES_CATALOG.md](UNITYTEMPLATES_CATALOG.md) indexes every UnityTemplates module; check it before writing reusable code.
  [UNITYTEMPLATES_AUDIT.md](UNITYTEMPLATES_AUDIT.md) holds the reuse, adapt or omit decision per module.
- [ASSET_REGISTRY.md](ASSET_REGISTRY.md) lists every third-party asset with its source and license. Add a row before committing one.
- [UI_TOOLKIT_CHECK.md](UI_TOOLKIT_CHECK.md) records the UI Toolkit probe screen and its platform findings (A01.07).
- [CODING_GUIDELINES.md](CODING_GUIDELINES.md) holds the naming, class, async and lifetime rules.
- [SIMULATION.md](SIMULATION.md) holds the clock, command order, state ownership, errors and formulas.
- `Tools/Invoke-Check.ps1` runs the EditMode, PlayMode and build checks; see the Commands section of SIMULATION.md.
- [PROJECT_STRUCTURE.md](PROJECT_STRUCTURE.md) lists the folders. [UNITYTEMPLATES_AUDIT.md](UNITYTEMPLATES_AUDIT.md) records the module decisions.
- Write new documents in English, in Markdown, and keep each one focused on a single topic.
- Planned companions named in the GDD (section 12) and the backlog (A00, A01): `REFERENCE.md` (what is confirmed about
  the reference game and what is a hypothesis), `PROJECT_STRUCTURE.md`, `SIMULATION.md` (clock, command order and
  formulas) and, for stage D, `ERAS.md` and `CONTENT_PIPELINE.md`. Create each when its backlog task starts and update it
  together with the GDD.
- Record every deliberate departure from the GDD in the GDD itself, next to the affected mechanic.
- After completing a task, mark it as done in the backlog or tasks list.
- Get GameData from `Assets/_Project/Content/GameData` (CSV addressed through Addressables, group `GameData`).
- First, get the assets from this project. If you don't find what you're looking for, then try downloading a free asset with a compatible license.
