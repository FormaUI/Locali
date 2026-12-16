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
| Locale file rules, LOC0100 to LOC0199 | [Linting rules](linting-rules.md#locale-files-loc0100loc0199) | Implemented for Forma's JSON | Each project's formats, as [below](#each-projects-formats) |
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
references Forma's localization core alone, and the tool carries the runtime's JSON backend and loads no other. A
release is held to the Forma release it records, and a run lists each project's runtime. A version difference is a
notice rather than an error, and a finding that rests on what Locali's runtime doesn't define, in a project on another
version, is inconclusive.

[D14](decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) decided that a run reads each
file through the formats of the build that reads it, and [D15](decisions.md#d15-one-format-for-each-application)
that a project reads through one format. Their steps, in order:

1. **Choosing each project's format,** done: discovery from metadata, Forma's JSON told by its identity, the
   `formats` selection, LOC0032 and LOC0034, one format for each project. Each application's reading of its libraries
   and packs moved to step 3, since it reads them through a format only loading provides.
2. **Loading a backend the tool doesn't carry:** its load context, its compatibility, LOC0031 and LOC0033 have
   landed. Finding the files of each format's extension, and reading a project's files together through a loaded
   format, remain. Until they land, a run finds only `.json` files, and a folder run loads a project only through a
   `.json` or source file it finds. So it leaves unloaded a pack whose files are all of another format, and can report
   as missing an entry that pack supplies. The rules that read a project's files together leave out a project read
   through a loaded format, as they leave out one whose files the run doesn't read.
3. **Each application's reading of its libraries and packs,** through the application's one format, each finding
   naming the applications it holds in.
4. **What an unread format leaves:** inconclusive findings, `unavailableFormat`, the unavailable-format notice, and
   the JSON report's formats. Until it lands, a project whose files the run doesn't read, and each project the files a
   pack doing so embeds name, is left out of every rule that reads its files together, and the run doesn't say which
   files it left unread.
5. **A test backend, end to end.** Its application embeds its own files until Forma answers
   [L2](requests.md#l2-a-backends-locale-files-reach-the-application-through-the-build).

### F# projects

Locali reads every language the runtime serves, as [D4](decisions.md#d4-locali-reads-every-language-the-runtime-serves)
decided, and doesn't read F# yet. A project in F# stands in a run as one that didn't load, so its callsites go unread.
Its locale files go unread too unless its `formats` entry chooses a format the run sees, as
[D17](decisions.md#d17-a-project-the-run-cant-see-whole-is-read-through-its-choice) decides.

**Proposal:** load F# projects as the others are, so the run sees the formats their references declare, and find F#
callsites through `FSharp.Compiler.Service` from the SDK's FSharp folder, as C# and Visual Basic run on the SDK's
Roslyn, once the maintainer orders it on the roadmap.

## Decisions open

No decision is open; the [decisions](decisions.md) record those settled.
