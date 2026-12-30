# Decisions

[Roadmap](roadmap.md)

The decisions that shape Locali. Each entry says what was decided, why, and what was turned down. The line under each
heading gives the day the decision was taken, or the day it was recorded where its own is unknown, who decided it where
a record shows it, its outcome, Accepted or Rejected, and its force: In force, Superseded by the entry that replaces
it, or Superseded in part by each entry that replaces a part, naming the part. A decision that changes is superseded,
never rewritten: its entry stays, and the entry that replaces it links it under Supersedes and says why the earlier one
no longer holds. A change that would reverse a settled decision goes to the maintainer first. A question still open
waits in the roadmap's [Needs a decision](roadmap.md#needs-a-decision).

## Index

The decisions in force, by area. Each area lists its decisions, newest first, at
[the record's end](#decisions-by-area). A decision superseded in full is left out.

| Area | What it covers |
| --- | --- |
| [Vocabulary](#vocabulary) | The words Locali and Forma use |
| [What Locali checks](#what-locali-checks) | The languages, the source and the lookups it follows |
| [Locale files and formats](#locale-files-and-formats) | Which files a project has, the format each is read through, and what is reported in them |
| [Lookups and the compilation](#lookups-and-the-compilation) | What a lookup is checked against, and the compilation it is found in |
| [What a run reports and discloses](#what-a-run-reports-and-discloses) | What fails a run, and how a run says what it left unchecked |
| [Forma's runtime and the examples](#formas-runtime-and-the-examples) | The Forma release Locali targets, the versions it's held to, and the examples that prove it |
| [The repository, the package and releases](#the-repository-the-package-and-releases) | How Locali is kept, published and licensed, and the Dev-Workflows releases it takes |

## D1. One vocabulary: localization

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** Locali and Forma use one family of words for the concept: localization, localizer, localize and
  locale. "Translation" isn't used, even to explain. An entry is a key with its text; a text is what a key maps to;
  a string is what a locale serves its caller; a key is written in source text, the language `SourceLanguage` names,
  which is English only by default. The rule holds in every language Locali ships text in. A rename of identifiers is
  laid out first as a list of current and proposed names, for the maintainer to approve before anything changes.
- **Why:** two vocabularies for one concept make a reader wonder whether they differ, and the second one arrived one
  plausible name at a time.
- **Alternatives:** the Translator, Translation and Translate family beside `IStringLocale`.

## D2. "Callsite" is one word

*Recorded on December 9, 2026 · Decided by the maintainer · Accepted · In force*

- **Decision:** the place where code looks a string up is a callsite, in prose and in identifiers alike:
  `ICallsiteRuleChecker`, `CallsiteContext`, a `callsites` parameter, and files named to match.
- **Why:** one spelling of the concept everywhere in this codebase, which the maintainer chose.
- **Alternatives:** "call site", "call-site" and .NET's own `CallSite` spelling.

## D3. A reserved key is `$` and one lowercase word

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** a key is reserved when it's `$` followed by one lowercase ASCII word and nothing else, as
  `$localization`, `$shared` or a misspelled `$shraed`. A key starting with `$$` is escaped, checked first: the
  runtime drops one `$` and reads the rest as text. Every other key starting with `$` is ordinary source text: `$`,
  `$ per month`, `$5 off`, `$USD`, `$camelCase`, `$_private` and `$tools.x`.
- **Why:** an amount, a currency code or camelCase text never needs escaping. The rule mirrors the braces', where `{{`
  keeps a brace and brace text holding a space is prose.
- **Alternatives:** reserving the whole `$` prefix, identifier-shaped names or dotted names.

## D4. Locali reads every language the runtime serves

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** Locali reads C#, Visual Basic and F#. A change to how a project loads, how callsites are found or which
  files a run reads leaves room for another language. A text may say which languages Locali reads today, and never
  presents that as its scope.
- **Why:** `Forma.Framework.Localization` serves any .NET language, and each language's compiler ships with the SDK:
  Visual Basic's beside C#'s in its Roslyn folder, and `FSharp.Compiler.Service` in its FSharp folder. Running on the
  SDK's own compiler, as [Roslyn Is The SDK's Compiler](../README.md#roslyn-is-the-sdks-compiler) sets out, holds for
  each.
- **Alternatives:** treating a project in another language than C# as out of scope.
- **Review:** carried out in part: C#, Visual Basic and Razor are read, and an F# project's locale files; F# code
  isn't yet.

## D5. Locali checks the source it's given

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** Locali reports an error only where the runtime will certainly fail, and lists in the run's report each
  lookup it couldn't check, with why. A compiled library counts only through what it ships, its `.locali-hints.json`,
  as external annotations and `.d.ts` files count for other linters, and a library that ships none stays silent. The
  one read of compiled code is a getter that a lookup in the linted source reads. What only a run can decide is the
  runtime's to report, through `LocalizationOptions.Diagnostics`.
- **Why:** the linter runs in build gates, where a false positive is the worst defect it can have, and a check reaching
  into third-party assemblies would guess. A hint written by hand is welcome, provided no hint can cause a wrong report
  and a library's run and its consumers' runs agree.
- **Alternatives:** an IL reader for compiled helpers that take a key without a hint; generating hints in
  `Forma.Framework.Localization`'s build; warning of what couldn't be checked, which LOC0208, LOC0214 and LOC0215 did
  until `1.0.0-preview.23` moved them into the report's unchecked lookups.

## D6. Locali follows a lookup itself, and never asks code to adapt

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** Locali follows a lookup's receiver back to where the runtime decides its type, and a key a parameter
  takes to each call that writes it. It never asks a codebase to change for it: no annotation and no signature change.
  What analysis can't read is a hint, kept outside the code, in `.locali.json` or in a library's `.locali-hints.json`,
  and every restored package's hints are read without being asked for. A path the flow can't follow leaves its lookup
  unchecked, never guessed. Each change keeps Forma's coverage and adds no false positive there.
- **Why:** Forma isn't the only codebase that uses its runtime, and others write other patterns. An attribute added for
  the linter alone patches one pattern at a time and makes the linter intrusive.
- **Alternatives:** `[LocaleSource]` and `[LocaleKey]`, no longer read since `1.0.0-preview.20` and `1.0.0-preview.21`;
  `[LocaleSource]` on parameters; a second hint format in files of their own, with a `locali/` folder; an application
  opting into each package's hints.

## D7. Each repository is responsible for itself

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** Locali lints the sibling Forma alone, as its own check of the runtime it depends on. It never tracks a
  consumer's pin, asks a consumer to upgrade, or lints a consumer's code. It reaches a consumer only as
  [Requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/docs/requesting.md) sets out: to ask a
  known consumer how it uses what a change touches, to give it a candidate to test, and to answer its request with the
  release that carries it.
- **Why:** a consumer decides when it takes a release, and tests a candidate in its own sessions.
- **Alternatives:** tracking consumers' pins, and linting consumers before each release.

## D8. The package is `formaui-net.Locali`

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** the tool ships on nuget.org as `formaui-net.Locali`: the prefix `formaui-net.` that every package of
  the Forma family shares, then the project's name without `Forma.`. Its command is `locali`.
- **Why:** one prefix, reserved on nuget.org, for every package of the family.
- **Alternatives:** `FormaUI.NET-Locali`, Locali's id until 2026-10-07; `FormaUI.Net.Locali`; and a bare `FormaUI.`
  prefix, which nuget.org wouldn't reserve.

## D9. The published contact is `eyal@formaui.net`

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · Superseded in part on December 16, 2026, by
[D16](#d16-the-licenses-name-legalalonsoftnet): its copyright line and notice file*

- **Decision:** a copyright line, the notice file, the package's metadata and any other published contact name
  `Eyal Alon <eyal@formaui.net>`.
- **Why:** Locali is published under the formaui.net domain.
- **Alternatives:** the `2site.net` addresses of the retired Locali Community License, which stay stale wherever they're
  found.

## D10. A release tag is `v` and the version

*Recorded on December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** a release tag is `v` followed by the version, as `v1.0.0-preview.11`, Locali's first such tag. The
  tags up to `1.0.0-preview.10` are the bare version, and stay as they are.
- **Why:** Dev-Workflows' [releases](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/docs/releases.md)
  name a tag so, and a release tag never moves.
- **Alternatives:** bare-version tags, the rule until `1.0.0-preview.10`, and renaming the bare tags.

## D11. Forma's runtime at a pinned commit

*December 9, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** CI builds Locali and lints Forma at the Forma commit `forma-commit.txt` names, and a Locali commit of
  its own, `build: take Forma <commit>`, moves it, as a release is taken. Each scheduled run also builds `dev` against
  the tip of Forma's `dev`, in a light job outside the gate, whose failure the CI watcher reports. On the
  machine, the gates build against the sibling checkout as it stands. A release is built against a published Forma
  release instead, as [D12](#d12-one-reader-of-the-format-at-a-forma-release-locali-names) decides.
- **Why:** a check fails only for a bug or a change. Built against Forma's tip, a change there failed Locali's checks
  with no change of Locali's, and a release's full gate could pass or fail by when it ran.
- **Alternatives:** building CI against the tip of Forma's `dev`.

## D12. One reader of the format, at a Forma release Locali names

*Recorded on December 14, 2026 · Decision-maker not recorded · Accepted · Superseded in part on December 16, 2026, by
[D14](#d14-each-file-read-through-the-formats-of-the-build-that-reads-it): its project's backend · Superseded in part on
December 22, 2026, by [D34](#d34-each-package-locali-bundles-checked-at-its-own-version): its matching versions, for
each package Locali bundles*

- **Decision:** Forma reads the format, and Locali lints what it reads.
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
  - **The project's backend,** superseded by
    [D14](#d14-each-file-read-through-the-formats-of-the-build-that-reads-it). The engine references
    `Forma.Framework.Localization` alone, and the tool carries JSON as the built-in format, for a file no project
    owns. A backend declares its formats with an assembly attribute the core defines, which Locali reads from
    metadata without running code. Locali loads the backend each project resolves, and reports one that's missing,
    ambiguous, incompatible or fails to load, never reading JSON in its place.
  - **Matching versions,** superseded by [D34](#d34-each-package-locali-bundles-checked-at-its-own-version). A
    Locali release is built against a published Forma release and records which, from its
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
- **Alternatives:** handing the project rules the file rules' inspection, so a run reads each file once; a Locali
  plugin package for each format; loading each project's core and backend apart from
  Locali's; running a backend on Locali's core at another version; scanning every referenced assembly for formats;
  folders' git trees as proof that two sources build the same runtime; a lint run that reaches the network; a version
  difference as an error or a warning by default; lowering every rule's severity for a project on another version.

## D13. Only a diagnostic fails a run

*Recorded on December 14, 2026 · Decision-maker not recorded · Accepted · In force*

- **Decision:** a diagnostic, an error or a warning, says that something is known to be wrong, and only a diagnostic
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
- **Alternatives:** switches that hide or allow inconclusive findings and obsolete notices, since neither fails a run;
  an obsolete notice as a warning, or under a code; the console listing every inconclusive finding by default.
- **Review:** [D14](#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) adds a fifth notice, an
  unavailable format.

## D14. Each file read through the formats of the build that reads it

*December 16, 2026 · Decided by the maintainer · Accepted · Superseded in part on December 16, 2026, by
[D15](#d15-one-format-for-each-application): its formats for each extension · Superseded in part on December 16, 2026,
by [D18](#d18-every-format-a-projects-build-gives-each-file-through-its-own): its discovery*

- **Decision:** a run reads each locale file through the format its runtime reads it with, found from what each
  project's build resolves, without running code to find it.
  - **Discovery.** A backend declares each format it ships with the core's assembly attribute `LocaleFileFormat`,
    naming the format's type and its files' extension. A run reads it from metadata, in each assembly a project's
    compilation references that references the core. One implementation reached through several references is one
    format. Discovering the formats, choosing the one a file needs, finding whether any file needs it, checking its
    compatibility and loading it are separate steps, and a format is loaded only where a file needs it.
  - **A project's own reading,** its formats for each extension superseded by
    [D15](#d15-one-format-for-each-application). A project reads its files through the formats its build resolves,
    one for each extension, and a file of an extension none of them reads is no locale file to it, as to its runtime.
    A project that resolves none, and a file no project owns, are read through the tool's built-in format for their
    extension, Forma's JSON for `.json`.
  - **An application's reading,** its formats for each extension superseded by
    [D15](#d15-one-format-for-each-application). An application's runtime reads every library and locale pack it
    references through the application's formats. So each application of the run that references a library, directly
    or through another, test projects aside, reads the library's files and lookups through its formats, and a finding
    that holds in only some readings names the applications it holds in. Readings that are the same are read once. A
    library no application of the run references is read on its own, through its own formats, since no runtime of the
    run reads it otherwise. Each reading reads every project its projects reference through its formats, and a locale
    pack none of them references is unread in it, since it may keep entries for the projects its files name.
  - **Identity.** The extension says which files a format reads, and the implementation says which parser reads them.
    Forma's JSON backend, `JsonLocaleFileFormat` in `Forma.Framework.Localization.Json`, is read through the tool's
    own copy wherever a project resolves it, and a project on another version of it is a project on another version
    of the runtime, as D12's matching versions sets out. Any other implementation is itself, one reading `.json` among
    them.
  - **Choosing,** superseded by [D15](#d15-one-format-for-each-application). Two implementations a project resolves
    for one extension are LOC0032, an error, unless the `formats` entry of `.locali.json` chooses one. The entry pairs
    a glob matching projects with a format for each extension, the last line matching a project speaking for it, as
    `localeSources` does. A selection names one of the implementations the project resolves, by its type's full name,
    and its assembly's name where two assemblies declare one; it never names a path or reaches anything the project
    doesn't resolve. No configuration is needed where discovery leaves no choice. A selection naming no format the
    project resolves is LOC0034, an error, and a line that is the last match for no project resolving its extension
    is LOC0021.
  - **Loading.** A backend the tool doesn't carry loads from the runtime assembly the project's build copies, into a
    load context of its own. The context binds the core, and `Forma.Framework.Culture` beneath it, to Locali's own;
    the shared framework to the framework's; and every other dependency to the project's runtime assets alone, never
    to Locali's. Projects whose backend and dependencies resolve to the same files share one context, which lasts
    the run. Reading through such a backend runs its code in Locali's process: the load context separates
    dependencies, and it isn't a sandbox.
  - **Compatibility.** Where the project's core is the version Locali targets, its backend loads. Where it's another
    version, the backend isn't run, as D12 turned down, and its files go unread. Where the version can't be read, as
    for a core built from source, the backend loads, and the report marks it unverified.
  - **What a run reports,** at the project:
    - LOC0031, an error: a format the project resolves whose runtime assembly isn't on disk. A project that wasn't
      restored is LOC0216 alone, since its formats can't be known.
    - LOC0033, an error: a format that can't be used, saying how. Its type is abstract, an open generic, not public,
      without a public parameterless constructor, or doesn't implement `ILocaleFileFormat` and `ILocaleFileInspector`;
      its extension isn't one a file name can end in, or isn't the format's own `Extension`; its assembly or a
      dependency won't load; or creating it throws. A loaded backend that throws reading or inspecting a file is
      LOC0033 at that file, which goes unread, rather than ending the run. Where the project's core version can't be
      read, a failure that only running the backend shows is a notice instead, since it may be the version difference
      Locali can't see.
    - An unavailable format, one whose files a run left unread without a diagnostic, is a notice, the fifth kind
      [D13](#d13-only-a-diagnostic-fails-a-run) knows.
  - **What an unread format leaves.** A format a run can't use leaves its files unread and nothing else. The other
    formats' files, and every finding that doesn't rest on the unread files, are checked as before. A finding that an
    entry or a type's localization is missing is inconclusive where an unread file could supply it: one of the
    localization the type is read from, in a culture the lookup reads. A lookup such a file could answer is short of
    fully checked, for `unavailableFormat`. The console counts the unavailable formats and unread files, `--verbose`
    lists each project, file and reason, and the JSON report names each project's formats whatever the verbosity: the
    extension, type and assembly, the version the project resolves and the one Locali ran, whether it's built in, how
    it was selected, its status, and the files read and unread.
  - **The build's part.** Locali reads the files a project's build embeds or copies, so a format's files reach Locali
    as its build delivers them. Forma's build embeds only JSON files carrying `$localization`, so how a backend's files
    are found, embedded, named and carried in a locale pack is Forma's contract to define, which
    Locali's request L2 asked for and Forma's `1.0.0-preview.32` answers.
  - **Proof.** A test backend of Locali's own, referencing the core alone, with an extension other than `.json`, is
    proved end to end. An application built with it reads an entry through the runtime, a run reads the same entry,
    removing the entry is LOC0207, and restoring it ends LOC0207. The tests also cover each way a backend is reached,
    each way it fails, and analysis through it.

- **Why:**
  - A library's files are read by the backend of the application hosting it, so Forma's libraries reference the core
    alone. The built-in format keeps a library with no backend lintable on its own, and each application's reading
    reads it as that application's runtime does.
  - The tool's copy of Forma's JSON is built against the core Locali carries, so it reads a tree never built and never
    runs a backend on another core.
  - LOC0031 to LOC0033 are errors, as LOC0216 is, since each leaves a run reading less than it should, and each has a
    fix. A version difference stays a notice, as D13 decides.
  - A selection resolves an ambiguity a project can't remove, as when two libraries bring in two JSON backends and the
    application registers one. Suppressing LOC0032 would leave the files unread, and suppressing an ambiguity isn't
    resolving it.
  - A private dependency resolved from the project alone can't be hidden, or have its behaviour changed, by a copy
    Locali happens to carry. A context shared only by identical files keeps a result from depending on the order
    the projects are read in.
  - Narrowing an unread format to what depends on it keeps D12's line: Locali reports what it knows is wrong,
    discloses what it couldn't verify, and never confuses the two.

- **Alternatives:** reading a library without a backend through nothing; telling Forma's JSON by its extension; leaving
  a format selection out until a project needs one; falling back to Locali's copies of a backend's dependencies;
  sharing a load context by the backend's file alone; refusing a backend whose core version can't be read; leaving
  every rule that reads a project's files silent when one of its formats is unavailable; reading a library on its own
  beside the readings of the applications that reference it, whose findings would hold for no runtime of the run.

- **Review:**
  - The maintainer approved, with the refinements above, the design Locali's session proposed on December 15, and
    overturned its proposal to leave a format selection out.
  - Amended the same day by Locali's session, filling two cases the design left open: a loaded backend that throws
    reading or inspecting a file is LOC0033 at that file, and a library applications of the run reference is read in
    their readings alone, under the rule that a rule fires only where the failure is certain.

- **Supersedes:** in part [D12](#d12-one-reader-of-the-format-at-a-forma-release-locali-names): its project's backend

## D15. One format for each application

*December 16, 2026 · Decided by the maintainer · Accepted · Superseded on December 16, 2026, by
[D18](#d18-every-format-a-projects-build-gives-each-file-through-its-own)*

- **Decision:** a project reads its locale files through one format, the one its application's runtime registers, as
  Forma's runtime does.
  - **A project's own reading.** A project reads its files through the one format its build resolves. A file whose
    name ends with that format's extension is one of its locale files, and any other file is none, as to its runtime.
    A project that resolves no format is read through the tool's built-in format, as D14 sets out.
  - **Choosing.** Two formats a project resolves, whatever their extensions, are LOC0032, an error, unless the
    `formats` entry of `.locali.json` names the one its application registers. Each line of the entry pairs a glob
    matching projects with one format, the last line matching a project speaking for it. A selection names a format
    as D14 sets out. A selection naming no format the project resolves is LOC0034, an error, and a line that is the
    last match for no project resolving a format is LOC0021.
  - **An application's reading.** An application's runtime reads every library and locale pack it references through
    the application's one format, and D14's application readings compare that format with each library's own.

- **Why:** the core looks every entry up through the one `IStringLocaleFactory` the application's services resolve,
  and Forma's JSON backend registers a factory reading through the single format it creates. So an application
  resolving two backends reads the files of one of them and never the other's. Reading each extension through its own
  format would read files the application never reads, and report them.

- **Alternatives:** one format for each extension, as D14 had it; asking Forma for a factory that reads each extension
  through its own format, which changes the runtime to fit the linter.

- **Review:**
  - The maintainer chose, of the two ways Locali's session proposed, to match the runtime.
  - Replaced the same day, once Forma's runtime read every format an application's build records.

- **Supersedes:** in part [D14](#d14-each-file-read-through-the-formats-of-the-build-that-reads-it): its formats for each extension

## D16. The licenses name `legal@alonsoft.net`

*December 16, 2026 · Decided by the maintainer · Accepted · In force*

- **Decision:** a copyright line and the notice file name `Eyal Alon <legal@alonsoft.net>`. The package's metadata and
  any other published contact keep D9's `eyal@formaui.net`.

- **Why:** the maintainer asked for the licenses to name it.

- **Alternatives:** `eyal@formaui.net`, D9's address, in the licenses.

- **Supersedes:** in part [D9](#d9-the-published-contact-is-eyalformauinet): its copyright line and notice file

## D17. A project the run can't see whole is read through its choice

*December 16, 2026 · Decided by the maintainer, on Locali's session's proposal · Accepted · Superseded on December 16, 2026, by
[D18](#d18-every-format-a-projects-build-gives-each-file-through-its-own)*

- **Decision:** the run can't see every format a project resolves where the project was loaded without its restore
  output, where it would not load, as with every project in a language Locali doesn't read, or where it references an
  assembly on no disk that no project of the run stands in for. Such a project is read through the format its
  `formats` choice names where the run sees that format, Forma's JSON included. Otherwise the run reads none of its
  files and takes none of them for a locale file, a `localeSources` line counts as applied for each file that may be
  one, and the project is LOC0032 as well where it resolves two formats the run sees and its `formats` entry chooses
  no format for it.
- **Why:** an application reads through the one format it registers, as D15 decided, and a reference the run can't
  see may declare that one. Reading the project through the one format the run sees, or through Forma's JSON where it
  sees none, may read files the application never reads and report them. The `formats` entry tells the run which
  format the application registers.
- **Alternatives:**
  - Reading such a project through the one format the run sees, or through Forma's JSON where it sees none, as Locali
    did before D15.
  - Reading a project in a language Locali doesn't read through Forma's JSON, since it reports files the application
    never reads wherever that application registers another format.
  - Reading the formats an F# project's references declare in this change. That is part of reading F#, as the
    [roadmap](roadmap.md#proposed) records.
- **Review:**
  - Proposed by Locali's session on December 16, 2026, under the rule that a rule fires only where the failure is
    certain, once a review of [D15](#d15-one-format-for-each-application)'s first step found the case D15 leaves
    open, and confirmed by Eyal Alon.
  - Replaced the same day by D18, which asks each project's build for its formats.

## D18. Every format a project's build gives, each file through its own

*December 16, 2026 · Decided by the maintainer · Accepted · In force*

- **Decision:** a run reads each project's locale files through every format the project's build gives, each file
  through the format whose extension its name ends with, as Forma's runtime does.
  - **A project's formats.** The run asks each project's build for them through Forma's `GetLocaleFileFormats`
    target, in the build it runs to load the project: each format's extension and implementation type. The core's
    `LocaleFileFormat` attribute, read from metadata, says which assembly the project references holds each
    implementation, and adds no format. An F# project is asked too, so its locale files are read while its callsites
    go unread.
  - **Every format alike.** A file is read through the format whose extension its name ends with, and a file ending
    with none is no locale file to the project, as to its runtime. No format takes precedence over another. An
    application's runtime reads every library and locale pack it references through the application's formats, and
    D14's application readings compare them with each library's own. A library's build hands an application the files
    of its own formats and each file it embeds by name, but for one it compiles, as
    [D24](#d24-a-file-the-build-compiles-into-a-resource-is-no-locale-file) sets out, so in an application's reading a
    library's locale files are those of these the application's formats read. A file of another format it copies
    beside the application lands where the host's folder may read it as the host's own, and is listed unread, as is
    each file where the run can't tell what the library's build hands over.
  - **An earlier runtime.** A project on Forma's runtime `1.0.0-preview.31` or earlier reads its `.json` files through
    the tool's built-in format, since its runtime reads JSON alone. A project on a later runtime whose build gives no
    format has no locale file, since its runtime reads none. A file no project owns is read through the built-in
    format, as D14 sets out.
  - **A project the run can't ask.** Where a project's build can't say its formats, the run reads none of its files
    and takes none of them for a locale file, discloses them as unread, and holds a finding resting on them
    inconclusive. That is a project loaded without its restore output, which is LOC0216 alone; one whose
    `GetLocaleFileFormats` didn't succeed; one that didn't load; and one without `GetLocaleFileFormats` whose
    runtime's version can't be read.
  - **What retires.** The `formats` entry of `.locali.json`, LOC0032 and LOC0034 retire, and a configuration naming
    one is an obsolete notice, as [D13](#d13-only-a-diagnostic-fails-a-run) sets out. Two formats claiming the same
    files fail the project's build.
  - **A JSON file no format reads,** widened to every format the run knows by
    [D23](#d23-a-file-no-format-reads-of-every-format-the-run-knows). A `.json` file carrying `$localization`, which
    the project's build would embed were JSON one of its formats, in a project on a later runtime than
    `1.0.0-preview.31` whose build gives no JSON format, is LOC0127, a warning: the build embeds no file of a format
    the project lacks, so no runtime reads it. A file the project copies beside the application is left alone, since a
    host reading JSON reads it there.

- **Why:** Forma's runtime reads every format an application's build records, each file through the format its
  extension names, and Forma's design names `GetLocaleFileFormats` the one place to read a project's formats, never
  what its references happen to hold. Reading them from the build reads what the runtime reads, with no
  configuration, in any language MSBuild builds. A project taking the runtime that names no format, without
  referencing JSON's package, has its JSON files left out by its build, which a rule naming the cause reports where
  the findings at its lookups would point elsewhere.

- **Alternatives:** keeping the `formats` entry as an override, which nothing in the runtime matches; leaving an F#
  project's locale files unread until Locali reads F#; leaving a JSON file no format reads to the findings at its
  lookups.

- **Review:**
  - The maintainer approved the design Locali's session proposed once Forma's answer to Locali's request L3, released
    in its `1.0.0-preview.32`, read every format an application's build records, with the two additions the session
    asked about: F# projects' builds asked too, and a rule for a JSON file no format reads.
  - Amended the same day by Locali's session, filling a case the design left open: a library's files in an
    application's reading are those its build hands the application that the application's formats read: the files
    of its own formats and each it embeds by name.

- **Supersedes:** in part [D14](#d14-each-file-read-through-the-formats-of-the-build-that-reads-it): its discovery

- **Supersedes:** [D15](#d15-one-format-for-each-application) and [D17](#d17-a-project-the-run-cant-see-whole-is-read-through-its-choice)

## D19. Examples that prove the extension points, held to Locali's exact report

*December 17, 2026 · Decided by the maintainer · Accepted · In force*

- **Decision:** Locali keeps three examples under `examples/`. Each is a solution a host could ship, and proves an
  extension point of Forma's localization, that Forma's build and runtime carry it, and that Locali reads it as the
  runtime does. The [examples design](proposals/examples-design.md) sets them out.
  - **YAML** proves a third party's format: declared once in its own project file, it reaches each project through
    its package, a library's and a locale pack's files are embedded by Forma's build, and an application reads JSON
    and YAML together. The format reaches the application through its library alone, never a reference of its own.
  - **RESX** proves a format whose extension the SDK already claims: its package takes its files back from the SDK in
    its build file, and existing `IStringLocalizer<T>` code reads them through Forma's adapter.
  - **F#** proves three things apart: an F# library's locale files are read, and a C# lookup on an F# type is checked
    against them, both supported; a lookup written in F# is unsupported, and disclosed at the project level, as
    [D20](#d20-a-project-whose-code-the-run-doesnt-read-is-disclosed) sets out. Removing an entry from the library's
    file must give LOC0207 at the C# lookup reading it.
  - **Public API alone.** An example consumes Forma and its format packages through their packages and public API.
    There's no internal access, no special registration path, no exception in Locali for an example, and no change to
    Forma that exists only to make an example pass. A limitation an example exposes is a finding: fixed in Locali, or
    asked of Forma as a request.
  - **Held to an exact report.** Each example has an expected report for its clean state, and for each misstep its
    README lists, applied to a copy. A report matches where its diagnostics match in code, severity, file and position
    and in the values each message must name, its coverage matches in lookups checked and unchecked, and its files
    read and unread and its projects whose code goes unread match, with nothing beside them. A message's wording isn't
    compared, and a clean lint alone isn't enough, since an example Locali stopped reading lints clean too.
  - **Usable alone.** Each example's README says what it demonstrates, its projects and dependencies, how to build and
    run it, how to run Locali over it, and its missteps with their diagnostics, needing nothing from another example or
    from Locali's development.
  - **Built from packages.** An example takes Forma and its format packages as packages. The examples gate packs
    Forma's from the sibling checkout, as it stands locally and at the pinned commit in CI, into a feed of its own, and
    restores them with everything else from nuget.org into a packages folder of its own. The restore needs nuget.org,
    for the framework's packages and the YAML parser.
  - **Checked in the full gate.** `./build.ps1 -Part Examples` builds each example, runs its applications against their
    expected answers, and holds Locali to each expected report. It's part of `-Full`, and so of CI's full gate, and
    stays out of the fast gate, since it takes minutes.
- **Why:** an extension point nobody exercises breaks without notice, and a format author needs a working reference.
  Examples that build, run and lint in the full gate are documentation for a host, a reference implementation for a
  format's author, and a regression test of Forma's build and runtime and of Locali, together.
- **Alternatives:** Forma's packages from nuget.org, which wait for Forma's release and hold the examples to it rather
  than to the Forma Locali builds against; project references into Forma, which no host uses and which never apply a
  package's build files; whole messages compared, so a message's rewording would fail an example it doesn't concern;
  an IStringLocalizer adapter example in RESX's place, since RESX is where a host's existing localization starts.
- **Review:**
  - The maintainer approved the design Locali's session proposed with five refinements and one rule of their own. The
    refinements: F#'s three capabilities told apart, a format reaching an application through its library alone, an
    exact report defined, each example usable alone, and the build's guarantees stated as they hold. The rule: the
    examples consume public API alone.
  - The maintainer had already asked for RESX to stay, for adoption, as a format a host builds and Locali diagnoses,
    never one Forma ships.

## D20. A project whose code the run doesn't read is disclosed

*December 17, 2026 · Decided by the maintainer, in reviewing D19's F# example · Accepted · In force*

- **Decision:** a run lists each project whose code it doesn't read, which is an F# project or one whose build never
  reaches its compiler, saying its lookups go unchecked, in the console's summary and in the report. The list is a
  notice, which never fails a run, as [D13](#d13-only-a-diagnostic-fails-a-run) sets out. The project's locale files
  are read as [D18](#d18-every-format-a-projects-build-gives-each-file-through-its-own) sets out, and a lookup in C#
  or Visual Basic on one of its types is checked against them.
- **Why:** a run that reads a project's locale files and says nothing of its code reads as one that checked the
  project. Coverage counts the lookups the run finds, so an F# project's lookups go uncounted and unseen.
- **Alternatives:** listing each F# lookup, which takes reading F# code; staying silent, as D18 left it.

## D21. An application reads the locale packs its build records

*December 17, 2026 · Decided by the maintainer, on what D19's YAML example found · Accepted · In force*

- **Decision:** an application's reading takes a locale pack only where the application's build, or that of an
  assembly it references, records it, with the `LocalePackAttribute` Forma's runtime reads the application's packs
  from. A pack an application references, as a project or a package, that neither its build nor that of an assembly
  it references records is LOC0128, an error, since the runtime never reads it. An application running code that
  writes `LocalizationOptions.LocalePacks` may read any pack, as Forma's runtime does, and so may one running code
  the run can't read that references Forma's localization.
- **Why:** the example found that a pack its store references as a project, which the store's build doesn't record, is
  never read at run time, while a run read it. The runtime reads only the packs recorded in the application or in an
  assembly loaded beside it, and those its options name. A reading that takes a pack the runtime never reads checks a
  culture the runtime never answers, and says nothing.
- **Alternatives:** leaving an unrecorded pack's files unread with a notice alone, which never fails a run, where the
  runtime certainly never reads the pack; reading a marked application's own records alone, since its runtime reads
  each marked assembly's where no entry assembly starts it, as on Android and iOS.

## D22. An ICU expression is reported where it's written

*December 17, 2026 · Decided by the maintainer, on what D19's YAML example found · Accepted · In force*

- **Decision:** LOC0110 in a text and LOC0206 in a key report an expression in ICU MessageFormat's shape: a brace
  opening on an argument, a comma, `plural`, `select` or `selectordinal`, a comma, then a category opening its text in
  braces, as `{Count, plural, one {One item} other {# items}}`. Each reports the whole expression once, naming Forma's
  form for it where Forma has one. Every other brace holding a space stays prose, as each rule's silence sets out.
- **Why:** the example found that a plural written in ICU MessageFormat rendered as written in every culture, and no
  rule reported it. The runtime reads no ICU expression, so it renders as written and drops the value it was given,
  and ICU is the plural syntax many hosts' existing resources are written in. A space inside a brace kept both rules
  silent on it, though no prose writes an argument, its kind and a category opening its text in braces.
- **Alternatives:** leaving both rules silent, as their silence on a brace holding a space left them.

## D23. A file no format reads, of every format the run knows

*December 17, 2026 · Decided by the maintainer, on what D19's YAML example found · Accepted · In force*

- **Decision:** LOC0127, renamed "A locale file no format reads", reports a file of any format the run knows, in a
  project on a later runtime than `1.0.0-preview.31` whose build gives no format for the file's extension, where the
  build would embed the file were the format one of its own. The run knows Forma's JSON format, and each format a
  build of the run gives, by the extension, the marker and the assembly its `LocaleFileFormat` item writes, as
  Forma's build matches a file to a format. The report names the format and the assembly implementing it. The rule
  stays silent where D18 sets out for a JSON file, and on a format no build of the run gives or whose item names no
  assembly.
- **Why:** the example found that a locale pack taking its format's package without the package's build assets built
  no pack and embedded none of its YAML files, and the run reported only LOC0128, at the application that references
  the pack, rather than the reference that dropped the format. A format reaches a project only through its package's
  build files or a referenced project's answer, so a reference that excludes the build assets drops the format, and
  with it every file the format would have embedded. The run knew the format from the other projects it read, and
  reported only what followed at the application.
- **Alternatives:** a rule at a project declaring `IsLocalePack` whose build lacks Forma's build files, which covers a
  pack alone and not a library whose reference drops a format's build files; keeping LOC0128 alone, which names the
  application rather than the reference to fix.

## D24. A file the build compiles into a resource is no locale file

*December 17, 2026 · Decided by Locali's session, on what D19's RESX example found · Accepted · In force*

- **Decision:** a file a project's build compiles into a binary resource, rather than embedding it as written, is none
  of the project's locale files and reaches no application's reading, whatever its extension. The build compiles each
  embedded resource of the type `Resx`, and the SDK gives that type to each `.resx` and `.restext` resource that names
  none. Forma's build names the type `Non-Resx` for each locale file it embeds, from `1.0.0-preview.32`, so a RESX
  locale file stays as written.
- **Why:** the example found that the run read the designer's `Properties/Resources.he.resx` as a RESX locale file of
  the application, and reported LOC0101 at it, though the build compiles it into a binary resource no format reads. A
  runtime reads the resource the build embeds, and for a compiled file that is the binary stream the build writes in
  its place. Reading the file as written reports what no runtime sees.
- **Alternatives:** telling a designer's files apart by their folder or by `StronglyTypedFileName`, which misses a
  compiled resource with neither; excluding the designer's files in the RESX example, which hides the gap from every
  host keeping RESX.

## D25. The compilation holds the sources a build gives the compiler

*December 17, 2026 · Decided by the maintainer, on what D19's RESX example found · Accepted · In force*

- **Decision:** the build Locali runs to load a project runs the SDK's `ResGen` ahead of the compiler, so the
  compilation holds each strongly typed resource class the SDK generates, as a build's does. The step writes what a
  build writes under the project's intermediate folder, and a resource the SDK can't compile fails the project's load,
  as it fails its build.
- **Why:** the example found that a lookup passing a value of the class the SDK generates for a designer's `.resx`
  file didn't compile in the run, since the build Locali runs to load a project stopped before the SDK generates the
  class, and the run never saw the lookup. Locali analyzes the sources the compiler receives. MSBuild generates the
  class and adds it to the compilation in that step, and running it keeps a freshly restored repository's run whole.
- **Alternatives:** adding the files a previous build left under the intermediate folder, which ties a run to the
  build's history and reads stale classes; leaving the gap stated in the RESX example; running the whole of
  `PrepareResources`, whose WPF markup passes, which a Windows MAUI project imports, need the assembly a load never
  builds and fail its load.

## D26. A run never narrows its analysis silently

*December 17, 2026 · Decided by the maintainer, on what D19's RESX example found · Accepted · In force*

- **Decision:** where a run can't analyze something it would ordinarily check, it discloses what it left unchecked and
  why, as far as it can tell, in every language, format and project type it reads. The disclosure stands in the
  console's summary and the JSON report whatever `--severity` filters, and a failure a rule already explains, as
  LOC0216 explains a project loaded without its restore output, isn't reported twice.
  - **A lookup the compilation can't bind,** written as a lookup is written on a receiver the run reads as a
    localizer, counts as unchecked, naming why.
  - **A project whose loading build reports an error** is a warning under a rule of its own, at the project file,
    naming the first error, and the summary counts such projects.
  - **A project the run can't analyze at all** is listed as one whose coverage is unavailable, as
    [D20](#d20-a-project-whose-code-the-run-doesnt-read-is-disclosed) lists a project whose code the run doesn't read.
- **Why:** the example found that a lookup the compilation couldn't bind went uncounted, and a build error loading the
  application, a package path past the 259 characters Windows reads without long paths, left a reference out without
  a word, so five lookups went unseen while the run reported every lookup it found checked. Locali reports errors
  alone by default, so a warning by itself could leave a user trusting coverage the run never had. A run that says
  nothing of what it skipped reads as one that checked it.
- **Alternatives:** disclosing an unbound lookup alone; keeping a run silent about either.

## D27. A locale file the build compiles is reported

*December 17, 2026 · Decided by the maintainer, on what D19's RESX example found · Accepted · In force*

- **Decision:** a warning rule reports a file carrying the marker of a format the run knows that its project's build
  compiles into a binary resource, since no format reads it. The rule reads what the build does with the file and the
  marker, whatever the format, and leaves alone a file carrying no marker, such as a designer's resources.
- **Why:** the example found that a `.resx` locale file outside `.locales`, which the SDK's default items take, is
  compiled into a resource no format reads, and once
  [D24](#d24-a-file-the-build-compiles-into-a-resource-is-no-locale-file) leaves it out of every reading nothing names
  the cause. The file was written as a locale file, and the runtime never reads it, so each lookup it answers renders
  in the source language with nothing saying why.
- **Alternatives:** leaving the cause to the findings at the file's lookups.

## D28. Forma's adapter registered after Microsoft's localization is reported

*December 17, 2026 · Decided by the maintainer, on what D19's RESX example found · Accepted · In force*

- **Decision:** a warning rule reports a call to `AddFormaStringLocalizerAdapter` that runs after a call registering
  Microsoft's localization, `AddLocalization` or `AddViewLocalization` among them, on the same service collection:
  both register through `TryAdd`, so the adapter registers nothing. It reports only where the run establishes the
  order on the same collection; where the order turns on control flow it can't tell, the rule is silent and the
  lookups through `IStringLocalizer` count as unchecked, naming why, as
  [D26](#d26-a-run-never-narrows-its-analysis-silently) sets out. `UseRequestLocalization`, which configures the
  request's culture, is no registration.
- **Why:** the example found that an application registering Forma's adapter for `IStringLocalizer` after Microsoft's
  localization has Microsoft's localizer answer every lookup, and no rule reported it. The adapter is how code written
  for Microsoft's localization reads Forma's files, and registered late it does nothing at all, so every lookup renders
  in the source language.
- **Alternatives:** reporting an order the run can't establish, which would be a false positive.

## D29. Forma's adapter answers each application apart

*December 17, 2026 · Decided by the session building D28, on the independent review of it · Accepted · In force*

- **Decision:** whether Forma's adapter answers a lookup through `IStringLocalizer` is answered for each application
  running it, and the lookup is checked where the adapter answers in any of them. An application is a project of
  product code that no other such project references, with every project it references.
  - **Microsoft's calls** registering its localizer factory are named by the type declaring each and its name:
    `AddLocalization`, and `AddViewLocalization`, `AddMvcLocalization` and `AddDataAnnotationsLocalization` on an MVC
    builder.
  - **A call settles the order** only where it's chained before the other, or its statement comes first in the same
    block and always makes it. A call between the two removing or replacing a registration leaves the order unknown.
  - **LOC0220** reports the adapter's call only where Microsoft's call registers before every call registering the
    adapter in each application running the project.
- **Why:** the review found that one run lints several applications, and a run-wide answer let one application's
  registrations decide another's lookups, while a pattern on the name took a call registering nothing,
  `AddRequestLocalization`, for Microsoft's localization. A lookup reads Forma's entries in the application that runs
  it, so only that application's registrations say who answers it. A name the run doesn't know for certain as
  Microsoft's leaves the order to D28's silence.
- **Alternatives:** one answer for the whole run; taking any call in Microsoft's namespace whose name ends in
  `Localization`.

## D30. A reference the loading build leaves out is reported

*December 17, 2026 · Decided by the session building D26, on the independent review of it · Accepted · In force*

- **Decision:** LOC0035 also reports a project whose loading build left out a reference it couldn't resolve, as the
  warnings MSB3245, MSB3246, MSB3106 and MSB9008 say, naming the warning where the build reported no error. The
  loading build keeps running the resource step before the compiler in one request, as
  [D25](#d25-the-compilation-holds-the-sources-a-build-gives-the-compiler) set out.
- **Why:** the review found that a reference the loading build couldn't resolve was reported only where the project
  treats MSBuild's warnings as errors. A reference left out leaves the types it declares unknown, so the lookups
  reading them go unchecked, which [D26](#d26-a-run-never-narrows-its-analysis-silently) says a run discloses. In
  either order a failing step stops the other, LOC0035 discloses the failure, and `dotnet build` fails on it too.
- **Alternatives:** leaving a reference left out with a warning undisclosed; running the resource step after the
  compiler.

## D31. A run compiles an F# reference no build has written

*December 17, 2026 · Decided by the maintainer, on what the F# example found · Accepted · In force*

- **Decision:** where a C# or Visual Basic project of the run references an F# project whose assembly no build has
  written, the run compiles the F# project's reference assembly with the SDK's F# compiler, from the arguments the F#
  project's loading build gives it, into a temporary folder removed as soon as the assembly is read into memory. The
  referencing project compiles against that assembly and lists the F# project as one it compiled from source. The
  compiler is the one the F# project's build runs through the .NET host, and it runs only where the F# project is
  restored and every reference and source file its arguments name is on disk. Elsewhere, and where the compiler fails,
  the reference stays missing, and the lookups on its types go unchecked under `notCompiled`. The F# project's own
  code still goes unread, as [D20](#d20-a-project-whose-code-the-run-doesnt-read-is-disclosed) sets out.
- **Why:** the example found that, in a tree never built, a C# lookup on an F# library's type went unchecked, since
  the run compiles no F#. Without the assembly, a run over a tree never built, as a fresh clone in CI is, can't bind
  the F# types the lookups read, and leaves those lookups unchecked wherever no build ran first. Compiling the
  reference assembly alone, only where it's missing, costs one F# compile for each such project and leaves the
  project's own output alone.
- **Alternatives:** leaving those lookups unchecked under `notCompiled`, with the examples gate building each misstep
  before linting it; writing the reference assembly into the project's intermediate folder, where its build keeps
  its own; running the compiler on whatever the loading build gives, which fails where the F# project references a
  project no build has written; reporting the compiler's failure as LOC0035, which a restore or a referenced assembly
  out of date on disk raises where a build, which brings them up to date first, succeeds.

## D32. A lookup on a project the run doesn't read counts unchecked

*December 17, 2026 · Decided by the maintainer, on what the F# work found · Accepted · In force*

- **Decision:** a run reads the locale files beneath the folder it was given, so a lookup on a type of a project lying
  beyond that folder, or excluded from it, counts unchecked under `unreadProject`, naming the project, whether the
  run compiled the project from source or reads the assembly its build wrote. The run's scope stays as it is: a run
  given a folder holding both projects, such as the solution's where both lie beneath it, reads the library's files
  and checks the lookup.
  - A project counts as excluded where its project file is and the run walks none of its files, and an assembly a
    project within the run builds counts as read.
  - The rules read no entries of a project beyond the run that owns no file the run walks, so none reports one
    missing, and a locale pack beyond the run is read as one whose files the run left unread, so a finding its
    entries could answer is inconclusive.
  - A run given one source file reads no locale files, so a lookup in it counts unchecked the same way, naming the
    project that owns the file.
- **Why:** the work found that a run given an application's project read none of the locale files of a library beside
  it, yet counted the lookups on the library's types fully checked.
  [D26](#d26-a-run-never-narrows-its-analysis-silently) says a run never narrows what it checks without saying so. In
  a tree never built, the run compiled the library into itself and took the lookups on its types as checked against
  files it never read; in a built tree, they counted under `unavailableEntries`, which names neither the project nor
  the fix.
- **Alternatives:** reading the locale files of every referenced project wherever they sit, which widens what a run
  given one project reads and, in a built tree, evaluates each referenced project; keeping the run as it was and
  documenting that a run given one project checks its lookups against its own folder alone.

## D33. Locali takes Dev-Workflows' rc.3 once Forma releases 1.0.0-rc.1

*December 21, 2026 · Decided by the maintainer, when Dev-Workflows released `1.0.0-rc.3` for Forma and left every other
project on its pin · Accepted · In force*

- **Decision:** once Forma releases `1.0.0-rc.1`, Locali takes Dev-Workflows' `1.0.0-rc.3`, whole, in a commit of its
  own, and then Forma's `1.0.0-rc.1`, in a commit of its own, as [D11](#d11-formas-runtime-at-a-pinned-commit) sets
  out. Until then, Locali stays on Dev-Workflows' `1.0.0-rc.1` and Forma's `1.0.0-preview.32`.
  - The take of rc.3 adds the `release` section to `dev-workflows.json` and renders `release.yml` from rc.3's
    template, as its pre-test did on December 20, 2026.
  - rc.3's release check holds a release to the repository's `release` environment, which admits only `main` and the
    `v*` tags, so the environment exists before Locali's first release on rc.3.
- **Why:** Dev-Workflows released rc.3 for Forma, which takes it first. Locali needs it for
  [request 4](requests.md#4-a-run-checks-each-localization-package-it-bundles-not-the-core-alone), which reads the
  version of each package a Forma release records, and a Forma release's packages can differ in version from its
  first release on rc.3.
- **Alternatives:** staying on rc.1 until Locali's own work needs rc.3, as Dev-Workflows' notice of the release left it.

## D34. Each package Locali bundles checked at its own version

*December 22, 2026 · Decided by the maintainer · Accepted · In force*

- **Decision:** a run compares the version of each package of Forma's localization runtime Locali bundles with the one
  Locali targets, not the core's alone: `formaui-net.Framework.Culture`, `formaui-net.Framework.Events`,
  `formaui-net.Framework.Localization` and `formaui-net.Framework.Localization.Json`.
  - **The record.** Each line of `forma-targets.json` lists, as `packages`, the version of each of the four in the
    Forma release the line names, as that release's `release-manifest.json` gives it. The last line is what a build
    targets. A take of a Forma release writes it for the Locali release in preparation, replacing that release's line
    where an earlier take wrote one, and a release's preparation adds it where no take came since the release before.
    An engine test holds the shipped record's last line to the four packages, and the release check holds its
    `packages` to the manifest of the Forma release it names.
  - **Matching.** A run reads the source and the version of each of the four a project's build references, as it
    reads the core's. A package is at the version Locali targets where its version is the one the last line lists for
    it, or the version of the line's Forma release, which a build of that release's source stamps on every package.
    A package is also at it where its version is the one the Forma source Locali compiles stamps, as its core's
    assembly declares it. At a release that is the line's Forma release, since the release check holds
    `forma-commit.txt` to its tag. Between releases a build can compile Forma's `dev`, as CI's run against Forma's tip
    and a lint of the sibling checkout do, and Forma's projects there carry its version.
  - **The project's status.** A project is mismatched where any of the four it takes from a package is at another
    version, unverified where any comes from a project, an assembly or a package whose version can't be read, and
    matched otherwise. Its analysis is full where each is at the version Locali targets. What a status decides stays
    as D12 and [D14](#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) set it out.
  - **What a run says.** The console says once for each package and version that differs how many projects take it.
    `--strict-runtime` reports LOC0030 once for each package at another version. A run recommends the latest release
    whose line lists every version the project's packages resolve. The JSON report names the Forma release Locali
    targets as `localizationRuntime`, lists the four versions as `localizationPackages`, and gives each
    `runtimeCompatibility` entry `packages`, each with its `package`, `source`, `version` and `status`, beside the
    core's `source` and `version`.

- **Why:** from `1.0.0-rc.1`, Forma versions each package on its own, and carries an unchanged one forward at the
  version of the release that last changed it: `1.0.0-rc.2` published ten packages and carried these four forward at
  `1.0.0-rc.1`. A build of a release's source stamps every assembly with the release's version, so the assemblies
  Locali compiles can't say which versions it targets: built at `1.0.0-rc.2`, it would hold every project on that
  release mismatched. Comparing the core alone would hold matched a project whose JSON format moved apart from it. A
  carried-forward package has the content its release's source builds, since Dev-Workflows carries one forward only
  where its fingerprint is unchanged. A release candidate freezes the public contract, which the report, the console
  output and LOC0030 belong to, so the change comes before `1.0.0-rc.1`.

- **Alternatives:** reading the targets from the compiled assemblies, stamped with each package's version through
  Dev-Workflows' release-pass versions file, which ties Locali's build to the release pass's internals; a copy of the
  release's whole manifest beside `forma-commit.txt`, which repeats its commit and lists 60 packages Locali doesn't
  read; settling a package's difference only on the findings resting on it, which needs a map from each rule to the
  packages it calls; releasing `1.0.0-rc.1` first and checking each package in `1.1.0`, after `1.0.0`.

- **Applies to:** [request 4](requests.md#4-a-run-checks-each-localization-package-it-bundles-not-the-core-alone)

- **Review:**
  - The maintainer approved the design Locali's session proposed the same day for request 4, and chose that Locali's
    next release, `1.0.0-rc.1`, waits for it.
  - Amended the same day by Locali's session, filling a case the design left open: a build also targets the version
    the Forma source it compiles stamps, so a build against Forma's `dev` reads Forma's own projects fully.

- **Supersedes:** in part [D12](#d12-one-reader-of-the-format-at-a-forma-release-locali-names): its matching versions

## D35. A session removes Locali's leftovers as it starts

*December 23, 2026 · Decided by the maintainer, on the list of Locali's first run of `Remove-Leftover`, with
`-WhatIf` · Accepted · In force*

- **Decision:** the leftovers the first run listed are removed, and from then on a session runs `Remove-Leftover`
  without `-WhatIf` as it starts.
  - The first run listed 246 items in the main working tree's `.sandbox`, and no branch, worktree or fault: gate and
    lint logs, probes, scratch files, test runs' temporary folders, copies of other projects and executed drafts.
    Nothing in any of them had been written for seven days, and nothing kept them.
  - The run that removed them removed 284: 38 more of the same kinds had passed the seven days since the listing.
  - Locali keeps no item with a `.keep` file, holds no linked worktree and locks no worktree slot.
- **Why:** Dev-Workflows' `1.0.0-rc.4` has a project's first run list its leftovers with `-WhatIf`, as its
  [Leftovers](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.4/docs/agents.md#leftovers) sets out, and
  has a session run without it only once the decision record holds the maintainer's word on that list. Every later
  run then needs no ask.
- **Alternatives:** marking any of the items kept, since no work needs one.


## D36. Locali takes Dev-Workflows' rc.6 and the documentation standard now

*December 25, 2026 · Decided by the maintainer, who had every project take Dev-Workflows' `1.0.0-rc.6` once its current
work ends, and gave Locali's take, which no session of its own carries, to Dev-Workflows' session · Accepted ·
Superseded in part on December 30, 2026, by [D38](#d38-locali-takes-dev-workflows-rc11-its-records-form-and-a-check-map):
where its decision record, requests and examples design sit, and its gate as one part*

- **Decision:** Locali takes Dev-Workflows' `1.0.0-rc.6` from `1.0.0-rc.4`, whole, in a commit of its own, and adopts
  the documentation standard in that commit, as
  [Adopting it](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.6/docs/records.md#adopting-it) sets out.
  - Its decision record and requests sit at the root, as `DECISIONS.md` and `REQUESTS.md`, and the examples design in
    `docs/accepted/`, which [D19](#d19-examples-that-prove-the-extension-points-held-to-localis-exact-report) approved.
  - [The roadmap](roadmap.md) replaces the
    [features status](https://github.com/FormaUI/Locali/blob/63a394904f51204fb7437288e7bfdb6e84d6fd65/docs/features-status.md),
    which keeps each feature's history at its last commit. Each of Locali's releases is a row, with the model
    time `Measure-WorkTime` gives between its tags, and each piece of work the features status left open whose state
    no record settles reads *Unknown*.
  - The README is pinned, since the package ships it, and links into the repository at the release being made, the
    version the tool's project declares. The documents' check, `build.ps1 -Part Documents` and CI's documents job, names
    that release and the README.
  - A push to `candidate` still runs the whole gate. Locali's gate is one part, which every change reaches, so the
    reach a push to `candidate` would work out gives the whole gate either way.
- **Why:** the maintainer holds every project to one standard, and a project adopts it in the commit that takes its
  first release from `1.0.0-rc.5` on.
- **Alternatives:** taking it much later, as the maintainer first left Locali; calling `actions/reach` on a push to
  `candidate`, which adds a step and changes nothing while the gate is one part.

## D37. The gates turn off the .NET CLI's telemetry

*December 23, 2026 · Decided by the maintainer · Accepted · In force*

- **Decision:** `build.ps1` sets `DOTNET_CLI_TELEMETRY_OPTOUT` to `1` as it starts, and `checks.yml` sets it for each
  job, so no process a gate starts reports its use to Microsoft.
- **Why:** the README states that a run connects to nothing but nuget.org, and the .NET CLI sends its telemetry unless
  told not to.
- **Alternatives:** setting it on each machine, which leaves a machine and CI's runners that don't set it reporting.

## D38. Locali takes Dev-Workflows' rc.11, its records' form and a check map

*December 30, 2026 · Decided by the maintainer, who asked Locali's session to take Dev-Workflows' `1.0.0-rc.11`, and chose
that the package's individual versions follow it in a commit of their own · Accepted · In force*

- **Decision:** Locali takes Dev-Workflows' `1.0.0-rc.11` from `1.0.0-rc.6`, whole, in a commit of its own, as
  [Taking a release](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/docs/requesting.md#taking-a-release)
  sets out.
  - Its records take the form the release's check holds them to. The decision record and the requests sit in `docs/`,
    as `docs/decisions.md` and `docs/requests.md`, and the examples design in `docs/proposals/`. The README opens with
    First use and Example, and ends with Project, which links the four records.
  - The requests Locali files and those other projects file with it share one numbering from 6, since a request's
    heading is its number. The requests Locali filed before keep their names, L1 to L7.
  - CI's plan job decides whether the nightly run checks its commit through `actions/schedule-plan`, in place of
    `actions/reach`.
  - A change lands through `Complete-Landing`, which runs the affected set its check map, `.config/checks.json`,
    computes, and CI runs on no integration branch. The map's checks are `build.ps1`'s Documents, Code, Lint, Package
    and Examples parts, in that order, then the Linux check, which `-Linux` makes. The Lint and Package parts are new,
    so the map can run each alone, and `-Full` runs Lint as well, since CI's full gate lints Forma.
  - The Linux check runs the Code, Lint, Examples and Package parts with `-Linux`, as CI's Linux job runs them. Every
    change to `src`, `tests` or `examples` reaches it, since what can differ by platform can't be told by its path.
  - The sibling Forma's commit and its changes, and the SDK's version, are part of each pass's configuration, since
    every check but Documents builds against the sibling, which sits outside the repository.
  - The full gate's disk budget is 3 GB, and the fast gate's stays 1 GB. The Linux check, the full gate's parts in a
    container, took 2343 MB, most of it Forma's packages that the lint restores, where the 1 GB was measured over the
    code part alone.
  - The package's individual versions, with its release manifest, are taken up in a commit of their own before
    Locali's next release.
- **Why:** the maintainer asked for the take. The release's check fails a record in another form, its landing reads a
  check map and refuses a project without one, and its release check reads a release manifest from the packages.
- **Alternatives:**
  - One Linux check for the code alone and another for the examples and the package, which builds the copy from
    nothing twice for a change to `src`.
  - The README, `LICENSE` and `NOTICE` reaching the Linux check as they reach the Package check. The package holds
    them as they are, so no platform changes them.
  - The Release part in the map. It holds a release to the Forma release it records, which holds only while a release
    is made, so CI runs it on a push to `candidate` alone.
  - The package's individual versions in the take's commit, which would add hours of work, most of it verifiable in CI
    alone, to a commit that converts the records.
  - A package cache of its own for the lint's restore of Forma, outside the 1 GB, which keeps a second cache and a
    second number for what the full gate takes.
  - The lint left out of the Linux check, which leaves CI alone to run a check the machine can run.
- **Review:**
  - The map selects at least what Locali's own rules did before it. They ran the documents alone for a change to the
    documents, the fast gate for one to the source, the tests or the build, the full gate for one to what the package
    holds, the lint and the examples for one to what a rule reports, and `-Linux` for one to what can differ by
    platform. The map runs each of those wherever its paths reach, and the Linux check for every change to the source,
    the tests or the examples.
  - Its run on the take's commit took 5 s for Documents, 4 min for Code, 2 min for Lint, 51 s for Package, 6 min for
    Examples and 18 min for Linux, 31 min in all. A change to the source runs them all, where the fast gate alone,
    Documents and Code, took 4 min.
  - In that run's Linux check, anonymous memory peaked at 2134 MB of the 4 GB budget, sampled every 10 s. The
    container's own peak counts its page cache, so it reads the limit itself.
- **Supersedes:** in part [D36](#d36-locali-takes-dev-workflows-rc6-and-the-documentation-standard-now): where its
  decision record, requests and examples design sit, and its gate as one part, which every change reaches

## D39. Locali's package takes its version from the comparison pass, and every release publishes it

*December 30, 2026 · Decided by Locali's session, carrying out the individual versions [D38](#d38-locali-takes-dev-workflows-rc11-its-records-form-and-a-check-map)
placed before the next release · Accepted · In force*

- **Decision:** Locali takes up Dev-Workflows' individual package versions, as their
  [adoption](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/docs/proposals/package-versions-design.md#a-project-that-publishes-packages)
  sets out.
  - CI's Linux full gate runs Dev-Workflows' comparison pass before the gate's parts. It packs the tool twice at the
    comparison version, holds the two builds to each other, and decides the package's version. Each build packs under
    an artifacts path of its own, so it compiles Forma's projects too, which otherwise build in the sibling checkout
    and would reach the second build already built. The Package part packs the tool at that version through the
    versions file Dev-Workflows writes, which `build.ps1 -PackageProperties` gives the pack, and the release manifest
    is written beside the package.
  - The package keeps the product version in its files, so every release publishes it. The engine embeds
    `forma-targets.json`, whose last line names the release, and `build.ps1 -Part Release` holds that line to Locali's
    version.
  - A host upgrades with `dotnet tool update`, which the README's *First use* gives. `Update-ProductRelease` never
    changes a tool manifest, where a host pins Locali, so the README points no host at it.
  - The comparison pass runs in CI alone, since the design takes fingerprints only in a full gate on the platform and
    the SDK the project pins. The machine's gates pack the tool at the version Locali declares.
- **Why:** Dev-Workflows' release check holds every release with packages but an alpha to its release manifest, so
  Locali's next release needs one, as D38 decided.
- **Alternatives:**
  - A package whose files carry no release's version, so a release that changes nothing the tool ships carries it
    forward. That release would publish no tool at its own version, and the Package part's install check would take
    the published package from nuget.org.
  - The README pointing hosts at `Update-ProductRelease`, as the adoption lists, which leaves a tool manifest as it
    is.
  - The comparison pass in `build.ps1`'s Package part on the machine, whose fingerprints the design never compares.
  - Each build packing in place, where its Forma assemblies come from the sibling checkout's shared outputs and the two
    builds hold only Locali's own assemblies to each other.
- **Review:**
  - At a commit declaring 1.0.0-rc.2, the pass decided the package at 1.0.0-rc.2 against 1.0.0-rc.1, whose release
    holds no manifest. The Package part packed and verified the tool at that version, and the release manifest listed
    it. A probe on the machine and CI's Linux full gate gave the same result.
  - At the commit declaring 1.0.0-rc.1, which is released, CI's pass decided nothing. The gate packed the tool at
    1.0.0-rc.1 and wrote no manifest.
  - Each comparison build compiled under its own artifacts path all seven projects it takes, the six whose assemblies
    the package holds among them, and the two fingerprints agreed. Those assemblies differ from builds in place in the
    PDB paths they record. The engine also differs in the names of the Regex generator's file-local types, which hash
    the path of the file generated under `obj`.
  - A pack at a version other than the declared one, as a carried-forward tool gets, fails the Package part naming the
    line `forma-targets.json` needs. It failed before on a package file it couldn't find.
  - The pass took 42 to 68 s of CI's Linux full gate.

## Decisions by area

### Vocabulary

- [D2. "Callsite" is one word](#d2-callsite-is-one-word)
- [D1. One vocabulary: localization](#d1-one-vocabulary-localization)

### What Locali checks

- [D6. Locali follows a lookup itself, and never asks code to adapt](#d6-locali-follows-a-lookup-itself-and-never-asks-code-to-adapt)
- [D5. Locali checks the source it's given](#d5-locali-checks-the-source-its-given)
- [D4. Locali reads every language the runtime serves](#d4-locali-reads-every-language-the-runtime-serves)

### Locale files and formats

- [D27. A locale file the build compiles is reported](#d27-a-locale-file-the-build-compiles-is-reported)
- [D24. A file the build compiles into a resource is no locale file](#d24-a-file-the-build-compiles-into-a-resource-is-no-locale-file)
- [D23. A file no format reads, of every format the run knows](#d23-a-file-no-format-reads-of-every-format-the-run-knows)
- [D22. An ICU expression is reported where it's written](#d22-an-icu-expression-is-reported-where-its-written)
- [D21. An application reads the locale packs its build records](#d21-an-application-reads-the-locale-packs-its-build-records)
- [D18. Every format a project's build gives, each file through its own](#d18-every-format-a-projects-build-gives-each-file-through-its-own)
- [D14. Each file read through the formats of the build that reads it](#d14-each-file-read-through-the-formats-of-the-build-that-reads-it)
- [D3. A reserved key is `$` and one lowercase word](#d3-a-reserved-key-is--and-one-lowercase-word)

### Lookups and the compilation

- [D31. A run compiles an F# reference no build has written](#d31-a-run-compiles-an-f-reference-no-build-has-written)
- [D29. Forma's adapter answers each application apart](#d29-formas-adapter-answers-each-application-apart)
- [D28. Forma's adapter registered after Microsoft's localization is reported](#d28-formas-adapter-registered-after-microsofts-localization-is-reported)
- [D25. The compilation holds the sources a build gives the compiler](#d25-the-compilation-holds-the-sources-a-build-gives-the-compiler)

### What a run reports and discloses

- [D32. A lookup on a project the run doesn't read counts unchecked](#d32-a-lookup-on-a-project-the-run-doesnt-read-counts-unchecked)
- [D30. A reference the loading build leaves out is reported](#d30-a-reference-the-loading-build-leaves-out-is-reported)
- [D26. A run never narrows its analysis silently](#d26-a-run-never-narrows-its-analysis-silently)
- [D20. A project whose code the run doesn't read is disclosed](#d20-a-project-whose-code-the-run-doesnt-read-is-disclosed)
- [D13. Only a diagnostic fails a run](#d13-only-a-diagnostic-fails-a-run)

### Forma's runtime and the examples

- [D34. Each package Locali bundles checked at its own version](#d34-each-package-locali-bundles-checked-at-its-own-version)
- [D19. Examples that prove the extension points, held to Locali's exact report](#d19-examples-that-prove-the-extension-points-held-to-localis-exact-report)
- [D12. One reader of the format, at a Forma release Locali names](#d12-one-reader-of-the-format-at-a-forma-release-locali-names)
- [D11. Forma's runtime at a pinned commit](#d11-formas-runtime-at-a-pinned-commit)

### The repository, the package and releases

- [D39. Locali's package takes its version from the comparison pass, and every release publishes it](#d39-localis-package-takes-its-version-from-the-comparison-pass-and-every-release-publishes-it)
- [D38. Locali takes Dev-Workflows' rc.11, its records' form and a check map](#d38-locali-takes-dev-workflows-rc11-its-records-form-and-a-check-map)
- [D37. The gates turn off the .NET CLI's telemetry](#d37-the-gates-turn-off-the-net-clis-telemetry)
- [D36. Locali takes Dev-Workflows' rc.6 and the documentation standard now](#d36-locali-takes-dev-workflows-rc6-and-the-documentation-standard-now)
- [D35. A session removes Locali's leftovers as it starts](#d35-a-session-removes-localis-leftovers-as-it-starts)
- [D33. Locali takes Dev-Workflows' rc.3 once Forma releases 1.0.0-rc.1](#d33-locali-takes-dev-workflows-rc3-once-forma-releases-100-rc1)
- [D16. The licenses name `legal@alonsoft.net`](#d16-the-licenses-name-legalalonsoftnet)
- [D10. A release tag is `v` and the version](#d10-a-release-tag-is-v-and-the-version)
- [D9. The published contact is `eyal@formaui.net`](#d9-the-published-contact-is-eyalformauinet)
- [D8. The package is `formaui-net.Locali`](#d8-the-package-is-formaui-netlocali)
- [D7. Each repository is responsible for itself](#d7-each-repository-is-responsible-for-itself)
