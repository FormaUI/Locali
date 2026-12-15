# Decisions

The decisions that shape Locali, and the questions still open. Each entry says what was decided, why, and what was
turned down. An entry from D14 on also says who decided it and when, and carries the maintainer's review once there is
one. A decision is Accepted until Locali carries it out and Implemented once it does. A decision that changes is
superseded, never rewritten: its entry stays, marked Superseded and linked to the entry that replaces it, which says
why the earlier one no longer holds. A change that would reverse a settled decision goes to the maintainer first.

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
  [Requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.27/docs/requests.md) sets out: to ask a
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
- **Why:** Dev-Workflows' [releases](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.27/docs/releases.md)
  name a tag so, and a release tag never moves.
- **Turned down:** bare-version tags, the rule until `1.0.0-preview.10`, and renaming the bare tags.

### D11. Forma's runtime at a pinned commit

*Implemented*

- **Decided:** CI builds Locali and lints Forma at the Forma commit `forma-commit.txt` names, and a Locali commit of
  its own, `build: take Forma <commit>`, moves it, as a release is taken. Each scheduled run also builds `dev` against
  the tip of Forma's `dev`, in a light job outside the gate, whose failure the CI watcher reports. On the
  machine, the gates build against the sibling checkout as it stands. A release is built against a published Forma
  release instead, as [D12](#d12-one-reader-of-the-format-at-a-forma-release-locali-names) decides.
- **Why:** a check fails only for a bug or a change. Built against Forma's tip, a change there failed Locali's checks
  with no change of Locali's, and a release's full gate could pass or fail by when it ran.
- **Turned down:** building CI against the tip of Forma's `dev`.

### D12. One reader of the format, at a Forma release Locali names

*Accepted*

- **Decided:** Forma reads the format, and Locali lints what it reads.
  - **One parser.** `Forma.Framework.Localization` adds `ILocaleFileInspector` beside an unchanged
    `ILocaleFileFormat`, and a backend implements both through one parser. An inspection keeps the file as written:
    its sections, empty ones included, its entries in order, duplicates included, each value's kind, and their
    positions. It reports each problem it can recover from under an open, stable identifier, says whether the read
    completed and whether the runtime accepts the file, and carries the runtime's `LocaleFile` when it does. The
    runtime's own read pays nothing for inspection, as paired measurements show, and Forma's parity tests hold that
    the two agree on whether a file loads.
  - **Locali's side.** Locali maps each identifier to a LOC code and its severity, and reports one it doesn't know
    as the runtime refusing the file. Every rule reads a file through that one parser, the file rules through the
    inspector and the project rules through the runtime's read, and its own JSON reader goes. Until then, that reader
    holds to what the runtime refuses.
  - **The project's backend.** The engine references `Forma.Framework.Localization` alone, and the tool carries
    JSON as the built-in format, for a file no project owns. A backend declares its formats with an assembly
    attribute the core defines, which Locali reads from metadata without running code. Locali loads the backend each
    project resolves, and reports one that's missing, ambiguous, incompatible or fails to load, never reading JSON in
    its place.
  - **Matching versions.** A Locali release is built against a published Forma release and records which, from its
    build's inputs; several Locali releases can target one. Between releases, CI keeps D11's pinned commit. Locali
    reads the version of the localization core each project resolves, from its package, its project or its assembly,
    and compares it with the one it targets. A difference says Locali may not understand everything the project's
    runtime defines, never by itself that the project is wrong. A run says so once for each version it finds, naming
    the Locali release that targets it where it knows one, and the report records it for each project. It's no
    diagnostic, so a gate at any severity passes. `--strict-runtime` makes a package of another version an error, for
    a host that requires the match. The check reads only what's on the machine.
  - **Analysis across versions.** For a project on another version, Locali goes on applying every rule whose finding
    holds whatever the version, at its severity. A finding that rests on a construct its runtime doesn't define, or
    supports at another value, is inconclusive, and so is every finding that depends on that construct: a reserved
    entry, a metadata field or a `.locale.json` key it doesn't define, an expression's keyword, field or path token it
    doesn't know, a schema of another version. A run discloses an inconclusive finding as
    [D13](#d13-only-a-diagnostic-fails-a-run) sets out, and the report lists them for each project. Locali reports
    what it knows is wrong, discloses what it couldn't verify, and never confuses the two.
- **Why:** Locali's reader and the runtime's disagreed, and Locali passed files the runtime refuses: a second JSON
  value after the object, a value that isn't text, an empty section in `$shared` or one named like a reserved entry.
  One parser behind both reads leaves nothing to disagree. The second read costs a run over Forma about 24 ms of the
  57 to 73 s it takes, about a six-hundredth of how much one run differs from the next, so sharing the inspection
  would save nothing a run shows. A backend that is the runtime's own code reaches Locali
  without a Locali release. The engine calls the core's plural rules, expressions, metadata and naming directly, so
  only matching versions make Locali's reading the runtime's, and `1.0.0-preview.29` was built from a Forma commit
  between two releases. A version difference is uncertainty rather than a fault, so an error would fail a correct
  application, and a warning would fail every gate that runs with `--severity warning`.
- **Turned down:** handing the project rules the file rules' inspection, so a run reads each file once; a Locali
  plugin package for each format; loading each project's core and backend apart from
  Locali's; running a backend on Locali's core at another version; scanning every referenced assembly for formats;
  folders' git trees as proof that two sources build the same runtime; a lint run that reaches the network; a version
  difference as an error or a warning by default; lowering every rule's severity for a project on another version.

### D13. Only a diagnostic fails a run

*Implemented*

- **Decided:** a diagnostic, an error or a warning, says that something is known to be wrong, and only a diagnostic
  fails a run, at the severity `--severity` selects. Everything else a run says is a notice, which never fails it:
  - an inconclusive finding, which rests on what Locali's runtime doesn't define, in a project on another version, as
    [D12](#d12-one-reader-of-the-format-at-a-forma-release-locali-names) sets out, under the code of the rule that
    would report it;
  - an unchecked lookup, one Locali can't follow to its key or its type;
  - an obsolete notice, a line of a linting configuration naming something Locali has retired, such as a rule, under
    no code of its own;
  - a version of Forma's runtime Locali doesn't target, once for each version, unless `--strict-runtime` makes it a
    diagnostic.

  The console writes each diagnostic and each obsolete notice, and counts the rest. `--verbose` lists each item
  behind every count, in the same navigable shape, and the report lists them all. Verbosity never changes a run's
  outcome.
- **Why:** a gate that fails on what Locali couldn't verify fails correct code. A retired rule's line in a
  configuration changes nothing, and as a warning it failed every gate at `--severity warning` until its host edited
  the configuration. An obsolete notice asks its host to delete a line, so each run shows it; the other notices ask
  nothing of the host and can be many, so the console counts them. A code would make an obsolete notice look like a
  rule's finding.
- **Turned down:** switches that hide or allow inconclusive findings and obsolete notices, since neither fails a run;
  an obsolete notice as a warning, or under a code; the console listing every inconclusive finding by default.

## Open

No decision is open.
