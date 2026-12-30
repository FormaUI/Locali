# Roadmap

## Progress

**Latest release** [`1.0.0-rc.1`](../CHANGELOG.md#100-rc1) · **[On dev](#on-dev)** No version chosen

**Current focus** Locali takes up Dev-Workflows `1.0.0-rc.11`'s individual package versions before its next release.

### In progress

*None.*

### Next

| # | Work | Target | Expected outcome |
| ---: | --- | --- | --- |
| 23 | The package's individual versions, with its release manifest | — | Locali's release check accepts its packages, which carry the release manifest a release needs, as [D38](decisions.md#d38-locali-takes-dev-workflows-rc11-its-records-form-and-a-check-map) decided |

### Blocked

*None.*

## Needs a decision

*None.*

## On dev

*None.*

## Outstanding work

*None.*

## Work details

*None.*

## Proposed

| Proposal | Expected benefit |
| --- | --- |
| F# code read through the SDK's F# compiler | Locali reads an F# project's locale files and builds its references, as [D4](decisions.md#d4-locali-reads-every-language-the-runtime-serves) and [D31](decisions.md#d31-a-run-compiles-an-f-reference-no-build-has-written) decide, and leaves its callsites unread. Compiling F# code through `FSharp.Compiler.Service` from the SDK's FSharp folder, as C# and Visual Basic compile on the SDK's Roslyn, would find F# callsites and read an F# application's own files. It waits for the maintainer to order it. |

## Deferred

*None.*
