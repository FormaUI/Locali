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
| Callsite rules, LOC0200 to LOC0299 | [Linting rules](linting-rules.md#callsites-loc0200loc0299) | Implemented for C#, Visual Basic and Razor | F#, as [below](#f-callsites) |
| Following a lookup to the type it reads | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Hints, in `.locali.json` and a library's `.locali-hints.json` | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Loading projects on the installed SDK's MSBuild and compiler | [Roslyn Is The SDK's Compiler](../README.md#roslyn-is-the-sdks-compiler) | Implemented | None |
| The console's output, the JSON report and its coverage | [Output](../README.md#output) | Implemented | None |
| The package and its release | [Releasing](../README.md#releasing) | Implemented | None |

## Work that remains

### Each project's formats

Locali inspects a locale file for its file rules through its project's format, and reports what the format finds under
the rule that names it. The project rules read each file through the runtime's read of the same parser. A run finds the
formats each project's references declare. It reads a project through Forma's JSON where the project resolves no
format or Forma's JSON, and through the one `.locali.json` chooses where it resolves two for an extension. Its engine
references Forma's localization core alone, and the tool carries the runtime's JSON backend and loads no other. A
release is held to the Forma release it records, and a run lists each project's runtime. A version difference is a
notice rather than an error, and a finding that rests on what Locali's runtime doesn't define, in a project on another
version, is inconclusive.

[D14](decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) decided that a run reads each
file through the formats of the build that reads it. Its steps, in order:

1. **Choosing each project's formats:** done. Discovery from metadata, Forma's JSON told by its identity, the
   `formats` selection, LOC0032 and LOC0034. Each application's reading of its libraries and packs moved to step 3,
   since it reads them through formats only loading provides.
2. **Loading a backend the tool doesn't carry:** its load context, its compatibility, LOC0031 and LOC0033, and
   finding the files of each format's extension. Until it lands, a run finds only `.json` files, and a folder run
   loads a project only through a `.json` or source file it finds. So it leaves unloaded a pack whose files are all of
   another format, and can report as missing an entry that pack supplies.
3. **Each application's reading of its libraries and packs,** through the application's formats, each finding naming
   the applications it holds in.
4. **What an unread format leaves:** inconclusive findings, `unavailableFormat`, the unavailable-format notice, and
   the JSON report's formats. Until it lands, a project resolving a format the run reads no file through, and each
   project the files a pack doing so embeds name, is left out of every rule that reads its files together, and the
   run doesn't say which files it left unread.
5. **A test backend, end to end.** Its application embeds its own files until Forma answers
   [L2](requests.md#l2-a-backends-locale-files-reach-the-application-through-the-build).

### F# callsites

Locali reads every language the runtime serves, as [D4](decisions.md#d4-locali-reads-every-language-the-runtime-serves)
decided, and doesn't read F# yet. A project in F# is loaded as any other, and its callsites go unread.

**Proposal:** find F# callsites through `FSharp.Compiler.Service` from the SDK's FSharp folder, as C# and Visual Basic
run on the SDK's Roslyn, once the maintainer orders it on the roadmap.

## Decisions open

The [decisions](decisions.md) record those settled.

### One format for each application, or for each extension

[D14](decisions.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) has a project read its files
through one format for each extension. Forma's runtime reads through one format for each application. The core
looks every entry up through the one `IStringLocaleFactory` the application's services resolve, and Forma's JSON
backend registers a factory reading through the single format it creates. So an application resolving Forma's JSON
and a YAML backend reads either its `.json` files or its `.yaml` files, whichever backend's factory its services
resolve, and never both. Until this is decided, a run reads such a project's `.json` files through Forma's JSON, and
can report a file its application never reads.

**Proposal:** amend D14 to match the runtime. A project resolving two formats, of any extensions, is LOC0032 unless
the `formats` entry names the one its application registers, and each `formats` line then names one format for the
projects it matches rather than one for each extension. The alternative is to ask Forma for a factory that reads each
extension through its own format, which D14 would then describe as it stands.
