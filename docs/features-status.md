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
| Locale file rules, LOC0100 to LOC0199 | [Linting rules](linting-rules.md#locale-files-loc0100loc0199) | Implemented | Reading each file once for every rule, as [below](#one-reader-of-the-format) |
| Callsite rules, LOC0200 to LOC0299 | [Linting rules](linting-rules.md#callsites-loc0200loc0299) | Implemented for C#, Visual Basic and Razor | F#, as [below](#f-callsites) |
| Following a lookup to the type it reads | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Hints, in `.locali.json` and a library's `.locali-hints.json` | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Loading projects on the installed SDK's MSBuild and compiler | [Roslyn Is The SDK's Compiler](../README.md#roslyn-is-the-sdks-compiler) | Implemented | None |
| The console's output, the JSON report and its coverage | [Output](../README.md#output) | Implemented | None |
| The package and its release | [Releasing](../README.md#releasing) | Implemented | None |

## Work that remains

### One reader of the format

Locali inspects a locale file for its file rules through the runtime's own format, and reports what the format finds
under the rule that names it. The project rules read each file again, through the runtime's read of the same parser.
Its engine references Forma's localization core alone, and the tool carries the runtime's JSON backend, which reads
every project's files. [D12](decisions.md#d12-one-reader-of-the-format-at-a-forma-release-locali-names) decided that a
run reads each file once for every rule and loads each project's backend. A release is held to the Forma release it
records, and a run lists each project's runtime. A version difference is a notice rather than an error, and a finding
that rests on what Locali's runtime doesn't define, in a project on another version, is inconclusive. The
[roadmap](roadmap.md) orders the rest.

**Proposal:** measure in paired runs over Forma what handing the project rules the inspection saves, and take it only
where it saves time; otherwise D12 holds the two reads to one parser rather than to one read.
### F# callsites

Locali reads every language the runtime serves, as [D4](decisions.md#d4-locali-reads-every-language-the-runtime-serves)
decided, and doesn't read F# yet. A project in F# is loaded as any other, and its callsites go unread.

**Proposal:** find F# callsites through `FSharp.Compiler.Service` from the SDK's FSharp folder, as C# and Visual Basic
run on the SDK's Roslyn, once the maintainer orders it on the roadmap.

## Decisions open

No decision is open; the [decisions](decisions.md) record those settled.
