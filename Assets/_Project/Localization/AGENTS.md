# AGENTS.md: Localization

Locales EN, UK and RU through Unity Localization and `RD.Localization`.

| Folder | Holds |
|--------|-------|
| `Locales` | Locale assets |
| `Tables` | Generated string tables |

- The source is a single table with the columns `key, en, uk, ru`. Edit the source and regenerate; never hand-edit
  generated tables.
- No UI string lives in logic or in a view. Content references text by key.
- Keys are stable and grouped by screen or catalog. Use formatted arguments, not concatenation.
- Keep original wording for all content: no text from the reference game.
- Check that every key exists in all three languages before a build.
