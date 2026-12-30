# Changelog

[Roadmap](docs/roadmap.md) · [Decisions](docs/decisions.md)

## `1.0.0-rc.1`

*December 22, 2026*

### Added features

- **[LOC0125](docs/linting-rules.md#loc0125--a-value-that-is-neither-text-nor-null)**, an error, reports an entry given a
  value that is neither text nor null, a number, `true` or `false`, or an array, as the runtime refuses the file.
- **The JSON report** names the Forma release whose localization runtime Locali targets, as `localizationRuntime`, and the
  version it targets of each package it bundles, as `localizationPackages`. It lists under `runtimeCompatibility` each
  project's reference to the runtime's core, with its `packages`, each package Locali bundles that the project takes,
  and how each stands to the version Locali targets. A line after the summary counts the projects at the versions Locali
  targets that take a package from its source or as a bare assembly, which Locali can't hold to a release.
- **`--strict-runtime` holds every project to the versions Locali targets:** each package a project takes at another
  version is [LOC0030](docs/linting-rules.md#loc0030--a-runtime-locali-does-not-target), an error, naming the release
  of Locali that targets every version the project takes where Locali records one.
- **`--verbose` lists before the summary each item a line after it counts:** each unchecked lookup and each inconclusive
  finding at its position, and each project read from its built assembly, compiled from source, on another version
  of the runtime or unverified, by its path, as [Output](README.md#output) shows. The run's outcome is the same.
- **[LOC0126](docs/linting-rules.md#loc0126--a-finding-no-rule-names)** reports, in the format's own words, what a file's
  format finds wrong with it that no rule of this release names: an error where the runtime refuses the file for it,
  and a warning where the runtime reads the file regardless.
- **A project's locale files are read through every format its build gives** through Forma's `GetLocaleFileFormats`
  target, each file through the one whose extension its name ends with, as
  [D18](docs/decisions.md#d18-every-format-a-projects-build-gives-each-file-through-its-own) decides and
  [Each project's formats](docs/linting-rules.md#each-projects-formats) sets out. A project on Forma's runtime
  `1.0.0-preview.31` or earlier, or compiling against none, reads its `.json` files as before. A project on a later
  runtime whose build gives no format has no locale file, and one whose build can't say its formats, as one loaded
  without its restore output, one whose `GetLocaleFileFormats` didn't succeed or one that would not load, has its files
  left unread, with the first error its build reported, where it reported one, named as the reason. A file whose name
  ends with no extension of the project's formats, matched as written, as the build matches it, is not one of its
  locale files.
- **[LOC0129](docs/linting-rules.md#loc0129--a-locale-file-the-build-compiles)**, a warning, reports a file carrying the
  marker of a format the run knows that its project's build compiles into a binary resource, as the SDK compiles a
  `.resx` file a project's own `EmbeddedResource` item takes, or, on Forma's `1.0.0-preview.31` or earlier, one outside
  `.locales`, so no runtime reads it, as
  [D27](docs/decisions.md#d27-a-locale-file-the-build-compiles-is-reported) decides. Remove the file from the
  project's `EmbeddedResource` items, and Forma's build embeds it as written.
- **[LOC0220](docs/linting-rules.md#loc0220--formas-adapter-registered-after-microsofts-localization)**, a warning,
  reports a call to `AddFormaStringLocalizerAdapter` that runs after a call of Microsoft's registering its localizer
  factory on the same service collection, which registers nothing, as
  [D28](docs/decisions.md#d28-formas-adapter-registered-after-microsofts-localization-is-reported) decides.
- **An F# project's build is asked for its formats too,** so its locale files are read through them, and through the
  formats of each application referencing it, while its callsites go unread. A lookup in C# or Visual Basic on one of
  its types is checked against its locale files, and a locale pack's file naming its assembly is resolved to it, so
  [LOC0024](docs/linting-rules.md#loc0024--a-pack-file-names-an-assembly-the-solution-does-not-have) checks a pack in
  a solution holding an F# project. Where no build has written the F# project's assembly, the SDK's F# compiler
  writes its reference assembly into a temporary folder for the run, where every reference and source file it names
  is on disk, as [D31](docs/decisions.md#d31-a-run-compiles-an-f-reference-no-build-has-written) decides, so the
  projects referencing it compile; where the compiler fails, the lookups on its types go unchecked under `notCompiled`.
  An F# project is held to the runtime Locali targets, and one loaded without its restore output is
  [LOC0216](docs/linting-rules.md#loc0216--a-project-was-not-restored), as a C# or Visual Basic project is. `--path`
  accepts a `.fsproj`.
- **[LOC0127](docs/linting-rules.md#loc0127--a-locale-file-no-format-reads)**, a warning, reports a file of a format the
  run knows carrying `$localization` in a project whose runtime reads only the formats its build records, as one later
  than `1.0.0-preview.31` does, and whose build gives no format for its extension, which the build embeds nowhere and
  no runtime reads, as [D23](docs/decisions.md#d23-a-file-no-format-reads-of-every-format-the-run-knows) decides. The
  run knows Forma's JSON format and each format a build of the run gives, by the extension and the marker its
  declaration writes. Reference the format's package with its build assets to read it.
- **A format the tool doesn't carry** is loaded from the runtime assembly the project's build copies, in a load context of
  its own, and the project's files are read through it, as
  [D14](docs/decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) decides: the run finds
  the files of its extension, answers the project's lookups from them and holds them to its `localeSources` line. A
  run given a directory loads a project whose `.locales` folder holds a file of another extension, so its format tells
  whether that file is one of its locale files. The backend's dependencies load from the assemblies the project's build
  runs: each reference's runtime assembly, each file the build copies beside the application, and each assembly of
  another shared framework it references, as ASP.NET Core's. A project on another version of Forma's localization core
  isn't read through such a format.
  [LOC0031](docs/linting-rules.md#loc0031--a-format-with-no-runtime-assembly), an error, reports a format whose runtime
  assembly isn't on disk, and [LOC0033](docs/linting-rules.md#loc0033--a-format-that-cant-be-used), an error, one the
  run can't use, Forma's JSON declared for another extension among them, or a file such a format fails reading or
  inspecting, by throwing or by returning what can't be read, which the run leaves unread rather than stopping.
- **A restored project whose files the run doesn't read with no diagnostic saying so,** as one on another version of the
  runtime whose format the tool doesn't carry, is a notice, which never fails a run. The summary counts those projects
  and each locale file the run left unread, `--verbose` lists each with why, and the JSON report's `formats` lists, for
  each project, each format it was read through, the version resolved and run, and the files read and left unread. A
  file of a locale pack the reading doesn't reach that no format of the reading reads is listed under a reading of no
  format, as [Rules](docs/linting-rules.md#each-projects-formats) sets out.
- **[LOC0128](docs/linting-rules.md#loc0128--a-locale-pack-the-applications-build-doesnt-record)**, an error, reports an
  application referencing a locale pack, as a project or a package, that its build doesn't record, which its runtime
  never reads. The run reads the application without the pack, as its runtime does, and lists the pack's files unread
  in its reading, as [D21](docs/decisions.md#d21-an-application-reads-the-locale-packs-its-build-records) decides. A
  pack's package records the pack through its build file, and from Forma's `1.0.0-preview.32` the application's build
  records a pack it references as a project.
- **A run lists each project whose code it doesn't read,** an F# project or one whose build never reached its compiler,
  as one whose lookups went unfound and unchecked: counted after the console's summary, each listed under
  `--verbose`, and under `projectsWithUnreadCode` in the report, as
  [D20](docs/decisions.md#d20-a-project-whose-code-the-run-doesnt-read-is-disclosed) decides. The list never fails a
  run.
- **[Examples](examples/README.md)** show the ways Forma's localization extends, each a solution that builds and runs on
  its own, with Locali's report over it and over each misstep its README describes. The
  [YAML example](examples/Yaml/README.md) reads a third party's locale file format, reaching a store through its
  catalog library and a locale pack, and the [RESX example](examples/Resx/README.md) reads locale files of an
  extension the SDK compiles, in an application written against Microsoft's `IStringLocalizer` that Forma's adapter
  answers. The [F# example](examples/FSharp/README.md) checks a C# application's lookups on the types of an F#
  library against the library's YAML files.

### Changed behavior

- **Locali targets Forma's localization runtime `1.0.0-rc.1`,** whose parser, plural rules and schema its rules
  call.
- **[LOC0200](docs/linting-rules.md#loc0200--a-plural-expression-reads-a-name-nothing-supplies)** says the lookup throws,
  as it does from Forma's `1.0.0-rc.1`, where the count read as zero.
- **[LOC0109](docs/linting-rules.md#loc0109--a-text-fills-a-hole-its-key-does-not-name)** says that a text whose plural
  expression counts a name its key doesn't name gives way to the key's own text, as it does from Forma's `1.0.0-rc.1`,
  rather than that it renders as written.
- **LOC0109** says that a text whose gender expression reads a name its key doesn't name renders the expression's `other`
  field, rather than that it renders as written.
- **A locale file whose `$localization` entry doesn't parse,** [LOC0103](docs/linting-rules.md#loc0103--malformed-metadata),
  is still checked by the rules on its entries, LOC0111, LOC0115 and LOC0116 among them.
- **A run checks the version of each package of Forma's localization runtime Locali bundles,**
  `formaui-net.Framework.Culture`, `formaui-net.Framework.Events`, `formaui-net.Framework.Localization` and
  `formaui-net.Framework.Localization.Json`, against the version Locali targets of it, which each line of
  `forma-targets.json` lists as `packages`, as [request 4](docs/requests.md#4-a-run-checks-each-localization-package-it-bundles-not-the-core-alone)
  asked and [D34](docs/decisions.md#d34-each-package-locali-bundles-checked-at-its-own-version) decides.
- **A run over a project that takes a package of Forma's localization runtime at another version** than the one Locali
  targets of it says so once for each package and version, naming the release of Locali that targets the versions the
  projects take where Locali records one, and fails for none of it.
  A finding there that rests on what Locali's runtime doesn't define, such as a reserved entry, a metadata field or
  an expression's keyword of a later version, is inconclusive: the summary counts them, and the JSON report lists
  them for each project under `inconclusive`, with each project's `analysis`, as
  [Projects on another version of the runtime](docs/linting-rules.md#projects-on-another-version-of-the-runtime)
  sets out. Every other finding is reported as before.
- **An `ignoreDiagnostics` line naming a rule Locali has retired** is an obsolete notice rather than
  [LOC0021](docs/linting-rules.md#loc0021--an-entry-applied-to-nothing): the console writes it as
  `path(line,col): obsolete: message`, the JSON report lists it under `obsolete`, and it never fails a run, so a gate
  at `--severity warning` passes until its host deletes the name, as
  [the linting configuration](docs/linting-rules.md#linting-configuration-loc0020loc0099) sets out.
- **A locale file is read through the runtime's own format,** which inspects it with the parser the runtime reads it
  with, in place of a JSON reader of Locali's own, as
  [D12](docs/decisions.md#d12-one-reader-of-the-format-at-a-forma-release-locali-names) decides. A rule reporting what
  the runtime refuses a file for reports exactly what the format finds, where the format places it: JSON that doesn't
  read is [LOC0100](docs/linting-rules.md#loc0100--not-readable-json) where parsing stops rather than at the file's
  start, a value after the file's object is LOC0100 at that value, and a `$shared` that isn't an object is
  [LOC0116](docs/linting-rules.md#loc0116--a-malformed-shared-entry) at its value.
- **A `SchemaVersion` that isn't three numbers,** such as `1.0`, is
  [LOC0106](docs/linting-rules.md#loc0106--a-schema-this-build-does-not-define) as an error rather than a warning, as
  the runtime refuses it.
- **A key shaped like a reserved entry given a value that is neither text nor null** is
  [LOC0125](docs/linting-rules.md#loc0125--a-value-that-is-neither-text-nor-null) as well as LOC0115.
- **A file the project's build compiles into a binary resource,** as the SDK compiles a designer's
  `Properties/Resources.he.resx`, is not one of its locale files and reaches no application's reading, as
  [D24](docs/decisions.md#d24-a-file-the-build-compiles-into-a-resource-is-no-locale-file) decides, since the build
  embeds the compiled stream in its place.
- **The build loading a project runs the SDK's `ResGen`,** so a lookup reading the class the SDK generates for a
  designer's `.resx` file, `Resources.SupportAddress`, compiles and is checked, as
  [D25](docs/decisions.md#d25-the-compilation-holds-the-sources-a-build-gives-the-compiler) decides. The step writes
  what a build writes under the project's intermediate folder, and a resource the SDK can't compile fails the
  project's load as it fails its build.
- **A run never narrows what it checks without saying so,** as
  [D26](docs/decisions.md#d26-a-run-never-narrows-its-analysis-silently) decides. A lookup the compilation can't bind,
  which went uncounted, counts as unchecked under the reason `notCompiled`, naming the compiler's error. A lookup
  reading a type the compilation can't bind counts under `notCompiled` too, naming the type, where it counted as one
  whose path ended in code the flow doesn't read. A lookup through `IStringLocalizer` whose key is anything but text,
  which went uncounted, counts as unchecked under `keyNotWritten` where Forma's adapter answers it. The build loading a
  project reports a reference it can't resolve as a build does, where it left the reference out without a word. A
  project whose loading build reports an error, or leaves out a reference it can't resolve, as
  [D30](docs/decisions.md#d30-a-reference-the-loading-build-leaves-out-is-reported) decides, is
  [LOC0035](docs/linting-rules.md#loc0035--a-project-whose-loading-build-reported-an-error), a warning, which the
  summary counts and the JSON report lists under `loadingBuildErrors` whatever `--severity` filters. A lookup on a
  type of a project lying beyond the folder or the one file the run reads, or excluded from it, as a library beside
  the application a run was given, counts unchecked under `unreadProject`, naming the project, as
  [D32](docs/decisions.md#d32-a-lookup-on-a-project-the-run-doesnt-read-counts-unchecked) decides, where it counted
  as checked against files the run never read, or under `unavailableEntries` where the library was built. A locale
  pack lying beyond the run is read as one whose files the run left unread, so a finding its entries could answer is
  inconclusive.
- **Forma's adapter answers a lookup through `IStringLocalizer`** where it answers in an application running the lookup,
  a project no other references with every project it references, rather than wherever the run registers it, as
  [D29](docs/decisions.md#d29-formas-adapter-answers-each-application-apart) decides. Where the run can't tell which
  call registers first, the lookup counts as unchecked under `adapterUnknown`, naming Microsoft's call, where it went
  uncounted. Microsoft's calls registering its localizer factory are `AddLocalization`, and `AddViewLocalization`,
  `AddMvcLocalization` and `AddDataAnnotationsLocalization` on an MVC builder, so `UseRequestLocalization`,
  `AddRequestLocalization` and an application's own call no longer count. A call chained on the adapter's runs after
  it, and a call that may not run, or one followed by a call removing or replacing a registration, settles no order.
- **A finding that an entry or a type's localization is missing,** under
  [LOC0119](docs/linting-rules.md#loc0119--a-type-answered-in-one-culture-family-and-left-out-of-another),
  [LOC0207](docs/linting-rules.md#loc0207--a-key-is-not-answered-in-a-culture-its-type-is-localized-in) or
  [LOC0217](docs/linting-rules.md#loc0217--a-type-lookups-read-is-localized-in-no-culture), is inconclusive where a
  locale file the run left unread may supply it, such as one a format throws reading, in a culture the finding
  concerns, as [Rules](docs/linting-rules.md#each-projects-formats) sets out. The summary counts such findings apart,
  `--verbose` lists each, and a lookup such a file may answer, or one of a type whose files the run read none of, counts
  in the report's coverage as short of fully checked, for `unavailableFormat`.
- **A library or a locale pack that an application of the run references** is read through the application's formats,
  its files and its lookups alike, as its runtime reads them, rather than through the library's own, as
  [D14](docs/decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) decides. A library's
  locale files there are those of the files its build hands the application that the application's formats read: the
  files of the library's own formats and each it embeds by name. A file of another format it copies beside the
  application is listed unread. A library that applications read through different formats is read in each of their
  readings, and a finding that holds in only some ends naming the applications it holds in, as "This holds for
  'Contoso.App'.".
- **[LOC0110](docs/linting-rules.md#loc0110--a-text-writes-something-shaped-like-a-hole-the-runtime-cannot-read) in a
  text and [LOC0206](docs/linting-rules.md#loc0206--a-key-writes-text-shaped-like-a-hole-the-runtime-cannot-read) in a
  key** report an ICU MessageFormat expression, `{Count, plural, one {…} other {…}}`, which the runtime renders as
  written, naming Forma's form for it, as
  [D22](docs/decisions.md#d22-an-icu-expression-is-reported-where-its-written) decides.

### Fixed issues

- **A `localeSources` line** written for a project that a solution in the same folder builds is no longer
  [LOC0021](docs/linting-rules.md#loc0021--an-entry-applied-to-nothing) in a run of another solution there that doesn't
  list the project, as an `ignoreDiagnostics` line for it already wasn't.
- **A locale file writing anything but a comment after its object** is
  [LOC0100](docs/linting-rules.md#loc0100--not-readable-json), as the runtime refuses it.
- **Of two `$localization` entries in a file, the rules on its metadata** check the last, which the runtime reads, rather
  than the first.
- **An empty section inside `$shared`** is
  [LOC0116](docs/linting-rules.md#loc0116--a-malformed-shared-entry), and an empty section named like a reserved entry
  is [LOC0115](docs/linting-rules.md#loc0115--a-key-shaped-like-a-reserved-entry-the-runtime-does-not-define), as the
  runtime refuses both. Each section either rule reports is reported at its own key, rather than at its first entry.
- **[LOC0110](docs/linting-rules.md#loc0110--a-text-writes-something-shaped-like-a-hole-the-runtime-cannot-read)** leaves
  a composite key's placeholder alone in its text, the `{0}` of `Total: {0:N2}`, which Forma's adapter for Microsoft's
  `IStringLocalizer` fills with `string.Format`.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 20 | The changes `1.0.0-rc.1` released, rows 21 and 22 among them | [The examples design](docs/proposals/examples-design.md) | 31.5 h |
| 21 | A backend's files read through Forma's build | | 1 h |
| 22 | The examples gate at the Forma commit CI pins | | 0.3 h |
| | **Total** | | **31.5 h** |

## `1.0.0-preview.29`

*December 3, 2026*

### Added features

- **A line after the summary** counts the referenced projects read from their built assembly, and another those compiled
  from source, and the JSON report lists each under `referencesReadFromBuiltAssembly` and
  `referencesCompiledFromSource`.

### Performance improvements

- **A referenced project whose reference assembly is missing** from where the run's design-time build looks for it is read
  from the assembly its build wrote, before it is compiled from source. A host whose design-time builds keep their
  intermediate files apart from its build's lints at the speed of a built tree, without a property of its own to send
  them back.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 19 | The changes `1.0.0-preview.29` released | | 0.3 h |
| | **Total** | | **0.3 h** |

## `1.0.0-preview.28`

*November 23, 2026*

### Fixed issues

- **A glob in `.locali.json`** that can match a file outside what the run reads, the folder of the solution or project it
  was given, the directory or the one file, is no longer LOC0021 for matching nothing, and a hint naming an assembly
  the run neither builds nor references is LOC0021 only in a run reading the configuration's whole folder. A gate
  linting one project at a time, or a solution in a folder below the configuration's, no longer hears of the entries
  written for the rest of the tree.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 18 | The changes `1.0.0-preview.28` released | | 0.3 h |
| | **Total** | | **0.3 h** |

## `1.0.0-preview.27`

*November 23, 2026*

### Changed behavior

- **A run given a solution or a project** reads the files of the projects it loads, those each is the nearest project above
  and those each compiles or embeds, rather than every file in the solution's folder. A sandbox beside the projects, a
  throwaway project in it, or a project the solution does not list goes unread, so a malformed experiment there no
  longer fails the run on the one machine that keeps it, and LOC0026 no longer reports a `.locali.json` there. A run
  given a directory still reads every file beneath it.

### Fixed issues

- **An `excludeFiles` glob in `.locali.json` that matches no file** is no longer LOC0021, as an `--exclude` glob never was,
  so a configuration excluding a folder that exists on some machines alone, such as a sandbox, passes on every clone.
- **An empty glob in `.locali.json`'s `excludeFiles`, `ignoreDiagnostics` or `localeSources`** is LOC0020, and an empty
  value on the command line, as `--path ""` or `--exclude ""`, is refused as a missing one is, where either stopped the
  run before it reported anything.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 17 | The changes `1.0.0-preview.27` released | | 0.6 h |
| | **Total** | | **0.6 h** |

## `1.0.0-preview.26`

*November 20, 2026*

### Breaking changes

- **A lookup's values pair with the arguments its key's expressions name** as well as its holes, in the order
  each name first appears, as Forma's runtime pairs them since its `gender` expression. LOC0201 counts both, so
  `L["Found [$ [count] plural; …; $]", 1]` is right and a gendered key taking its gender and a name takes two values,
  and LOC0200 no longer reports an argument a value pairs with.
  - **Migration** — give a lookup a value for each argument its key's expressions name, in the order each name first
    appears.

### Added features

- **`gender` is a keyword the linter reads:** a field it does not define is LOC0203, an expression naming no argument is
  LOC0202's as a plural one is, and LOC0210 reads its fields. LOC0218 warns of a gender expression that omits `other`,
  which renders nothing for a gender its fields do not name, and LOC0219 reports a gender argument a lookup with no
  values never supplies, which always selects `other`. LOC0200 reports plural expressions alone.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 16 | The changes `1.0.0-preview.26` released | | 0.3 h |
| | **Total** | | **0.3 h** |

## `1.0.0-preview.25`

*November 17, 2026*

### Changed behavior

- **LOC0217 holds a type to entries of its own, as LOC0119 does.** A type that a `$shared` block above it reaches in one
  culture and nothing reaches in another is reported in the second, where the block's entries kept every rule silent
  before. A library's type that an application's files localize in some of the library's cultures is reported in the
  others, which no rule checked.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 15 | The changes `1.0.0-preview.25` released | | 0.5 h |
| | **Total** | | **0.5 h** |

## `1.0.0-preview.24`

*November 17, 2026*

### Added features

- **LOC0217** warns of a type lookups read that has no entries in any culture its assembly's locale files carry, once per
  type and culture at the first lookup reading it. Such a type was taken for one left unlocalized on purpose, so a new
  component whose section was never written rendered every key in the source language with no rule reporting it.

### Fixed issues

- **A lookup in a test project** is followed through the test's own registrations beside product code's. One reaching a
  locale factory the test registers itself, as a stub answering its keys does, is held to no type and counted unchecked,
  rather than to the type the host's factory would read for it, and a service is followed to the one implementation
  product code and the test register between them, so one the test registers otherwise than product code does has none.
  A lookup in product code never reads a test's registrations.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 14 | The changes `1.0.0-preview.24` released | | 0.7 h |
| | **Total** | | **0.7 h** |

## `1.0.0-preview.23`

*November 17, 2026*

### Breaking changes

- **LOC0208, LOC0214 and LOC0215 are retired,** LOC0208 at a library's public method included. A lookup the run
  could not check is no diagnostic: one writing its key as an expression, one taking its key from a parameter some call
  writes otherwise, and one from which no path reaches a type are counted unchecked, the console summary says how many,
  and the JSON report's `coverage.uncheckedLookups` lists each with its place, its reasons, `keyNotWritten` and
  `keyFromParameter` among them, and what kept it unchecked, naming for a library's public method the key hint that lets
  its consumers' runs check the calls they make. `coverage.lookups` counts those two kinds of key as well.
  - **Migration** — drop each `ignoreDiagnostics` line naming LOC0208, LOC0214 or LOC0215.

### Changed behavior

- **A linting configuration naming a retired rule in `ignoreDiagnostics`** is reported as LOC0021, a warning, rather than
  LOC0020, so a configuration written for an earlier release keeps its run passing until the line is dropped.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 13 | The changes `1.0.0-preview.23` released | | 0.3 h |
| | **Total** | | **0.3 h** |

## `1.0.0-preview.22`

*November 17, 2026*

### Breaking changes

- **`hints.packages` is gone.** A library's `.locali-hints.json` travels with its package: every run restoring the
  package reads it unasked, so an application deriving from a library's component is checked through the library's hints
  with nothing to write, and what is wrong in a package's file is reported as a warning, since the run cannot change it.
  A library's file, at its project or its package, names only the assemblies the library builds or ships, and LOC0028
  reports a hint for another.
  - **Migration** — remove `hints.packages` from `.locali.json`.

### Added features

- **A `localeKeys` hint** names a method that looks a parameter up as a key, every overload alike, and where the locale it
  reads comes from: a `locale` parameter or member, or a `typeParameter`. Where a project of the run builds the method,
  the hint is held to its body, LOC0029 reporting one the body does not bear out, and a hint it bears out answers for a
  library's consumers, so LOC0208 no longer reports a public helper's key as one they may write. Where the run only
  references the method, as an application restoring the library's package, every call to it is a lookup of its key,
  checked in that locale, followed through a method passing its own parameter on, and reported as LOC0208 where it is an
  expression.

### Changed behavior

- **A key a lookup takes from a parameter** is settled call by call through the method's paths, carrying what each call
  passes: a condition the call's constants decide, such as an empty or null test of the key or a flag it passes, is
  followed the way it goes, and one on anything but the key leaves the lookup reachable. A call the method returns from
  before the lookup, such as `Text("")` past `if (key.Length == 0) return key;`, is no longer checked as a key, and a
  key looked up past such a condition is checked at its calls in place of LOC0208, which stays where a condition on the
  key the flow cannot settle stands between a call and the lookup, or the method writes the parameter first.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 12 | The changes `1.0.0-preview.22` released | | 1 h |
| | **Total** | | **1 h** |

## `1.0.0-preview.21`

*November 17, 2026*

### Breaking changes

- **`[LocaleKey]` is no longer read.** A call to `LocalizableText.For<TSource>` is a lookup of its key in
  `TSource`'s entries because it is the runtime's own, read alike whether the runtime is a package or a project of the
  run, and a method of another type named `For` is not.
  - **Migration** — remove `[LocaleKey]` from a helper's parameter, which needs no marking.

### Added features

- **A key a lookup takes from a parameter of its own method** is checked at each call the run makes to the method that
  writes it as text, held to the type the lookup reads when that call reaches it and followed through calls passing it
  on, so a helper such as `string Label(string key) => L[key]` or a wrapper of `LocalizableText.For` needs no marking.
  LOC0208 reports it where a call writes it otherwise, where calls the run cannot see may write it, or where a call's
  text may not be what the lookup reads, as under a condition.
- **LOC0216** reports, as an error, a project referencing packages that was loaded without its restore output, whose
  packages' types went unread, in place of a run that reads clean while checking less than it would.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 11 | The changes `1.0.0-preview.21` released | | 0.7 h |
| | **Total** | | **0.7 h** |

## `1.0.0-preview.20`

*November 17, 2026*

### Breaking changes

- **`[LocaleSource]` is no longer read,** and LOC0214 reports a hinted member whose type member tells no type.
  - **Migration** — a hint states the relationship it carried.

### Added features

- **Hints state what the linter cannot read in the code:** `localeMembers` relates a member's locale to the type a member of
  the same instance returns. An application writes them under `hints` in `.locali.json`; a library keeps them in a
  `.locali-hints.json` at its project's root, read by every run building it, and ships it at its package's root, read
  where an application's `hints.packages` names the package. The flow is followed without hints first, so a hint is
  verified where it reaches the same type, set aside where it reaches another, and used where it reaches none, as over a
  compiled library; LOC0207 names the hint a finding rests on.
- **LOC0028** reports a hint naming a type, a member or a package that is not there or not of the kind the hint reads, and
  LOC0029 two hints relating one member to different type members, or a hint the flow contradicts.
- **LOC0207 holds a lookup through Microsoft's `IStringLocalizer<T>`** with a literal key to `T`'s entries where the run has
  Forma's adapter answer it, registering `AddFormaStringLocalizerAdapter` ahead of any of Microsoft's localization; no
  other rule reads such a lookup, since the localizer fills a composite key with `string.Format`.
- **LOC0215** reports, as a warning, a lookup writing its key in a localized project from which no path reaches a type its
  locale is read for, naming where a path ended.
- **The JSON report carries a `coverage` object:** how many lookups writing their keys were fully, partly or not checked,
  what established the types they were held to, and why the rest went unchecked.

### Changed behavior

- **LOC0207 reads a type's entries and cultures from the assembly declaring it,** as `Forma.Framework.Localization` reads
  them, rather than from the project holding the lookup, so a lookup reading a type of another project of the run is
  held to that project's files, a type sharing its full name with one of another assembly is held to its own, and a
  type no project of the run builds is left alone. An application's own files for that assembly still answer.
- **LOC0207 finds a lookup's type by following its locale back** to where `Forma.Framework.Localization` decided it, through
  locals, fields, properties, parameters at each call the run makes or as the container passes them to a constructor no
  code calls, constructors, lambdas, local functions, delegates, lazy values and calls to the implementation the run
  registers, so a helper or a model given a locale by its callers, and a component whose base reaches the registered
  factory through a context, are held to their types' files. A value typed `IStringLocale<T>` is followed further where
  a type of the run derives from `T`, since the contract is covariant. A locale from a factory the code builds itself, a
  service registered in a way the flow cannot read, and alternatives the flow cannot pair with the lookup are left
  unchecked.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 10 | The changes `1.0.0-preview.20` released | | 1.5 h |
| | **Total** | | **1.5 h** |

## `1.0.0-preview.19`

*November 16, 2026*

### Added features

- **LOC0214** reports, as a warning, a lookup through a member carrying `[LocaleSource]` whose named property's getter
  returns no type that could be read, in source or in compiled code, so its key went unchecked.

### Changed behavior

- **LOC0207 reads the property `[LocaleSource]` names in the compiled code** of the assembly the build runs where no
  project of the run builds it, as where an application takes `FormaComponentBase` from a package, so a component
  deriving from it is held to its own files where it was left unchecked. A getter that returns `typeof` of a type or
  the instance's `GetType()` in one straight run is read, from the referenced assembly or, where the compiler reads
  a reference assembly, from the one the build puts in its place.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 9 | The changes `1.0.0-preview.19` released | | 0.3 h |
| | **Total** | | **0.3 h** |

## `1.0.0-preview.18`

*November 16, 2026*

### Added features

- **LOC0207 holds a lookup through the unbound `IStringLocale`** made through a member carrying `[LocaleSource]`, as
  `FormaComponentBase.L` is, to the type the property it names returns for each type of instance running the
  lookup: `typeof(X)` names `X`, and `GetType()` the instance's own type. A property another project of the run
  builds is read in that project's source, so a component deriving from `FormaComponentBase` is held to its own
  files where it was left unchecked.

### Fixed issues

- **LOC0119 and LOC0207** read an application's types from its files named for its own assembly too, as
  `Forma.Framework.Localization` reads them, rather than from its other files and its packs alone, so a key or a
  culture such a file answers is no longer reported as missing.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 8 | The changes `1.0.0-preview.18` released | | 0.3 h |
| | **Total** | | **0.3 h** |

## `1.0.0-preview.17`

*November 16, 2026*

### Added features

- **LOC0123** reports, as a warning, a part of the name a locale file is embedded under that is a culture other than the
  file's own and names no type, namespace or assembly the run knows, as `he` is in `.locales/es/he.json`, which the
  runtime reads as Spanish entries for a namespace `he`.

### Changed behavior

- **A project's files are read by the names the build now embeds them under,** as `Forma.Framework.Localization` reads
  them: the root namespace, a `/` and the file's path, such as `Contoso.App/Uploads/.locales/he.json`, and
  `Contoso.App/.locale.json` for its `.locale.json`, which went unread under these names, so LOC0023 reported the
  root namespace it declares and LOC0112 the files laid out by it. An application's files for other assemblies are
  read beneath its root and a `/` alone, a satellite's file whose name holds its culture keeps that name, and of two
  files giving one entry different texts, the one LOC0120 sets aside is the one whose path sorts first.
- **An application with no `.locale.json`** has its files for other assemblies read beneath the root namespace its build
  records on `LocaleApplicationAttribute`, as `Forma.Framework.Localization` reads them, rather than beneath its name,
  so where the two differ, LOC0112, LOC0120 and LOC0121 hold such a file to the other assembly's types.

### Fixed issues

- **A part of a locale file's name repeating its culture** is read as that culture again, as
  `Forma.Framework.Localization` reads it, rather than as part of the name, so `.locales/es/es.json` is the root's
  file and `.locales/es/Components.Widget.es.json` stands for `Components.Widget`.
- **A file a satellite assembly holds under a name whose culture is not the satellite's** is left unread, as
  `Forma.Framework.Localization` lists it in no culture, where it was read for the culture its name gives it, and
  LOC0124 reports it, as an error, since none of its entries is ever read.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 7 | The changes `1.0.0-preview.17` released | | 1 h |
| | **Total** | | **1 h** |

## `1.0.0-preview.16`

*November 15, 2026*

### Changed behavior

- **Where a locale file's name carries no culture, LOC0122** names a part that names no type, namespace or assembly the
  run knows before one that does, rather than the first part that is a culture in another case.

### Fixed issues

- **LOC0025, LOC0101 and LOC0108** read a file in a project without the folder of locale files its `.locale.json`
  names as `localesDir`, as the build embeds it and `Forma.Framework.Localization` reads it, rather than without
  `.locales` alone, so a file in that folder is held to the culture its name gives it and to the sources
  `localeSources` allows. A file in the host's `.locales` folder at the project's root is read without `.locales`,
  as the host reads it.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 6 | The changes `1.0.0-preview.16` released | | 0.3 h |
| | **Total** | | **0.3 h** |

## `1.0.0-preview.15`

*November 15, 2026*

### Fixed issues

- **An application's files for other assemblies** are read without the folder of locale files its own `.locale.json`
  names as `localesDir`, as `Forma.Framework.Localization` reads them, rather than without `.locales`, so LOC0112,
  LOC0120 and LOC0121 hold such a file to the other assembly's types. A locale pack's files are read without
  `.locales`, whatever its project's `.locale.json` names.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 5 | The changes `1.0.0-preview.15` released | | 0.3 h |
| | **Total** | | **0.3 h** |

## `1.0.0-preview.14`

*November 15, 2026*

### Changed behavior

- **A project's locale files** are read without the folder of locale files its `.locale.json` names as `localesDir`, as
  `Forma.Framework.Localization` reads them, rather than without `.locales` alone. Where `localesDir` names another
  folder, the rules that read a type's files, LOC0027 and LOC0122 among them, now read the project's files by the
  names the runtime reads them by: a folder starting with a dot used to leave every file unread, and any other was
  read into the name. A project whose items were not read is taken to embed the files in that folder and the
  `.locale.json` at its root, as the build does.

### Fixed issues

- **LOC0027 and LOC0122** read a name a file is embedded under only where it ends in the format's extension, as the
  runtime does, so a file a project embeds under a name of its own is not read for a culture it holds, and a name
  with no extension no longer ends the run with an error.
- **LOC0122's message for a file whose name holds no culture** reads as one sentence.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 4 | The changes `1.0.0-preview.14` released | | 0.4 h |
| | **Total** | | **0.4 h** |

## `1.0.0-preview.13`

*November 15, 2026*

### Added features

- **LOC0027** warns where a part of the root namespace a project's locale files are embedded under, the assembly's name
  unless the project names another, is a culture, which the runtime reads as the culture of every file embedded
  under it.
- **LOC0121** warns where an application's file has a name that reads both in the application's own namespace and as
  another assembly's, and a type of each reads one of its sections, so its entries answer both.
- **LOC0122** warns where a part of a locale file's name is a culture written in another case than .NET names it, `ES`
  or `He`, and names no type, so the runtime reads it as part of the name rather than as the file's culture.

### Changed behavior

- **Locale files are read as `Forma.Framework.Localization` now reads them.** A file's culture is the first part of its
  name, folders included, that is a culture written exactly as .NET names it, so `.locales/es/Components.json` is a
  Spanish file, and a JSON file in a `.locales` folder, or whose file name ends in a culture, is read as a locale
  file, so LOC0101 reports one without `$localization`. An application, an executable or an assembly its build
  marks, reads its files for every assembly their names start with, and LOC0112 and LOC0120 hold such a file to
  the types of that assembly where a project of the run builds it. LOC0112 reports a library's file whose name starts
  with an assembly's as one only an application or a locale pack reads by that name.
- **A locale pack's file** is read for the longest assembly name its name starts with, the culture before the name or
  after it, rather than for its first folder. LOC0024 reports a pack file whose name starts with no assembly the
  solution builds or references, at the file.
- **Messages and documents** speak of a key's entries and texts, and of its source text in the source language, in the
  words `Forma.Framework.Localization` uses, rather than of translations and English.

### Removed features

- **LOC0117 is retired,** since two files of one source may stand for one name. LOC0120 reports, as an error, an entry
  a type reads that two files of one source give different texts, at the file whose name sorts first.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 3 | The changes `1.0.0-preview.13` released | | 2.5 h |
| | **Total** | | **2.5 h** |

## `1.0.0-preview.12`

*November 14, 2026*

### Added features

- **A call to a method whose parameter carries `[LocaleKey]`,** as `LocalizableText.For<TSource>`'s key does, is read
  as a lookup: its key is checked as a lookup's is, against the translations of the method's type argument, and a
  key passed on from a parameter carrying `[LocaleKey]` is checked where its own method is called.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 2 | The changes `1.0.0-preview.12` released | | 0.5 h |
| | **Total** | | **0.5 h** |

## `1.0.0-preview.11`

*November 5, 2026*

### Added features

- **The package** links each of its assemblies to the commit it was built from through Source Link, carries its symbols
  in a `.snupkg` beside it, and names this entry as its release notes.

### Changed behavior

- **The package is published to nuget.org alone;** the FormaUI organization's GitHub Packages feed receives no new
  version.

### Work

| # | Work | Proposal | Model time |
| ---: | --- | --- | ---: |
| 1 | The changes `1.0.0-preview.11` released, and those before it | | 27.3 h |
| | **Total** | | **27.3 h** |
