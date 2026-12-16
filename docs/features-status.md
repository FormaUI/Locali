# Features Status

Where Locali stands: each feature with its state and the work that remains, and the decisions open. The
[roadmap](roadmap.md) orders the work still to do, and the [decisions](decisions.md) record what's settled.

## Current state

Locali reads locale files against `Forma.Framework.Localization`'s own rules, and every `IStringLocale` callsite in C#,
Visual Basic and Razor against what the runtime will do with it. Its latest release is on nuget.org as the .NET tool
`formaui-net.Locali`, as [the changelog](../CHANGELOG.md) records, and it lints the sibling Forma's `dev` clean in
each CI run.

## Features

| Feature | Stated in | State | Work that remains |
| --- | --- | --- | --- |
| Configuration rules, LOC0020 to LOC0099 | [Linting rules](linting-rules.md#linting-configuration-loc0020loc0099) | Implemented | None |
| Locale file rules, LOC0100 to LOC0199 | [Linting rules](linting-rules.md#locale-files-loc0100loc0199) | Implemented for the format each application reads its files through | A backend's files shipping through Forma's build, as [below](#each-projects-formats) |
| Callsite rules, LOC0200 to LOC0299 | [Linting rules](linting-rules.md#callsites-loc0200loc0299) | Implemented for C#, Visual Basic and Razor | F#, as [below](#f-projects) |
| Following a lookup to the type it reads | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Hints, in `.locali.json` and a library's `.locali-hints.json` | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Loading projects on the installed SDK's MSBuild and compiler | [Roslyn Is The SDK's Compiler](../README.md#roslyn-is-the-sdks-compiler) | Implemented | None |
| The console's output, the JSON report and its coverage | [Output](../README.md#output) | Implemented | None |
| The package and its release | [Releasing](../README.md#releasing) | Implemented | None |

## Work that remains

### Each project's formats

Locali inspects a locale file for its file rules through its project's format, and reports what the format finds under
the rule that names it. The project rules read each file through the runtime's read of the same parser. A run finds the
formats each project's references declare, and reads a project through one of them, as
[D15](decisions.md#d15-one-format-for-each-application) decided. That format is Forma's JSON where the project
resolves no format or Forma's JSON alone, and the one `.locali.json` chooses where it resolves two or where the run
can't see every format it resolves, as
[D17](decisions.md#d17-a-project-the-run-cant-see-whole-is-read-through-its-choice) decided. Its engine
references Forma's localization core alone, and the tool carries the runtime's JSON backend and loads any other from
the runtime assembly the project's build copies. A
release is held to the Forma release it records, and a run lists each project's runtime. A version difference is a
notice rather than an error, and a finding that rests on what Locali's runtime doesn't define, in a project on another
version, is inconclusive.

Each file is read through the formats of the build that reads it, as
[D14](decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) decided: each application reads
its libraries and packs through its own format, and a file a format leaves unread is listed, with what it leaves
inconclusive. A test backend is proved end to end, its application embedding its own files under the names the runtime
reads, since Forma's build embeds only JSON, and reading them through the core's `EmbeddedLocaleSource`, since Forma's
localizer reads only JSON.

Forma's `dev` answers [L2](requests.md#l2-a-backends-locale-files-reach-the-application-through-the-build) and
[L3](requests.md#l3-a-lookup-reads-a-backends-locale-files), for its `1.0.0-preview.32`: an application's build
records every format reaching it, and its runtime reads each file through the format its extension names. So a run
reads each project through every format its build gives, as
[D18](decisions.md#d18-every-format-a-projects-build-gives-each-file-through-its-own) decided, which Locali is
building. Until it lands, an application reading two formats is LOC0032. Once Forma's release is out, the test
backend's application ships its files through Forma's build and answers a lookup through `IStringLocale<T>`.

### F# projects

Locali reads every language the runtime serves, as [D4](decisions.md#d4-locali-reads-every-language-the-runtime-serves)
decided, and doesn't read F# yet. A project in F# stands in a run as one that didn't load, so its callsites go unread.
Its locale files go unread too unless its `formats` entry chooses a format the run sees, as
[D17](decisions.md#d17-a-project-the-run-cant-see-whole-is-read-through-its-choice) decides, until
[D18](decisions.md#d18-every-format-a-projects-build-gives-each-file-through-its-own) asks its build for its formats.

**Proposal:** load F# projects as the others are, and find F#
callsites through `FSharp.Compiler.Service` from the SDK's FSharp folder, as C# and Visual Basic run on the SDK's
Roslyn, once the maintainer orders it on the roadmap.

## Decisions open

No decision is open; the [decisions](decisions.md) record those settled.
