# Decisions

The decisions that shape Locali, each with what was decided, why, and what was turned down, and the questions still
open. A decision is Accepted until Locali carries it out and Implemented once it does. A change that would reverse a
settled decision goes to the maintainer first.

## Settled

### D1. One vocabulary: localization

*Implemented*

- **Decided:** Locali and Forma use one family of words for the concept: localization, localizer, localize and
  locale. "Translation" isn't used, even to explain. An entry is a key with its text; a text is what a key maps to;
  a string is what a locale serves its caller; a key is written in source text, the language `SourceLanguage` names,
  which is English only by default. The rule holds in every language Locali ships text in. A rename of identifiers is
  laid out first as a list of current and proposed names, for the maintainer to approve before anything changes.
- **Why:** two vocabularies for one concept make a reader wonder whether they differ, and the second one arrived one
  plausible name at a time.
- **Turned down:** the Translator, Translation and Translate family beside `IStringLocale`.

### D2. "Callsite" is one word

*Implemented*

- **Decided:** the place where code looks a string up is a callsite, in prose and in identifiers alike:
  `ICallsiteRuleChecker`, `CallsiteContext`, a `callsites` parameter, and files named to match.
- **Why:** one spelling of the concept everywhere in this codebase, which the maintainer chose.
- **Turned down:** "call site", "call-site" and .NET's own `CallSite` spelling.

### D3. A reserved key is `$` and one lowercase word

*Implemented*

- **Decided:** a key is reserved when it's `$` followed by one lowercase ASCII word and nothing else, as
  `$localization`, `$shared` or a misspelled `$shraed`. A key starting with `$$` is escaped, checked first: the
  runtime drops one `$` and reads the rest as text. Every other key starting with `$` is ordinary source text: `$`,
  `$ per month`, `$5 off`, `$USD`, `$camelCase`, `$_private` and `$tools.x`.
- **Why:** an amount, a currency code or camelCase text never needs escaping. The rule mirrors the braces', where `{{`
  keeps a brace and brace text holding a space is prose.
- **Turned down:** reserving the whole `$` prefix, identifier-shaped names or dotted names.

### D4. Locali reads every language the runtime serves

*Accepted: C#, Visual Basic and Razor are read; F# isn't yet*

- **Decided:** Locali reads C#, Visual Basic and F#. A change to how a project loads, how callsites are found or which
  files a run reads leaves room for another language. A text may say which languages Locali reads today, and never
  presents that as its scope.
- **Why:** `Forma.Framework.Localization` serves any .NET language, and each language's compiler ships with the SDK:
  Visual Basic's beside C#'s in its Roslyn folder, and `FSharp.Compiler.Service` in its FSharp folder. Running on the
  SDK's own compiler, as [Roslyn Is The SDK's Compiler](../README.md#roslyn-is-the-sdks-compiler) sets out, holds for
  each.
- **Turned down:** treating a project in another language than C# as out of scope.

### D5. Locali checks the source it's given

*Implemented*

- **Decided:** Locali reports an error only where the runtime will certainly fail, and lists in the run's report each
  lookup it couldn't check, with why. A compiled library counts only through what it ships, its `.locali-hints.json`,
  as external annotations and `.d.ts` files count for other linters, and a library that ships none stays silent. The
  one read of compiled code is a getter that a lookup in the linted source reads. What only a run can decide is the
  runtime's to report, through `LocalizationOptions.Diagnostics`.
- **Why:** the linter runs in build gates, where a false positive is the worst defect it can have, and a check reaching
  into third-party assemblies would guess. A hint written by hand is welcome, provided no hint can cause a wrong report
  and a library's run and its consumers' runs agree.
- **Turned down:** an IL reader for compiled helpers that take a key without a hint; generating hints in
  `Forma.Framework.Localization`'s build; warning of what couldn't be checked, which LOC0208, LOC0214 and LOC0215 did
  until `1.0.0-preview.23` moved them into the report's unchecked lookups.

### D6. Locali follows a lookup itself, and never asks code to adapt

*Implemented*

- **Decided:** Locali follows a lookup's receiver back to where the runtime decides its type, and a key a parameter
  takes to each call that writes it. It never asks a codebase to change for it: no annotation and no signature change.
  What analysis can't read is a hint, kept outside the code, in `.locali.json` or in a library's `.locali-hints.json`,
  and every restored package's hints are read without being asked for. A path the flow can't follow leaves its lookup
  unchecked, never guessed. Each change keeps Forma's coverage and adds no false positive there.
- **Why:** Forma isn't the only codebase that uses its runtime, and others write other patterns. An attribute added for
  the linter alone patches one pattern at a time and makes the linter intrusive.
- **Turned down:** `[LocaleSource]` and `[LocaleKey]`, no longer read since `1.0.0-preview.20` and `1.0.0-preview.21`;
  `[LocaleSource]` on parameters; a second hint format in files of their own, with a `locali/` folder; an application
  opting into each package's hints.

### D7. Each repository is responsible for itself

*Implemented*

- **Decided:** Locali lints the sibling Forma alone, as its own check of the runtime it depends on. It never tracks a
  consumer's pin, asks a consumer to upgrade, or lints a consumer's code. It reaches a consumer only as
  [Requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.17/docs/requests.md) sets out: to ask a
  known consumer how it uses what a change touches, to give it a candidate to test, and to answer its request with the
  release that carries it.
- **Why:** a consumer decides when it takes a release, and tests a candidate in its own sessions.
- **Turned down:** tracking consumers' pins, and linting consumers before each release.

### D8. The package is `formaui-net.Locali`

*Implemented*

- **Decided:** the tool ships on nuget.org as `formaui-net.Locali`: the prefix `formaui-net.` that every package of
  the Forma family shares, then the project's name without `Forma.`. Its command is `locali`.
- **Why:** one prefix, reserved on nuget.org, for every package of the family.
- **Turned down:** `FormaUI.NET-Locali`, Locali's id until 2026-10-07; `FormaUI.Net.Locali`; and a bare `FormaUI.`
  prefix, which nuget.org wouldn't reserve.

### D9. The published contact is `eyal@formaui.net`

*Implemented*

- **Decided:** a copyright line, the notice file, the package's metadata and any other published contact name
  `Eyal Alon <eyal@formaui.net>`.
- **Why:** Locali is published under the formaui.net domain.
- **Turned down:** the `2site.net` addresses of the retired Locali Community License, which stay stale wherever they're
  found.

### D10. A release tag is `v` and the version

*Implemented*

- **Decided:** a release tag is `v` followed by the version, as `v1.0.0-preview.11`, Locali's first such tag. The
  tags up to `1.0.0-preview.10` are the bare version, and stay as they are.
- **Why:** Dev Workflows' [releases](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.17/docs/releases.md)
  name a tag so, and a release tag never moves.
- **Turned down:** bare-version tags, the rule until `1.0.0-preview.10`, and renaming the bare tags.

### D11. Forma's runtime at a pinned commit

*Implemented*

- **Decided:** CI builds Locali and lints Forma at the Forma commit `forma-commit.txt` names, and a Locali commit of
  its own, `build: take Forma <commit>`, moves it, as a release is taken. Each scheduled run also builds `dev` against
  the tip of Forma's `dev`, in a light job outside the gate, which files a nightly issue where it fails. On the
  machine, the gates build against the sibling checkout as it stands.
- **Why:** a check fails only for a bug or a change. Built against Forma's tip, a change there failed Locali's checks
  with no change of Locali's, and a release's full gate could pass or fail by when it ran.
- **Turned down:** building CI against the tip of Forma's `dev`.

## Open

No decision is open.
