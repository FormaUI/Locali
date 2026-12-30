# locali

A linter for `Forma.Framework.Localization`. It reads locale files against the runtime's own
rules, and every `IStringLocale` callsite in C#, Visual Basic and Razor against what the runtime
will do with it, and reports what would throw, render wrong, or quietly stay in the source
language.

Two things go wrong quietly in a localized codebase, and a build catches neither:

- **A lookup throws, or renders the wrong thing.** `L["Stored {stored} of {total}.", 1]`
  supplies one value for two holes and throws at run time. A Hebrew text that writes
  `{stord}` renders those seven characters literally, in front of a user.
- **A string silently stays in the source language.** Adding `L["Details columns"]` to a
  component whose `he` and `es` files already exist leaves both files behind, and falling back
  to the key is exactly what the runtime is defined to do, so nothing anywhere complains.

## First use

The binary is `locali`, shipped on nuget.org as the dotnet tool `formaui-net.Locali`. A repository
pins it in its tool manifest and restores it, so every machine runs one version; a prerelease
installs only when it's asked for:

```powershell
dotnet new tool-manifest
dotnet tool install formaui-net.Locali --prerelease
dotnet locali --path <target>
```

To move the tool manifest's pin to a later release, run `dotnet tool update formaui-net.Locali --prerelease`.

To run it from source instead:

```powershell
dotnet run --project src/Forma.Locali -- --path <target>
```

## Example

Lint a whole solution, skipping the test fixtures that are malformed on purpose:

```powershell
locali --path ../formaui-net/Forma.slnx --exclude "*/Fixtures/*"
```

Errors are reported by default; `--severity warning` reads the warnings as well. The commands
below use `locali` for the built binary. The [examples](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/examples/README.md) are small
solutions a host could ship, each with the report Locali gives over it.

## What It Checks Against

The linter never re-derives how a file is found: it runs the runtime's own resolution over the
project tree, so it places a file exactly where the application will. One type,
`Forma.Blazor.Components.Bars.FormaToolbar`, and the files that can localize it in `he`:

```text
src/Forma.Blazor/.locales/he.json                                   { "Components.Bars.FormaToolbar": { "Bold": "מודגש" } }
src/Forma.Blazor/Components/Bars/.locales/he.json                   { "FormaToolbar": { "Bold": "מודגש" } }
src/Forma.Blazor/.locales/he/Components.Bars.json                   { "FormaToolbar": { "Bold": "מודגש" } }
src/Forma.Blazor/Components/Bars/.locales/FormaToolbar.he.json      { "Bold": "מודגש" }
src/Forma.Blazor/Strings/.locales/he.json                           { "@.Components.Bars.FormaToolbar": { "Bold": "מודגש" } }
```

A folder is a namespace; a file is the folder's, named for the culture and sectioned by type, or
a type's own, named for the type; a section starting with `@.` names a type from the assembly's
root from anywhere. A folder and a dot separate a name alike, the folder of locale files is left
out wherever it sits, `.locales` or, for every file a project embeds but a locale pack's, the
folder its `.locale.json` names as `localesDir`, and the culture is the first part of the name,
folders included, that is a culture written exactly as .NET names it, so the second and the
third file stand for one name. A source reads one entry per key: a type's own over a shared one,
and of two files giving one key different texts, the file whose name sorts last, which LOC0120
reports. An application overrides any of them in a file whose name starts with the assembly's
name, the culture before it or after it, which its build embeds as it does every locale file:

```text
.locales/Forma.Blazor/Components/Bars/he.json                       { "FormaToolbar": { "Bold": "עבה" } }
.locales/he/Forma.Blazor/Components.Bars.json                       { "FormaToolbar": { "Bold": "עבה" } }
```

The rules that read a type's files, LOC0112 and LOC0207 among them, read a project's own
embedded files, whatever folder they sit in, and LOC0207 and LOC0217 read a type of another
project of the run in that project's files. An application's file whose name starts with an
assembly's name localizes that assembly's types, so LOC0112 and LOC0120 hold it to that
assembly's types where a project of the run builds it, LOC0119, LOC0207 and LOC0217 read it for
the application's own types where that assembly is the application's own, and a host's file, one
the project copies beside the application rather than embeds, is read by the file rules alone. A
locale pack, a project declaring `IsLocalePack`, is an application's files for other assemblies
shipped as an assembly: each file's name starts with the name of the assembly it localizes, the
culture before it or after it, and goes on from the root namespace that assembly declares. The
type-bound rules read a pack's file for the project building the longest assembly name it starts
with, so it is held to that project's types and callsites as its own files are, LOC0120 reads
each pack as a source of its own, and LOC0024 reports a file whose name starts with no assembly
the solution builds or references. `Forma.Framework.Localization`'s README walks the whole
layout; this document covers the linter.

