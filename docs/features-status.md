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
| Configuration rules, LOC0020 to LOC0099 | [Linting rules](linting-rules.md#linting-configuration-loc0020loc0099) | Implemented | A `localeSources` line judged over a project the run doesn't load, as [below](#a-localesources-line-over-a-project-the-run-doesnt-load) |
| Locale file rules, LOC0100 to LOC0199 | [Linting rules](linting-rules.md#locale-files-loc0100loc0199) | Implemented | None |
| Callsite rules, LOC0200 to LOC0299 | [Linting rules](linting-rules.md#callsites-loc0200loc0299) | Implemented for C#, Visual Basic and Razor | F#, as [below](#f-callsites) |
| Following a lookup to the type it reads | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Hints, in `.locali.json` and a library's `.locali-hints.json` | [How Callsites Are Found](../README.md#how-callsites-are-found) | Implemented | None |
| Loading projects on the installed SDK's MSBuild and compiler | [Roslyn Is The SDK's Compiler](../README.md#roslyn-is-the-sdks-compiler) | Implemented | None |
| The console's output, the JSON report and its coverage | [Output](../README.md#output) | Implemented | None |
| The package and its release | [Releasing](../README.md#releasing) | Implemented | None |

## Work that remains

### F# callsites

Locali reads every language the runtime serves, as [D4](decisions.md#d4-locali-reads-every-language-the-runtime-serves)
decided, and doesn't read F# yet. A project in F# is loaded as any other, and its callsites go unread.

**Proposal:** find F# callsites through `FSharp.Compiler.Service` from the SDK's FSharp folder, as C# and Visual Basic
run on the SDK's Roslyn, once the maintainer orders it on the roadmap.

### A `localeSources` line over a project the run doesn't load

A run given a solution judges each `localeSources` line whose text up to its first wildcard lies in the solution's
folder. A line naming the files of a project in that folder that the solution doesn't load matches no locale file the
run reaches, and is reported as LOC0021, a false positive. No project Locali lints holds such a line.

**Proposal:** judge a `localeSources` line only where what it can match lies in the projects the run loads, as a run
given a solution already reads only their files.

## Decisions open

| Decision | Proposal |
| --- | --- |
| [D11. Forma's runtime at a pinned commit](decisions.md#d11-formas-runtime-at-a-pinned-commit) | Build against a Forma commit a Locali file names and a Locali commit moves, with a scheduled run against the tip of Forma's `dev` |
