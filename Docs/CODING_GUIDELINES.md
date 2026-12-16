# Coding standards

[AGENTS.md](../AGENTS.md) is the short version. This page adds the patterns.

## Language and format

- English everywhere except localization data.
- Tabs, tab width 4 (`.editorconfig`). Explicit local types, no `var`. Blank lines between members, between statement
  groups, after a closing brace of a block and before `return`.
- No code comments or XML documentation. Names carry the meaning; behavior that is not obvious goes into the docs.

## Naming

- Types `PascalCase`; interfaces `IThing`; private fields `_camelCase`; constants `PascalCase`.
- Async methods end in `Async` and return `Awaitable` or `Awaitable<T>`.
- Booleans read as facts: `IsUnlocked`, `CanAfford`, `HasCompleted`.
- One public type per file, named after the type. Partial classes are named `Type.Aspect.cs`.
- Namespaces: `CareerXP` for Gameplay and Application; `CareerXP.Infrastructure.*`, `CareerXP.Presentation.*` and
  `CareerXP.Bootstrap` per layer.
- Content ids are lowercase `snake_case` segments and never change after release. From stage D they carry an era
  prefix and a dot, for example `modern.prof.programmer` or `stone_age.tool.flint_knife`.

## Classes

- Prefer small classes with one reason to change. Constructor injection for services; method injection only for
  MonoBehaviours that Unity creates.
- Validate constructor arguments with `ArgumentNullException` for services that tests or scopes construct.
- No interface for a single implementation unless a test double or a platform switch needs it, except Application
  ports.
- Gameplay types are immutable where possible. State changes go through commands and return a result, not an exception.

## Determinism

- Time and randomness come from injected `IGameClock` and `IRandom`-style abstractions. Never call `DateTime.Now`,
  `UnityEngine.Random` or `Time.time` in Gameplay or Application.
- Do not use static mutable state.

## Async

- Use `Awaitable`. Cancel with a `CancellationToken` owned by whoever starts the work.
- A fire-and-forget call is allowed only if the method catches and logs its own exceptions.
- Every wait on an external system (ads, purchases, Web storage) has a timeout.

## Money and numbers

- Money is an integer count of cents. Round money to cents and XP to whole numbers in one shared place.
- Apply the multiplier cap from the GDD (total 2.0) in one function, not at each call site.