A project's files are read through the formats its build gives, each file through the one whose
extension its name ends with, as its application's runtime reads them, and a library or a locale
pack an application of the run references is read through that application's formats, once for
each set of formats its applications read it through. A finding that holds in only some of those
readings names the applications it holds in. The run asks each project's build for its formats
through Forma's `GetLocaleFileFormats` target. Forma's JSON is the format the tool carries, told
by its implementation rather than its extension; it reads a project on Forma's runtime
`1.0.0-preview.31` or earlier, which reads JSON alone, a project whose build has no
`GetLocaleFileFormats` and that compiles against no runtime, and a `.json` file no project
owns. Any other format is loaded from the runtime assembly the project's build copies, in a load
context of its own, and [Rules](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md#each-projects-formats) sets out what a run
does with a format it can't load or a project whose build can't say its formats.

## Options

```text
Usage: locali --path <file-or-directory> [--report [<path>]] [--exclude <glob>]
              [--severity <level>] [--property <name>=<value>]
              [--strict-runtime] [--verbose]

  --path           The file or directory to lint. A directory is searched
                   recursively.
  --report         Write a JSON report. Defaults to localization-report.json in
                   the current directory; a path ending in .json names the file,
                   and any other path names the directory to write the default
                   name into.
  --exclude        Leave every file whose path matches the glob unread. May be
                   given more than once. Matching is case-insensitive against the
                   whole path written with forward slashes, and '*' spans
                   separators, so '*/Fixtures/*' skips a folder wherever it sits.
  --severity       The lowest severity to report: 'error' or 'warning'. 'warning'
                   includes both warnings and errors. Defaults to 'error'; omitted
                   warnings do not fail the run, and the summary briefs them by
                   rule.
  --property       An MSBuild property every project is loaded with, written as
                   'Configuration=Release'. May be given more than once. A
                   project loads as its default build otherwise, so what it
                   compiles or embeds only under another configuration goes
                   unseen.
  --strict-runtime Report a project taking a package of Forma's localization
                   runtime at another version than Locali targets as an error.
                   Without it, the run says so once for each package and
                   version it finds.
  --verbose        List each item a count after the summary stands for, such as
                   each unchecked lookup and each inconclusive finding, before the
                   summary. The run's outcome is the same.
```

`--path` accepts a `.json` file, a `.cs`, `.vb` or `.razor` file, a `.csproj`, `.vbproj` or
`.fsproj`, a `.sln`/`.slnx`, or a directory. A directory is searched for `.json`, `.cs`, `.vb` and
`.razor`, skipping `bin` and `obj`, and for the extension of each format the run loads beside
Forma's JSON. A project whose `.locales` folder holds a file of another extension is loaded too,
so its format tells whether the file is one of its locale files. Each file is linted through the
project that owns it, found by walking up to the nearest `.csproj`, `.vbproj` or `.fsproj`. A
solution or a project is read as the projects the run loads, its own and, in a tree never built,
the projects they reference: a file in its folder is read where the nearest project above it is
one of them or one of them compiles or embeds it, so a sandbox beside them, or a project the
solution does not list, goes unread. A lookup on a type of a project lying beyond that folder or
excluded from it, as a library beside an application the run was given, counts unchecked under
`unreadProject`, naming the project, since the run doesn't read its locale files; a run given a
folder holding both, without excluding either, checks it. A run given one source file reads no
locale files, so a lookup in it counts unchecked the same way. A locale pack lying beyond the
folder is read as one whose files the run left unread, so a finding its entries could answer is
inconclusive.

`--exclude` is what makes a test tree lintable: a fixture that is malformed on purpose reports
what it exists to prove. A `.locali.json` file's `excludeFiles` entry does the same without a
flag on every invocation, its `ignoreDiagnostics` entry leaves a named file out of named rules,
its `localeSources` entry says where each part of the tree keeps its entries, and its `hints` entry
tells the linter what it cannot read in the code, such as the member a compiled library's locale
is read for. A run reads one such file, the nearest at or above the path it was given;
[Rules](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md) describes all four entries under the linting configuration.

`--severity` decides what counts as a finding. An error is something the runtime will get wrong;
a warning is something worth changing that still loads.

`--property` names the build being linted. A project is read as MSBuild evaluates it, and
without a property that is its default build, so a locale file embedded only under `Release`
reads as one the project does not embed. `--property Configuration=Release` loads the
compilation and the embedded files alike under that build.

`--strict-runtime` holds every project to the versions of Forma's localization runtime Locali
targets: the version of each package of it Locali bundles, `formaui-net.Framework.Culture`,
`formaui-net.Framework.Events`, `formaui-net.Framework.Localization` and
`formaui-net.Framework.Localization.Json`. A project that takes one at another version may
define what Locali's runtime doesn't, so by default the run says so once for each package and
version and goes on, holding a finding that rests on what Locali's runtime doesn't define there
inconclusive, as [Rules](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md#projects-on-another-version-of-the-runtime) sets
out. Under `--strict-runtime`, each such package is
[LOC0030](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md#loc0030--a-runtime-locali-does-not-target), an error, at its
project.

`--verbose` lists in the console each item a line after the summary counts, as
[Output](#output) shows. It changes nothing about which diagnostics a run reports or how it
exits.

## Output

Console output is MSBuild-formatted, so an editor can navigate it:

```text
path(line,col): severity CODE: message
```

A run never narrows what it checks without saying so. Where it can't analyze something it would
ordinarily check, a lookup, a locale file, a project's code or a reference, the summary and the
JSON report say what it left unchecked and why, as far as the run can tell, whatever
`--severity` filters.

Only a diagnostic fails a run. After the diagnostics, the console writes an obsolete notice
wherever the linting configuration names a rule or an entry Locali has retired, under no code,
which never fails a run, as [Rules](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md#linting-configuration-loc0020loc0099) sets out:

```text
path(line,col): obsolete: message
```

A diagnostic below `--severity`, or one the linting configuration leaves out, is left out of the
console, the JSON report and the exit code alike, but a run still briefs what it left out, so
nothing disappears without a trace:

```text
Linted 658 file(s); 6 diagnostic(s).
12 of 840 lookup(s) went unchecked; pass --verbose or --report to list each and why.

8 diagnostic(s) not shown:
  - LOC0106 (1)
  - LOC0204 (1), LOC0207 (4), LOC0209 (2)
Pass --severity warning to read them.
```

The brief names each rule and how many it contributed, a line per family. Its closing line only
promises what raising `--severity` will reveal: where the linting configuration accounts for
some or all of what is left out, it says so instead. A lookup the run could not check is no
diagnostic, so the line after the summary counts those, `--verbose` lists each before the
summary, and the JSON report lists each.

A run over a project on another version of Forma's localization runtime says so once for each
package and version, and counts the findings it holds inconclusive there, which never fail it. It
counts apart the findings it holds inconclusive because a locale file it left unread, as one a
format throws reading, may supply what they find missing:

```text
2 project(s) take 1.0.0-rc.2 of formaui-net.Framework.Localization.Json while Locali targets 1.0.0-rc.1 of it, so a finding resting on what Locali's runtime does not define there is inconclusive.
3 finding(s) were inconclusive, since they rest on what Locali's runtime does not define in a project on another version; pass --verbose or --report to list each.
1 finding(s) were inconclusive, since a locale file the run left unread may supply what they find missing; pass --verbose or --report to list each.
```

A project whose locale files the run can't read through the formats their application reads
them with, or whose formats its build can't say, where no diagnostic says so, as one whose format
is built for another version of Forma's localization runtime, is a notice, which never fails a run.
The console counts those projects after the summary, and counts each locale file the run left
unread, whatever left it so, as [Rules](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md#each-projects-formats) sets out:

```text
1 project(s) read locale files through formats the run can't use or tell, which no diagnostic reports; pass --verbose or --report to list each and why.
4 locale file(s) went unread; pass --verbose or --report to list each and why.
```

A line after the summary counting lookups, referenced projects, projects whose code went unread,
projects whose loading build reported an error, unverified projects, findings, projects reading
through formats the run can't use or tell, or unread files says where each is listed.
`--verbose` lists them before the summary, with each project on another version of the runtime,
in the order the summary counts them: an unchecked lookup or an inconclusive finding at its
position, and a project or an unread file by its path, in the words of its count:

```text
path(line,col): unchecked lookup: explanation
project: read from the assembly its build wrote, its reference assembly missing.
project: compiled from source, no assembly of its build on disk.
project: its code went unread, so none of its lookups was found or checked.
project: the build loading it reported 'error', so the run read it only as far as its build got.
project: takes 1.0.0-rc.2 of formaui-net.Framework.Localization.Json while Locali targets 1.0.0-rc.1 of it.
project: compiles against a build of Forma's localization runtime Locali cannot hold to the release it targets, Forma's 1.0.0-rc.1.
path(line,col): inconclusive CODE: message
project: reads its '.yaml' files through a format the run can't use, since reason.
project: reads its locale files through formats the run can't tell, since reason.
path: unread, since reason.
```

The brief of what the run left out isn't listed: `--severity warning` reveals what the severity
left out, and the linting configuration names what it leaves out.

| Exit code | Meaning |
|-----------|---------|
| 0 | Every file linted clean at the reported severity |
| 1 | At least one diagnostic was reported |
| 2 | The command line was wrong, or a path could not be read |

`--report` writes a JSON report carrying `fileCount`, `diagnosticCount`, `suppressedCount`,
`ignoredCount` — how many of the suppressed diagnostics the linting configuration left out
rather than the severity — `inconclusiveCount`, how many findings the run held inconclusive,
each counted once, a `diagnostics` array of `path`, `line`, `column`, `severity`,
`code`, `message`, an `obsolete` array of `path`, `line`, `column` and `message` for each
obsolete notice, and a `coverage` object for the lookups the run found in the files it linted:
`lookups`, among them those writing their key as an expression, those taking it from a
parameter some call writes otherwise, those the compilation can't bind, and those the run can't
tell Forma's adapter answers; `fullyChecked`, `partiallyChecked` and `unchecked`, as
each was held to every type it reads with entries the run could read, to some, or to none;
`evidence`, how many checked lookups rest on the flow alone (`analysis`), on a hint the flow
confirmed (`verifiedHint`), or on a hint alone (`hint`); `reasons`, how many lookups each reason
left short of fully checked: the kind of place a path ended, as `customFactory` or
`externalCallers`, `approximate` alternatives, `unavailableEntries` for a type whose assembly no
project of the run builds, `unreadProject` for a type of a project lying beyond the folder or the one
file the run reads, or excluded from it, whose locale files the run doesn't read, naming the project,
`unavailableFormat` for a type whose locale files the run left some or
all of unread, as through a format it can't use, `notFollowed` for a lookup found without a bound compilation, or in
code no instance runs, `notCompiled` for a lookup the compilation can't bind, naming the
compiler's error, or for one reading a type it can't bind, naming the type, `adapterUnknown`
for a lookup through Microsoft's `IStringLocalizer` where the run can't tell whether Forma's
adapter answers it, `keyNotWritten` for a key written as an
expression, or `keyFromParameter` for a key a parameter takes that some call writes otherwise;
and `uncheckedLookups`, each lookup counted unchecked with its `path`, `line`, `column`,
`reasons` and an `explanation` of what kept it unchecked, which for a library's public method
whose key its consumers write names the key hint that lets their runs check the calls they
make. `referencesReadFromBuiltAssembly` lists
each referenced project the run read from the assembly its build wrote, its reference assembly
missing, and `referencesCompiledFromSource` each it compiled from source, no assembly of its
build being on disk, an F# project among them where the SDK's F# compiler wrote its reference
assembly for the run. `projectsWithUnreadCode` lists each project whose code the run doesn't
read, an F# project or one whose build never reached its compiler, so none of its lookups is
found or checked. `loadingBuildErrors` lists each project whose loading build reported an error,
or left out a reference it couldn't resolve, with its `project` and, as `error`, the first error
or else the warning naming the reference, as
[LOC0035](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md#loc0035--a-project-whose-loading-build-reported-an-error) reports
it. A line after the summary counts each list that is not empty.

The report also names, as `localizationRuntime`, the version of the Forma release whose
localization runtime the release of Locali targets, and, as `localizationPackages`, the version
Locali targets of each package of that runtime it bundles, by package id. It lists under
`runtimeCompatibility` each project of the run that compiles against the runtime's core,
`Forma.Framework.Localization`, with its `project`, the `source` it takes the core from,
`package`, `project` or `assembly`, the `version` of the core it resolves, its `packages` and a
`status`. `packages` lists each package Locali bundles that the project compiles against, the
core first, with its `package`, `source`, `version` and `status`. A package is `matched` where
its version is the one Locali targets, and `mismatched` where it's another, which
[LOC0030](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md#loc0030--a-runtime-locali-does-not-target) reports under
`--strict-runtime`. A reference to a package's project or to its bare assembly, or to a package
whose version can't be read, is `unverified`, since nothing then ties that code to a release.
A project is `mismatched` where any of its packages is, `unverified` where any is, and `matched`
otherwise, and a line after the summary counts the unverified projects whose packages are at the
versions Locali targets. Each entry's `analysis` is `full` where the project takes each package at
the version Locali targets and `partial` otherwise; a partial entry names, as `localiRelease`, the
latest release of Locali that targets every version the project takes where Locali records one,
and lists under `inconclusive` each finding the run held inconclusive in the project, in the shape
of a diagnostic.

The report lists under `formats` each project the run checks, with its `project`, its
`readings` and its `inconclusive` findings. The project has a reading for each format the run reads it
through, once for each set of applications reading it through the same formats, or a single
reading where the run can't tell its formats. A locale pack the reading doesn't reach may hold
files for the project that no format of the reading reads, as where its applications record no
format. Those files are listed in a reading of no format, `unavailable`, since code may give the
applications a format that reads them. A reading carries:

- `applications`: the applications of the run reading the project through the format, by path,
  the project among them where it is an application, and none where no application reads it;
- `extension`: the extension the format's files end with, where the reading has a format and the
  run can tell the project's formats;
- `type` and `assembly`: the format's type and the assembly declaring it, where the run can tell
  which format;
- `version`: the version of that assembly the project resolves, and `localiVersion`, the version
  Locali ran;
- `builtIn`: whether the run read the files through its own copy of the format;
- `status`: `available` where the run reads the files, `notCarried` for a format the tool
  doesn't carry that no file needed loaded, `unseen` where the run can't tell the project's
  formats, or `unavailable`, with the `problem` that keeps the run from reading the files where
  it doesn't read them;
- `notice`: whether the run leaves the files unread with no diagnostic saying so;
- `readFiles`: each locale file the run read;
- `unreadFiles`: each locale file, or each that may be one, that the run left unread, and each
  file a locale pack the reading doesn't reach holds for the project, with its `path` and the
  `reason` it went unread.

The project's `inconclusive` lists, in the shape of a diagnostic, each finding the run held
inconclusive in it because a locale file the run left unread may supply what the finding finds
missing.

What Locali cannot check before the app runs, Forma's runtime checks while it runs. From Forma
`1.0.0-preview.9`, `LocalizationOptions.Diagnostics`, set to `new() { Cultures = ["he", "es"] }`
in a development or test host, has the JSON factory log a warning once wherever a lookup that
runs finds no entry in its UI culture or a culture listed, the source language aside: event 5
for an assembly with no entries there, 6 for a type, 7 for a key, and 8 for a locale file it
cannot read. Locali checks every lookup it can establish, and the runtime the lookups a run
exercises, so a clean run of either speaks for what it saw.

## How Callsites Are Found

Callsites are found semantically where the compilation binds `IStringLocale`, and syntactically
otherwise. The semantic path reads the operation tree the compiler binds, which has one shape
for every language it compiles, and asks it only about the nodes a lookup can be written as, an
element access or a call named `Resolve` or `For`, so a member holding none is never bound; the
syntactic path reads C# or Visual Basic syntax, cannot resolve overloads, and so leaves the
rules that count values silent.

A call to `LocalizableText.For<TSource>`, the runtime's text carried as data, is a lookup on the
semantic path: its key is read in the entries of its type argument, and the values its `params`
parameter gathers are counted as a lookup's are, whether the runtime is a package or a project
of the run.

A key a lookup takes from a parameter of its own method, `string Label(string key) => L[key]`,
is the calls' to write: each call the run makes to the method that writes the key as text is a
lookup of that text, at the call, read in the type the lookup's locale is when that call reaches
it, so two calls passing different types to one method are each held to their own. A call
passing the key on from a parameter of its own is followed to its own calls in turn. Each call
is read through the method's paths with what it passes: a condition its constant arguments
settle, such as an empty or null test of the key or a flag it passes as `false`, is followed the
one way it goes, so a call the method returns from before the lookup looks nothing up, and a
condition on anything but the key leaves the lookup as reachable as one written under it. The
lookup is counted unchecked, and listed in the run's report, where a call reaching it writes the
key otherwise; where calls the run cannot see may write it: through a delegate, a base or an
interface method, or from outside a library, unless a key hint the method's body bears out names
it; and where a call's text may not be what the lookup reads: a condition on the key the flow
cannot settle, such as `key.StartsWith("raw:")`, stands between the call and the lookup, or the
method writes the parameter first, or reads it in a lambda, a local function or a handler.

A lookup through Microsoft's `IStringLocalizer`, written as `localizer["Checkout"]` with a
literal key, is a lookup of Forma's where Forma's adapter answers it in an application running
it. An application is a project of product code that no other such project references, with
every project it references; a test project's lookups are answered in the projects it
references. The adapter answers in an application that calls `AddFormaStringLocalizerAdapter`
ahead of every call of Microsoft's registering its localizer factory on the same service
collection, since whichever registers first answers, and registers neither localizer contract
itself. Microsoft's calls registering the factory are `AddLocalization`, and
`AddViewLocalization`, `AddMvcLocalization` and `AddDataAnnotationsLocalization` on an MVC
builder. A call runs ahead of another where the other is chained on it, or where its statement
comes first in the same block and always makes the call, with no condition, conditional access
or lambda deciding whether it runs.

Such a lookup's key is held to the entries of the type `IStringLocalizer<T>` names, and to
nothing else, since the localizer fills a composite key, `Total: {0:C}`, with `string.Format`,
which no rule of Forma's reads; elsewhere the localizer reads its own resources and the lookup
is left alone. A key written as anything but text counts as unchecked under `keyNotWritten`.
Where the run can't tell whether the adapter answers, the lookup counts as unchecked under
`adapterUnknown`, naming why: the two calls sit in different methods, one may not run, a call
between them removes or replaces a registration, or the call registering the adapter doesn't
compile in the run.

A lookup's type is found on the semantic path by following its receiver back to where the
localization runtime decided it: a locale the factory the host registers creates for a type,
reached through `GetStringLocaleFactory()` or an injected `IStringLocaleFactory`, a value typed
`IStringLocale<T>`, followed further where a type of the run derives from `T`, since a locale
for it may stand behind one for `T`, or `LocalizableText.For<TSource>`'s type argument. The walk
goes back through locals assigned once, fields and properties as each object was given them,
parameters through every call the run makes to their method, or as the container passes them to
a constructor no code calls, constructors, lambdas, local functions, delegates and lazy values,
virtual calls on each type the instance can be, `base.` calls to the member they name, and
services to the one implementation the run's product code registers, counting a test project's
own registrations beside it for a lookup the test holds, so `L["Details columns"]` in a
component is held to the component's own files however its base reaches the factory. Where the
walk cannot follow a value, such as a type chosen at run time, a factory the code builds itself
or a test project registers for its own lookups, or a service registered in a way the walk
cannot read, the path ends and the lookup is held to no type along it; alternatives the walk
cannot pair with the lookup, such as both sides of a conditional, whether locales, objects
holding them, or delegates returning them, are never held to it for certain. A lookup held to no
type is counted unchecked, and the report lists it with where its path ended.

What the walk cannot read, a hint states: a member whose locale is read for the type another
member of the same instance returns, as `FormaComponentBase.L` is for `LocaleSourceType`, or a
method that looks a parameter up as a key, in the locale a parameter or a member holds or for
the type a type parameter names. The walk still runs first, without hints, and a hint is
verified where it reaches the same type, set aside and reported where it reaches another, and
used where it reaches none, as over a compiled library, where the type member's getter is read
in the compiled code of the assembly the build runs. A key hint is held to the method's body
where the run builds it, and answers there for the calls a library's consumers make; where the
run only references the method, every call to it is a lookup of its key. An application writes
its own hints in `.locali.json`; a library keeps its hints in a `.locali-hints.json` at its
project's root, which a run building the library reads and holds to its code, and ships it at
its package's root, where every run restoring the package reads it unasked; a library's file
speaks for its own assemblies alone. Nothing is written into the code.

Almost every callsite lives in `.razor`, which reaches Roslyn only through the Razor source
generator. The linter runs that generator itself, so nothing has to be emitted to disk and no
build property is needed; `locali --path MyProject.csproj` is enough. LOC0205 covers the case
where a project produced no generated Razor all the same. The linter runs on the
SDK's own compiler so that the generator always loads, described under
[Contributing](#roslyn-is-the-sdks-compiler).

## Rules

[docs/linting-rules.md](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/linting-rules.md) has an entry per rule: what it reports, why it matters at run
time, what fixes it, and where it stays silent on purpose. The linting configuration reports
under 100, a file rule in the 100s, and a callsite rule in the 200s.

| Code | Severity | Reports |
|------|----------|---------|
| LOC0020 | Error | The linting configuration is not readable JSON, does not follow its shape, or names a rule this linter does not define |
| LOC0021 | Warning | An exception, a source line, a format choice or a hint in the linting configuration applied to nothing within what the run reads |
| LOC0022 | Error | The runtime's `.locale.json` is not readable, names a key the runtime does not read, gives a value it would refuse, is one of two for an assembly, sits anywhere but its project's root, or sits in a locale pack |
| LOC0023 | Warning | The root namespace the runtime counts a type's name from holds none of the project's types |
| LOC0024 | Error | A locale pack's file has a name starting with no assembly the solution builds or references |
| LOC0025 | Warning | A locale file comes from a source its `localeSources` line does not allow, a pack's file held to the line over the project it localizes |
| LOC0026 | Warning | A `.locali.json` sits beneath the path the run was given, and for a solution or a project among or above the projects it loads, other than the one the run reads |
| LOC0027 | Warning | A part of the root namespace a project's locale files are embedded under, the assembly's name unless the project names another, is a culture |
| LOC0028 | Error | A hint names a type, a member or a package that is not there or not of the kind the hint reads |
| LOC0029 | Error | A hint disagrees with another written for the same member, or with the type the flow reaches on its own |
| LOC0030 | Error | Under `--strict-runtime`, a project takes a package of Forma's localization runtime Locali bundles at a version other than the one Locali targets of it, once for each such package |
| LOC0031 | Error | A format a project reads through, one the tool doesn't carry, has no runtime assembly on disk |
| LOC0033 | Error | A format a project reads through can't be used, as one whose type can't be created, whose extension isn't the one its build declares, whose assembly won't load, or that fails reading a file |
| LOC0035 | Warning | The build loading a project reported an error, or left out a reference it couldn't resolve, so the run read the project only as far as its build got |
| LOC0100 | Error | The file is not one readable JSON object |
| LOC0101 | Error | The file carries no `$localization` entry |
| LOC0102 | Warning | The metadata entry is not the file's first property |
| LOC0103 | Error | The metadata entry is not text, or does not follow the field grammar |
| LOC0104 | Error | The metadata entry omits a required field |
| LOC0105 | Warning | The metadata entry declares its required fields out of order |
| LOC0106 | Error | The file is written for a schema this build does not define, or declares a version that is not three numbers |
| LOC0107 | Warning | The metadata entry declares an unknown field |
| LOC0108 | Error | The file declares a culture its own name does not give it |
| LOC0109 | Error | A text fills a hole its key does not name |
| LOC0110 | Error | A text writes something shaped like a hole the runtime cannot read |
| LOC0111 | Error | The file declares the same key more than once |
| LOC0112 | Error | A locale file, or a section of one, names a type that does not exist |
| LOC0113 | Warning | The file gives the same key different texts across its sections |
| LOC0114 | Warning | A reserved entry sits after an entry it has to precede |
| LOC0115 | Error | A key or section is shaped like a reserved entry the runtime does not define |
| LOC0116 | Error | The `$shared` entry is not an object holding entries alone |
| LOC0118 | Warning | A folder of locale files is named for a type |
| LOC0119 | Warning | A type is localized in one culture family the project's files or packs carry and left out of another |
| LOC0120 | Error | Two files of one source give an entry a type reads different texts |
| LOC0121 | Warning | An application's file has a name that reads both in its own namespace and as another assembly's, and a type of each reads one of its sections |
| LOC0122 | Warning | A part of a locale file's name is a culture written in another case than .NET names it, and names no type |
| LOC0123 | Warning | A part of a locale file's name is a culture other than the file's own, and names no type |
| LOC0124 | Error | A satellite assembly holds a locale file under a name whose culture is not the satellite's |
| LOC0125 | Error | An entry is given a value that is neither text nor null |
| LOC0126 | Error | The file's format finds something wrong with it that no rule of this release names |
| LOC0127 | Warning | A file of a format the run knows carries `$localization` in a project whose build gives no format for its extension, so the build embeds it nowhere |
| LOC0128 | Error | An application references a locale pack its build doesn't record, so its runtime never reads the pack |
| LOC0129 | Warning | A file carrying the marker of a format the run knows is compiled by its project's build into a binary resource, so no runtime reads it |
| LOC0200 | Error | A plural expression reads a name nothing supplies |
| LOC0201 | Error | The value count does not match the key's distinct holes and expression arguments |
| LOC0202 | Error | An expression naming no argument is given no value |
| LOC0203 | Error | A key carries a malformed expression |
| LOC0204 | Warning | A plural expression omits `other` |
| LOC0205 | Warning | A project's Razor markup went unchecked |
| LOC0206 | Error | A key writes text shaped like a hole the runtime cannot read |
| LOC0207 | Warning | A key is not answered in a culture its type is localized in |
| LOC0209 | Warning | A key carries holes but no words anywhere else |
| LOC0210 | Warning | An expression key carries no words in any field |
| LOC0211 | Error | A lookup writes its key as an interpolated string with holes |
| LOC0212 | Error | A lookup writes a key shaped like a reserved entry |
| LOC0213 | Error | A lookup supplies `string.Format`'s format text |
| LOC0216 | Error | A project referencing packages was loaded without its restore output |
| LOC0217 | Warning | A type lookups read has no entries of its own in any culture its assembly's locale files carry |
| LOC0218 | Warning | A gender expression omits `other` |
| LOC0219 | Error | A gender expression reads a name nothing supplies |
| LOC0220 | Warning | Forma's adapter for `IStringLocalizer` is registered after Microsoft's localization on the same service collection, so it registers nothing |

## Contributing

### Layout

The engine, `src/Forma.Locali.Engine`, holds everything a run does and registers it through
`AddLocaliEngine`, referencing Forma's localization core alone. The tool, `src/Forma.Locali`, is
the `locali` command around it, and carries JSON, the format built in, as the runtime's own JSON
backend. Both have the root namespace `Forma.Locali`, so a folder's namespace is the same in
either project.

| Project | Folder | Holds |
|---------|--------|-------|
| Engine | `Cli/` | Target resolution, the options a run takes, the shared glob matcher |
| Engine | `Configuration/` | Reading `.locali.json` into the linting configuration a run applies, with the hints it states and those each library of the run carries, and `.locale.json` for the runtime's rule |
| Engine | `Diagnostics/` | `LintingCode`, the `LintingCodes` catalogue, `LintingDiagnostic`, what a run found, how far it checked its lookups, and the formats it read each project through |
| Engine | `Documents/` | The locale format, `ILocaleFormat`, and `LocaleFormat`, which inspects a locale file through the runtime's own format into its ordered entries and sections with their places |
| Engine | `Formats/` | Resolving the formats a project's build gives to the implementations its references declare, and loading a backend the tool doesn't carry |
| Engine | `Linting/` | The services that drive file and schema linting, and the rule each of a format's findings is reported under |
| Engine | `Projects/` | MSBuild loading, the reference assembly the SDK's F# compiler writes for an F# project no build has written, the formats each project's build gives, the runtime's localization core each project compiles against, the packages of the runtime Locali bundles, the locale packs each application's build leaves unrecorded, and the record of which release of Locali targets which Forma release, with the version of each of those packages in it |
| Engine | `Rules/` | Rule contracts, rule contexts, shared hole-name reading |
| Engine | `Rules/Files/` | Rules over a locale file |
| Engine | `Rules/Sources/` | Rules over a callsite |
| Engine | `Rules/Projects/` | Rules over a project: its locale files read whole, its files no format reads, the runtime it compiles against, and the packs it references |
| Engine | `Flow/` | Following a lookup's locale back to where the runtime decided its type, and a key passed through parameters to the calls writing it, through each method's paths, across the projects of a run, and holding hints to it |
| Engine | `Sources/` | Finding callsites, and resolving a project's locale files, the locale packs carrying files for it, and the assemblies of the run an application's files are read for, for the project rules |
| Tool | `Cli/` | Argument parsing and exit codes |
| Tool | `Projects/` | Binding Roslyn to the SDK's copy |
| Tool | `Reporting/` | Console and JSON reporters |

The [examples](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/examples/README.md) are solutions of their own, outside `Forma.Locali.slnx`, each
with the report Locali gives over it in its `locali` folder, as the
[examples design](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/proposals/examples-design.md) sets out.

### Adding a Rule

1. Add a `LintingCode` to `Diagnostics/LintingCodes.cs` and to its `All` list, numbered under
   100 for the linting configuration, in the 100s for a file rule, or in the 200s for a
   callsite rule; a project rule is numbered for what it reports about, a config file, a locale
   file, or a callsite.
2. Implement `ILocalizationFileRuleChecker`, `ICallsiteRuleChecker`, or `IProjectRuleChecker`
   under `Rules/Files/`, `Rules/Sources/`, or `Rules/Projects/`. Expose the code through `Code`
   and report through the context, which owns the position. A file rule says through
   `ReadsMetadata` whether it reads the metadata's fields, which runs it only where they parse.
3. Register it in `AddLocaliEngine`, and in the matching test factory under
   `tests/Forma.Locali.Engine.Tests/Support/`.
4. Write its entry in `docs/linting-rules.md` and its row in the table above.

What the runtime refuses a locale file for is its format's to find. A rule reporting a refusal
maps the finding's identifier to its code in `Linting/FormatFindings.cs` in place of steps 2
and 3, so it reports exactly what the runtime refuses, where the format places it.

`LintCodesTests` fails if a rule reports under a code missing from the catalogue, if two codes
share an id, if two rules in the same family report under the same code, or if a file or
callsite rule reports outside its family's range. The range rule means the same idea checked on
both sides of a call needs two codes, one per family, as LOC0110 and LOC0206 show. A rule that
needs to report two different things is two rules regardless of family.

`HoleNames` reads the names a format refers to its values by, its holes and the arguments its
expressions name, with the runtime's own parsers and keywords, so they are the names
`LocalizedFormat.Bind` pairs a lookup's values with. Use it rather than scanning for braces; an
expression names its argument in brackets, and escaped braces are literal text. A rule that
depends on how values reach the callsite reads `context.Lookup.Arguments`, or
`context.SuppliedNames`, and returns where the overload is `Unknown`.

### Build and Test

```powershell
dotnet build Forma.Locali.slnx
dotnet test tests/Forma.Locali.Engine.Tests --no-build
dotnet test tests/Forma.Locali.Tests --no-build
dotnet format Forma.Locali.slnx --verify-no-changes
```

Build first, then test with `--no-build`. `dotnet build` reuses the build processes an earlier build left running,
where `dotnet test` starts new ones for the same build, which adds about ten seconds to a run of a few tests.

`tests/Forma.Locali.Engine.Tests` tests the engine, and `tests/Forma.Locali.Tests` tests the
tool: its command line, its reporters, and the project loads only a run of the built tool can
show. `build.ps1` runs the fast gate in two parts, each alone through `-Part`: `Documents` checks
that every link and anchor the documents give resolves, and `Code` runs the build, both test
projects and the format check. The documents' check is Dev-Workflows', run from the machine's
checkout of the release Locali follows. Each step says how long it took. `-Clean` removes every
`bin`, `obj` and `artifacts` folder and `.sandbox/tmp` first so they start from nothing.
`build.ps1 -Full` runs the full gate: the parts, then the `Lint`, `Examples` and `Package` parts,
the last of which packs the tool and verifies the package, as [Dev-Workflows](#dev-workflows) sets
out. `-Part Lint` runs the tool over the sibling Forma's `Forma.slnx`, which lints clean, so
anything it reports there is a false positive. `-Part Examples` runs the examples alone: it packs
the Forma packages they take from the sibling checkout, builds each
[example](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/examples/README.md) under
`artifacts/examples`, holds its application to the answers its README shows, and holds Locali's
report over it and each of its missteps to the expected one, as the
[examples design](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/proposals/examples-design.md#the-examples-gate)
sets out. `build.ps1 -Linux`
runs the code part, and the `Lint`, `Examples` and `Package` parts where `-Part` names them or
with `-Full`, in a Linux container of the .NET SDK the sibling Forma's `global.json` pins, on a
copy of both checkouts as their working trees hold them, so a failure only Linux shows is found on
the machine. It needs Docker's engine running, builds the copy from nothing, and fails where the
run needs more memory, or writes more disk, than [its budgets](#dev-workflows).

Work that belongs to a person rather than to the repository, such as a benchmark, an experiment or a scratch file,
goes under `.sandbox/`, which git ignores whole. A run's temporary folders live in `.sandbox/tmp/`: the tests write
their files there, and `-Full` installs the package there, each under build files of its own that MSBuild and the
compiler read before the repository's, so a project there loads as it would outside the repository.
`Forma.Locali.code-workspace` keeps the editor from watching `.sandbox/tmp/`, so it loads none of those projects
while a run is still using or removing them.

`SourceLinterTestFactory.Lint` compiles a class body against the real `IStringLocale` and
returns what the callsite rules report, so a rule is tested against a bound compilation rather
than a stub. Run a new rule over the sibling Forma repository before trusting it; it lints
clean, so anything a rule reports there is a false positive. It does not cover every shape a
callsite can take — nothing there passes a values collection whole — so those belong in unit
tests.

### Dev-Workflows

Locali follows [Dev-Workflows `v1.0.0-rc.11`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/README.md),
which sets out how it versions, branches, commits, verifies, records, releases and packages its
work, and leaves Locali to state:

- **Its public contract** is the command line: the [options](#options), the console output's format
  and the exit codes under [Output](#output), the JSON report `--report` writes, and the rule ids in
  the [rules](#rules) tables, each with what it reports and its severity.
- **Its version** is declared once, by `Version` in
  [`src/Forma.Locali/Forma.Locali.csproj`](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/src/Forma.Locali/Forma.Locali.csproj), and the
  release's tag and the [changelog](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/CHANGELOG.md) repeat it. The package carries the
  version of the release that last published it, as Dev-Workflows'
  [individual package versions](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/docs/versions.md#individual-package-versions)
  set out, and every release publishes it, since the engine embeds `forma-targets.json`, whose last
  line names the release.
- **Its fast gate** is `./build.ps1`, and **its full gate** `./build.ps1 -Full`, which also lints the
  sibling Forma, builds the examples and holds them to their answers and Locali's reports, packs the tool, checks the
  package against its inventory, installs it from a local feed into a consumer of its own and runs
  it over a sample project. `ci.yml` runs the full gate on the occasions CI runs: a push to
  `candidate` or to a long-term line's `release/` branch, each night
  `dev` moved, and a run dispatched with its reason. Its checks are `checks.yml`'s, which the
  nightly run takes from `dev`: they check the documents, build and test the code on Linux and
  Windows with a lint of Forma at the commit Locali pins, and pack and verify the package on Linux.
  There, Dev-Workflows' comparison pass packs the tool twice at the comparison version, holds the
  two builds to each other, and decides the package's version against the release manifest of the
  release Locali's version compares against. The package is packed and verified at that version,
  and the release manifest is written beside it. Where Locali's version is released already, the
  pass decides nothing, so the package is packed at that version and no manifest is written.
  `ci.yml`'s `Gate` job gives the run's one status. An outside
  contributor's pull request runs the fast gate. The CI watcher reports a nightly run that failed,
  and a commit the nightly run failed on runs once. A push to `candidate` or to a `release/` branch
  keeps the verified package and its release manifest as the artifact `packages`, and the record of
  the commit the gate checked, its version and its package files as the artifact `gate-record`.
- **Forma's runtime** is built in CI at the commit [`forma-commit.txt`](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/forma-commit.txt) names,
  so a failure there is Locali's own. Each scheduled run, and each dispatched one, also builds
  `dev` against the tip of Forma's `dev`, runs the engine's tests and lints Forma there, in a job
  outside the gate, so a change of Forma's that Locali has to follow is found within a day and
  reported by the CI watcher. Locali takes such a change in a commit of its own,
  `build: take Forma <commit>`, which moves `forma-commit.txt` with what the change needs. On the
  machine, the gates build against the sibling checkout as it stands.
- **A release is built against a Forma release**, which its line in
  [`forma-targets.json`](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/forma-targets.json) records, with the version each package of Forma's
  localization runtime Locali bundles has in that release. The record's last line is what a build
  targets. `./build.ps1 -Part Release` holds a release to it: the record's last line must name
  Locali's version and list each package at the version the `release-manifest.json` of the line's
  Forma release gives it, and `forma-commit.txt` must name the commit that Forma's tag for that
  release points to. `ci.yml` runs it on a push to `candidate` or to a `release/` branch.
- **A change's affected set** is computed from the check map,
  [`.config/checks.json`](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/.config/checks.json),
  which names as a check each part of `build.ps1` but `Release`, which holds a release alone, with
  the paths that reach it. `Complete-Landing` runs the set on a snapshot of the change before `dev`
  moves, where CI runs nothing, and skips a check
  that a pass recorded on the machine covers. The sibling Forma's commit and its changes, and the
  SDK's version, are part of what each pass records. The Linux check runs the `Code`, `Lint`,
  `Examples` and `Package` parts with `-Linux`. Every change to the source, the tests or the
  examples reaches it, since what can differ by platform can't be told by its path.
- **Its platforms** are Windows and Linux. CI runs the code on both, and runs the examples and
  packs and verifies the package on Linux. Locali is developed on Windows, and its Linux tier runs
  on the machine as `./build.ps1 -Linux`, in a container of the SDK Forma pins, with Docker's engine
  running. On Windows without long paths enabled, an example's build can't read a package file
  past the 259 characters Windows reads, so a checkout that deep runs the examples gate from a
  shorter path. Where such a build fails, the gate names the longest assembly, `.props` or
  `.targets` path of the example's copy past the limit.
- **What its runs take:** the fast gate and the full gate each take at most 4 GB of memory, on
  CI's runner's four processors. The fast gate takes at most 1 GB of disk, and the full gate 3 GB,
  Forma's packages its lint restores included, each with the package cache. Each connects to nothing
  but nuget.org, whose packages and vulnerability data each restore reads, even with every package
  in its cache. `./build.ps1 -Linux` holds a run to them: its container has four processors and
  4 GB of memory with no swap, the run fails where a process of it needs more memory or it writes
  more than its gate's disk, and it ends saying what it took.
- **Its package** is `formaui-net.Locali` on nuget.org, a .NET tool for `net11.0` whose command is
  `locali`, depending on no package. It holds the files
  [`package-files.txt`](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/src/Forma.Locali/package-files.txt) lists, with its symbols beside it as a
  `.snupkg`; the SDK builds a tool's symbol package from the `.pdb` files the tool holds, so those
  stay in the package as well.
- **Its release** is published by `release.yml`, as [Releasing](#releasing) sets out.

A commit's message follows Dev-Workflows' [commits](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/docs/commits.md).

### Releasing

A release follows Dev-Workflows'
[releases](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/docs/releases.md):

1. The version is set on `dev`, with each of this README's links into the repository at the release's tag, which
   the documents' check holds them to, since the package ships the README, and [`forma-targets.json`](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/forma-targets.json) ends with the
   release's line,
   `{ "locali": "<version>", "forma": "<Forma's version>", "packages": { "<package id>": "<version>" } }`,
   listing the version each package Locali bundles has in that Forma release's
   `release-manifest.json`. A take of a Forma release writes the line, with `forma-commit.txt` at
   the release's commit, and the release adds it where no take came since the release before. A
   later release of Locali carries the line, and names the release to a project on those versions
   under LOC0030. `./build.ps1 -Part Release` checks the line agrees with the Forma release's
   manifest and the commit with its tag.
2. Dev-Workflows' candidate command dates the changelog entry on `dev` and moves `candidate` to
   `dev`'s tip, so `ci.yml` runs the full gate on it and records what it checked:

   ```powershell
   pwsh -NoProfile -File ~/.dev-workflows/v1.0.0-rc.11/commands/New-Candidate.ps1 -Repository FormaUI/Locali -Version <version> -Path .
   ```

3. Locali's known consumers test the candidate.
4. Dev-Workflows' release command releases the commit they tested: it holds the release to the
   gate's record, signs the tag, and pushes `main` and the tag in one atomic push.

   ```powershell
   pwsh -NoProfile -File ~/.dev-workflows/v1.0.0-rc.11/commands/New-Release.ps1 -Repository FormaUI/Locali -Version <version> -Commit <the tested commit> -Path .
   ```

The tag's push runs `release.yml`, Dev-Workflows' release workflow, which its install command
renders from the `release` values in [`dev-workflows.json`](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/dev-workflows.json). It runs in the
repository's `release` environment, which admits only `main` and the `v*` tags. It holds the tag
to the release check, attaches the package `ci.yml` verified and its release manifest to the tag's
GitHub release with their digests, and publishes the package to nuget.org through trusted
publishing, signed in as `soyeyalon`. The
`formaui` organization's policy for `formaui-net.Locali` admits only this repository's
`release.yml`, running in its `release` environment. A failed publication runs again for the same
tag.

### Roslyn Is The SDK's Compiler

The Razor generator ships inside the SDK, built against the SDK's own Roslyn, and Roslyn refuses
to load a generator built against a newer compiler than its host: it reports
`ReferencesNewerCompiler` and returns no generators at all. The linter therefore ships no Roslyn.
It runs on the compiler of the SDK it finds, the one every generator of that SDK is built
against, so a newer SDK needs nothing changed here.

`SdkCompiler` binds to `Roslyn/bincore` under the SDK, the folder `csc` and `vbc` run from, in a
`[ModuleInitializer]`, since resolution has to be registered before the first Roslyn type loads,
which is earlier than `Main`. The engine's `Microsoft.CodeAnalysis.CSharp` and
`Microsoft.CodeAnalysis.VisualBasic` packages carry `ExcludeAssets="runtime"` so they stay
reference-only, and `PrivateAssets="all"` so they reach neither the tool nor anything else that
references the engine, and their version is the oldest Roslyn API the linter is written against: a
newer compiler runs code built against an older one, as it does for every analyzer. When no
compiler is found the linter stops with exit code 2 and says where it looked.

A project is loaded in one MSBuild design-time build, which runs the project's own targets up to
the compiler and hands back what it would have been given, together with the names the build
embeds each resource under. Those targets include the SDK's resource step, which generates each
strongly typed resource class a build compiles, writing what a build writes under the project's
intermediate folder, so a resource the SDK can't compile fails the load as it fails the build.
`CompilerCommandLine` turns those arguments into a compilation and runs the generators they
name, as the compiler would. The targets run in one build because a
second build of the same project instance fails, and every project of a run builds inside one
MSBuild session in one project collection, so the SDK's targets are parsed once and what MSBuild
resolves for one project, its SDKs and assembly references among it, serves the next. MSBuild
builds one project after another on a thread of its own, the compiler turns each built project
into a compilation on the cores beside it, several at a time, and a project's callsites are
linted as soon as its compilation lands, in whatever order they land; the project rules run
once every project is loaded, since a locale pack's files resolve against the whole run. The
compiler is handed a referenced project's reference assembly from where a design-time build of
that project writes it, which a host may keep apart from its build's; where it is missing, the
assembly the project's build wrote is read in its place. A referenced project is evaluated only
where no assembly its build writes is on disk, in a tree that was never built, and its
compilation stands in for the assembly. An F# project's code is never compiled into the run, so
for an F# reference the SDK's F# compiler writes the reference assembly, from the arguments the
project's loading build hands it, into a temporary folder that is removed as soon as the assembly
is read into memory; the project's own output is left untouched. The compiler is the one the
project's build runs through the .NET host, and it runs only where the F# project is restored and
every reference and source file its arguments name is on disk. Elsewhere, and where the compiler
fails, the reference stays missing, so the lookups on the F# project's types go unchecked under
`notCompiled`; a build reports what the compiler would have, from inputs the build brings up to
date first.

MSBuild itself is loaded from the installed SDK through `MSBuildLocator`, so the `Microsoft.Build`
packages stay reference-only too.

## License

Locali is licensed under the [Apache License 2.0](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/LICENSE). This supersedes any license an
earlier release was published under: every release is available under the Apache License 2.0.

## Project

[Roadmap](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/roadmap.md) · [Changelog](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/CHANGELOG.md) · [Decisions](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/decisions.md) · [Requests](https://github.com/FormaUI/Locali/blob/v1.0.0-rc.1/docs/requests.md)

The roadmap holds where the work stands and what comes next, and the changelog each release from `1.0.0-preview.11`
on, with the contract's history. The releases before it are recorded by their
[tags](https://github.com/FormaUI/Locali/tags) alone. The decisions hold what was decided and why, and the requests
those Locali files with other projects and answers for them.
