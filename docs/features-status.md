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
| Locale file rules, LOC0100 to LOC0199 | [Linting rules](linting-rules.md#locale-files-loc0100loc0199) | Implemented for the formats each application reads its files through | A backend's files shipping through Forma's build, as [below](#each-projects-formats) |
| Callsite rules, LOC0200 to LOC0299 | [Linting rules](linting-rules.md#callsites-loc0200loc0299) | Implemented for C#, Visual Basic and Razor | F#, as [below](#f-projects) |
| Following a lookup to the type it reads | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Hints, in `.locali.json` and a library's `.locali-hints.json` | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Loading projects on the installed SDK's MSBuild and compiler | [Roslyn Is The SDK's Compiler](../README.md#roslyn-is-the-sdks-compiler) | Implemented | None |
| The console's output, the JSON report and its coverage | [Output](../README.md#output) | Implemented | None |
| The package and its release | [Releasing](../README.md#releasing) | Implemented | None |
| Examples of each extension point, held to Locali's report | [Examples design](examples-design.md) | YAML and RESX built | F#, as [below](#examples) |

## Work that remains

### Each project's formats

Locali inspects a locale file for its file rules through its project's format, and reports what the format finds under
the rule that names it. The project rules read each file through the runtime's read of the same parser. A run reads
each project through every format its build gives, each file through the format whose extension its name ends with, as
[D18](decisions.md#d18-every-format-a-projects-build-gives-each-file-through-its-own) decided. Its engine references
Forma's localization core alone, and the tool carries the runtime's JSON backend and loads any other from the runtime
assembly the project's build copies. A release is held to the Forma release it records, and a run lists each project's
runtime. A version difference is a notice rather than an error, and a finding that rests on what Locali's runtime
doesn't define, in a project on another version, is inconclusive.

Each file is read through the formats of the build that reads it, as
[D14](decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) decided: each application reads
its libraries and packs through its own formats, and a file a format leaves unread is listed, with what it leaves
inconclusive. A test backend is proved end to end through Forma's build and runtime: its format declares itself in its
project file, Forma's build embeds an application's files through it, the application answers a lookup through
`IStringLocale<T>`, and a run reads the same entry.

Forma's `dev`, which Locali builds against, answers
[L2](requests.md#l2-a-backends-locale-files-reach-the-application-through-the-build) and
[L3](requests.md#l3-a-lookup-reads-a-backends-locale-files) for its `1.0.0-preview.32`: an application's build records
every format reaching it, and its runtime reads each file through the format its extension names. Both requests close
once that release is out and Locali takes it.

### F# projects

Locali reads every language the runtime serves, as [D4](decisions.md#d4-locali-reads-every-language-the-runtime-serves)
decided, and doesn't read F# code yet. A project in F# is built for its formats, its items and its references, so its
locale files are read, as [D18](decisions.md#d18-every-format-a-projects-build-gives-each-file-through-its-own)
decided, and an F# library is read in the reading of each application referencing it. A lookup in C# or Visual Basic
on one of its types is checked against its files; where no build has written its assembly, the SDK's F# compiler
writes its reference assembly for the run, as [D31](decisions.md#d31-a-run-compiles-an-f-reference-no-build-has-written)
decided. Its callsites go unread, and an F# project is no application of the run, since placing an application's own
files takes its code.

**Proposal:** compile F# code through `FSharp.Compiler.Service` from the SDK's FSharp folder, as C# and Visual Basic
compile on the SDK's Roslyn, so the run finds F# callsites and reads an F# application's own files, once the maintainer
orders it on the roadmap.

### Examples

The three examples [D19](decisions.md#d19-examples-that-prove-the-extension-points-held-to-localis-exact-report)
decided are designed, and YAML and RESX are built: each application answers in each culture as its README shows, and
the examples gate, `./build.ps1 -Part Examples`, part of the full gate, holds Locali's reports over each example and
its missteps to the expected ones. F# remains, in a commit of its own, once its applications answer as its README shows
and Locali's reports over it and its missteps match the expected ones.

The examples gate packs Forma from the sibling checkout, whose `dev` answers what each example needs of Forma: YAML's
application reads a locale pack it references as a project, as
[L4](requests.md#l4-an-application-reads-a-locale-pack-it-references-as-a-project) asked, from `8efb6c5b`, and RESX's
build embeds a `.resx` locale file as written, as
[L6](requests.md#l6-a-locale-file-is-embedded-as-written-whatever-its-extension) asked, from `438da69c`. CI packs
Forma at the commit `forma-commit.txt` pins, which answers neither, and whose build names no format's assembly, which
LOC0127 needs to know a format. The examples pass in CI's full gate once the pin moves to Forma's
`1.0.0-preview.32`, before Locali's next release.

### Each localization package's version

[Request 4](requests.md#4-a-run-checks-each-localization-package-it-bundles-not-the-core-alone) asks a run to check
the version of each Forma localization package Locali bundles, once Forma's packages carry versions of their own, which
they do from Forma's `1.0.0-preview.32`. That release publishes every package at one version, so the core's version
holds for it. It waits for Dev-Workflows' `1.0.0-rc.3`, which carries the command that reads a Forma release's
manifest.

**Proposal:** design Locali's part, its record, its release check and the run's comparison, for the maintainer's
approval once that command is released, and build it in the release after.

## Decisions open

No decision is open; the [decisions](decisions.md) record those settled.
