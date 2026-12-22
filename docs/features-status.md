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
| Examples of each extension point, held to Locali's report | [Examples design](examples-design.md) | YAML, RESX and F# built | CI's pin, as [below](#examples) |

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
are built: each application answers in each culture as its README shows, and the examples gate,
`./build.ps1 -Part Examples`, part of the full gate, holds Locali's reports over each example and its missteps to the
expected ones.

The examples gate packs Forma's packages from the sibling checkout, which CI checks out at the commit
`forma-commit.txt` pins, Forma's `1.0.0-rc.1`.

### Each localization package's version

A run checks the version of each Forma localization package Locali bundles against the version the last line of
`forma-targets.json` lists for it, since Forma's packages carry versions of their own, as
[request 4](requests.md#4-a-run-checks-each-localization-package-it-bundles-not-the-core-alone) asked and
[D34](decisions.md#d34-each-package-locali-bundles-checked-at-its-own-version) decided. A project is mismatched
where any of them is at another version, LOC0030 reports each such package under `--strict-runtime`, and the JSON
report lists each package's version. The release check holds the line to the release manifest of the Forma release it
names. Forma's `1.0.0-rc.1`, which Locali targets, is its first release under package versions of their own, and its
`1.0.0-rc.2` carries the four packages forward at `1.0.0-rc.1`.

**Work that remains:** releasing `1.0.0-rc.1`, which answers request 4.

## Decisions open

No decision is open; the [decisions](decisions.md) record those settled.
