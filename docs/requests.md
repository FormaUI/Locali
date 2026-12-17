# Requests

The requests between Locali and other projects, as Dev-Workflows'
[Requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.1/docs/requests.md) sets out. Each says
what was needed, never which consumer asked.

## Filed with other projects

Each request Locali files keeps its number here until Locali takes the release that answers it, in the commit that
names that release. The next is L7.

### L6. A locale file is embedded as written, whatever its extension

*Filed with Forma on December 17, 2026, as Forma's 55*

- **Needed:** Forma's build embeds each locale file as the file is written, so a format reads its own bytes at run
  time. `EmbedLocaleFiles` adds each file as an `EmbeddedResource` item with `WithCulture="false"`, and the SDK's
  `GenerateResource` compiles an item whose extension is `.resx` into a binary `.resources` stream, keeping Forma's
  name for it. The case: a project declaring a `.resx` format, `LocaleFileFormat Include=".resx"`, with
  `.locales/Greeter.he.resx` embeds `Probe/.locales/Greeter.he.resx`, whose stream starts
  `System.Resources.ResourceReader`, so the format, reading RESX's XML, reads binary. The same item with
  `Type="Non-Resx"` embeds the file as written.
- **Why:** [D19](decisions.md#d19-examples-that-prove-the-extension-points-held-to-localis-exact-report)'s RESX
  example, which ships with Locali's `1.0.0-preview.30`, proves a format whose extension the SDK claims. Forma's
  build is the one place that says how its items are embedded, and a format's package could reach them only through
  the private item `_LocaleFile`, which an example, using public API alone, never names.
- **Meanwhile:** Forma's `dev` embeds each locale file as written from `438da69c`, which the examples gate packs Forma
  from on the machine, and the RESX example's application answers in each culture there.
- **Done when:** a Forma release embeds a `.resx` locale file as written, and the RESX example's application answers
  in each culture its README shows.

### L5. The emoji picker's count renders in Hebrew and Spanish

*Filed with Forma on December 17, 2026, as Forma's 54*

- **Needed:** the Hebrew and Spanish Blazor packs write the text of `{Count} emoji found.` in Forma's plural form,
  `[$ [Count] plural; one: …; other: …; $]`. Both write it as an ICU MessageFormat plural,
  `{Count, plural, one {…} other {…}}`, in `Forma.Blazor/Components/Symbols/he.json` and `es.json`. The runtime reads
  no ICU expression: its hole reader takes `{Count, plural, one {…}` up to the first `}` as text, so
  `FormaEmojiPicker` shows the expression as written under `he` and `es`, and drops the count.
- **Why:** from `1.0.0-preview.30`, Locali reports an ICU expression as LOC0110, as
  [D22](decisions.md#d22-an-icu-expression-is-reported-where-its-written) decides, and these are the only two texts in
  Forma it reports. Locali's CI lints Forma at the commit it pins, so they fail Locali's release run until a Forma
  commit Locali pins rewrites them.
- **Meanwhile:** Forma's `dev` writes both texts in its plural form from `8efb6c5b`. Locali's CI lints the Forma
  commit it pins, which still writes them as ICU, and its release waits for Forma's `1.0.0-preview.32` in any case.
- **Done when:** a Forma release writes both texts in Forma's plural form, and Locali's lint of Forma reports nothing
  there.

### L4. An application reads a locale pack it references as a project

*Filed with Forma on December 17, 2026, as Forma's 53*

- **Needed:** an application referencing a locale pack's project, rather than its package, reads the pack at run time,
  as one referencing the package does. Forma's packaged build records a pack in an application only through the
  build file the pack's package carries. The pack's `GetLocalePackName` target answers a project referencing it, but
  no packaged target asks it; Forma's own repository asks it through `RecordReferencedLocalePacks` in its root
  `Directory.Build.targets`, which no host gets. The case: in Locali's YAML example, `Contoso.Catalog.Web` references
  the project `Contoso.Catalog.Locales.French`, a pack declaring `fr`. The pack embeds `Contoso.Catalog/fr.yaml`, the
  application records no `LocalePackAttribute`, and the catalog answers in English under `fr`. The same attribute
  written into the application by hand makes it answer in French.
- **Why:** a host writing a language for a library keeps the pack in its own solution and references its project, as
  Forma's own repository does. It blocks Locali's YAML example, which
  [D19](decisions.md#d19-examples-that-prove-the-extension-points-held-to-localis-exact-report) ships with Locali's
  `1.0.0-preview.30`.
- **Meanwhile:** Forma's `dev` records such a pack from `8efb6c5b`, and the YAML example waits for packages built from
  it. A run takes a pack only where the application's build records it, and reports a referenced pack it doesn't, as
  [D21](decisions.md#d21-an-application-reads-the-locale-packs-its-build-records) sets out.
- **Done when:** a Forma release records a pack an application references as a project, with the attribute and the
  trimmer root a pack's package writes, and the YAML example's store answers in French.

### L3. A lookup reads a backend's locale files

*Filed with Forma on December 16, 2026, as Forma's 52*

- **Needed:** an application whose locale files are written in a backend's format has its `IStringLocale` lookups
  answered from them. Forma's one localizer that reads locale files, `JsonStringLocaleFactory`, creates
  `JsonLocaleFileFormat` itself, so the core's sources read a backend's files but no lookup does. Forma's contract
  defines how an application names the format its lookups read through.
- **Why:** [D14](decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) reads each file
  through the format the application's runtime reads it with. While no lookup reads a backend's files, an application
  written in one renders every lookup in the source language, and a run reading its files through the backend stays
  silent there.
- **Meanwhile:** Locali builds against Forma's `dev`, which carries the answer, and its test backend's application
  answers a lookup through `IStringLocale<T>` there.
- **Done when:** a Forma release lets an application's lookups read through a backend's format, and Locali's test
  backend's application answers a lookup through `IStringLocale<T>`.

### L2. A backend's locale files reach the application through the build

*Filed with Forma on December 16, 2026, as Forma's 50*

- **Needed:** a backend other than JSON can declare its format through `LocaleFileFormat`, but Forma's build embeds
  only the JSON files carrying `$localization`, which `PrepareLocaleResources` finds by their text. A backend's files
  reach no application through the build, so a backend can be read but not shipped. Forma's contract defines who
  finds a backend's locale files in a build, who embeds them and names each resource as the runtime reads it, and
  how a locale pack carries them: the backend's own targets, or a mechanism of the core's build a backend joins.
- **Why:** [D14](decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) proves a backend
  end to end, an application built with it reading an entry through the runtime as Locali reads it, and a backend is
  complete only once its files ship.
- **Meanwhile:** Locali reads the files a project's build embeds, so it reads a backend's files however they're
  embedded. Its test backend ships its files through Forma's build at the `dev` commit Locali builds against, which
  carries the answer.
- **Done when:** a Forma release defines the contract, and Locali's test backend ships its files through it.

## Answered for other projects

The requests other projects filed with Locali, newest first: each under Locali's number, with what was needed, the
release the maintainer plans to answer it in while it's open, and the release that answers it. The next is 5.

### 4. A run checks each localization package it bundles, not the core alone

*Open. Forma's `1.0.0-preview.32`, its first release under package versions of their own, publishes every package at
one version, so the core's version holds for it; a package can stay at its version while others move from the release
after. It waits for Dev-Workflows' `1.0.0-rc.3`, which carries the command that reads a release's manifest; the
maintainer hasn't planned the release that answers it.*

- **Needed:** Forma's packages will each carry the version of the latest Forma release that changed it, so
  `formaui-net.Framework.Localization.Json` can move while `formaui-net.Framework.Localization` doesn't, and a project
  checked by the core's version alone can look matched while Locali reads its files apart from its runtime. Each line
  of `forma-targets.json` gains `packages`, the version of each component Locali bundles, by package id, written from
  the targeted Forma release's `release-manifest.json` as a release is prepared and held to it by the release check.
  `forma-commit.txt` stays, the commit the Forma tag points to. A run reads the version each project resolves for each
  component it uses, offline, and compares it with the record, under the rules the core's version follows now: a
  difference is uncertainty, findings resting on behaviour the components may not share are inconclusive,
  `--strict-runtime` covers each component, and a matching Locali release is recommended where one is recorded.
- **Done when:** a Locali release records the packages of the Forma release it targets and checks each component, and a
  Forma release that changes only other packages leaves a project matched.

### 3. A run reads a referenced project's built assembly where design-time builds keep no reference assembly

*Answered in `1.0.0-preview.29`*

- **Needed:** a project whose design-time builds write their intermediates apart from its build's never has a
  reference assembly where a run looks for one, so every project it references was compiled from source, unless a
  property of its own sent the design-time builds back. A run over it needed to lint at the speed of a built tree
  without that property.
- **Answer:** where a reference assembly is missing, the run reads the assembly the referenced project's build wrote,
  and compiles from source only the references neither leaves on disk. The console and the JSON report count the
  references read each way.

### 2. A run given one project judges only the globs within what it reads

*Answered in `1.0.0-preview.28`*

- **Needed:** a project that gates each of its projects alone, with one `.locali.json` for all of them, got a LOC0021
  warning in each run for every glob naming another project's files.
- **Answer:** a glob that can match a file outside what the run reads, the folder of the solution or project it was
  given, the directory or the one file, is no longer LOC0021 for matching nothing. A hint naming an assembly the run
  neither builds nor references is LOC0021 only in a run reading the configuration's whole folder.

### 1. A run given a solution reads only the files of the projects it loads

*Answered in `1.0.0-preview.27`*

- **Needed:** a folder beside a solution's projects, kept on one machine for throwaway projects, failed a run there
  with what its experiments held, and an `excludeFiles` glob naming it was a LOC0021 warning on every clone without
  it.
- **Answer:** a run given a solution or a project reads the files of the projects it loads, and an `excludeFiles` glob
  that matches no file is no longer LOC0021.
