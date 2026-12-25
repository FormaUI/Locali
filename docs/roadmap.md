# Roadmap

**Latest release** [`1.0.0-rc.1`](../CHANGELOG.md#100-rc1) · [Changelog](../CHANGELOG.md) · [Decisions](../DECISIONS.md) · [Requests](../REQUESTS.md)

Locali reads locale files against `Forma.Framework.Localization`'s own rules, and every `IStringLocale` callsite in C#,
Visual Basic and Razor against what the runtime will do with it. Its latest release, `1.0.0-rc.1`, is on nuget.org as
the .NET tool `formaui-net.Locali`, and it lints the sibling Forma's `dev` clean in each CI run. Two rows of work the
features status left open have no state its records settle: [a backend's files](#21-a-backends-files-read-through-formas-build)
and [the examples gate's pin](#22-the-examples-gate-at-the-forma-commit-ci-pins). A finished row's model time comes
from `Measure-WorkTime` over the commits between release tags.
[The features status at its last commit](https://github.com/FormaUI/Locali/blob/63a394904f51204fb7437288e7bfdb6e84d6fd65/docs/features-status.md)
keeps each feature's history.

## Progress

| # | Work | Release | Model time | Status |
| --- | --- | --- | --- | --- |
| 1 | [The changes `1.0.0-preview.11` released, and those before it](../CHANGELOG.md#100-preview11) | `1.0.0-preview.11` | 27.3 h | ☑ Released |
| 2 | [The changes `1.0.0-preview.12` released](../CHANGELOG.md#100-preview12) | `1.0.0-preview.12` | 0.5 h | ☑ Released |
| 3 | [The changes `1.0.0-preview.13` released](../CHANGELOG.md#100-preview13) | `1.0.0-preview.13` | 2.5 h | ☑ Released |
| 4 | [The changes `1.0.0-preview.14` released](../CHANGELOG.md#100-preview14) | `1.0.0-preview.14` | 0.4 h | ☑ Released |
| 5 | [The changes `1.0.0-preview.15` released](../CHANGELOG.md#100-preview15) | `1.0.0-preview.15` | 0.3 h | ☑ Released |
| 6 | [The changes `1.0.0-preview.16` released](../CHANGELOG.md#100-preview16) | `1.0.0-preview.16` | 0.3 h | ☑ Released |
| 7 | [The changes `1.0.0-preview.17` released](../CHANGELOG.md#100-preview17) | `1.0.0-preview.17` | 1 h | ☑ Released |
| 8 | [The changes `1.0.0-preview.18` released](../CHANGELOG.md#100-preview18) | `1.0.0-preview.18` | 0.3 h | ☑ Released |
| 9 | [The changes `1.0.0-preview.19` released](../CHANGELOG.md#100-preview19) | `1.0.0-preview.19` | 0.3 h | ☑ Released |
| 10 | [The changes `1.0.0-preview.20` released](../CHANGELOG.md#100-preview20) | `1.0.0-preview.20` | 1.5 h | ☑ Released |
| 11 | [The changes `1.0.0-preview.21` released](../CHANGELOG.md#100-preview21) | `1.0.0-preview.21` | 0.7 h | ☑ Released |
| 12 | [The changes `1.0.0-preview.22` released](../CHANGELOG.md#100-preview22) | `1.0.0-preview.22` | 1 h | ☑ Released |
| 13 | [The changes `1.0.0-preview.23` released](../CHANGELOG.md#100-preview23) | `1.0.0-preview.23` | 0.3 h | ☑ Released |
| 14 | [The changes `1.0.0-preview.24` released](../CHANGELOG.md#100-preview24) | `1.0.0-preview.24` | 0.7 h | ☑ Released |
| 15 | [The changes `1.0.0-preview.25` released](../CHANGELOG.md#100-preview25) | `1.0.0-preview.25` | 0.5 h | ☑ Released |
| 16 | [The changes `1.0.0-preview.26` released](../CHANGELOG.md#100-preview26) | `1.0.0-preview.26` | 0.3 h | ☑ Released |
| 17 | [The changes `1.0.0-preview.27` released](../CHANGELOG.md#100-preview27) | `1.0.0-preview.27` | 0.6 h | ☑ Released |
| 18 | [The changes `1.0.0-preview.28` released](../CHANGELOG.md#100-preview28) | `1.0.0-preview.28` | 0.3 h | ☑ Released |
| 19 | [The changes `1.0.0-preview.29` released](../CHANGELOG.md#100-preview29) | `1.0.0-preview.29` | 0.3 h | ☑ Released |
| 20 | [The changes `1.0.0-rc.1` released](../CHANGELOG.md#100-rc1) | `1.0.0-rc.1` | 31.5 h | ☑ Released |
| 21 | A backend's files read through Forma's build | — | — | *Unknown* |
| 22 | The examples gate at the Forma commit CI pins | — | — | *Unknown* |

## Needs a decision

None.

## The work

### 21. A backend's files read through Forma's build

The locale file rules hold for the formats each application reads its files through, as
[Linting rules](linting-rules.md#locale-files-loc0100loc0199) sets out. The features status left a backend's files
shipping through Forma's build as the work remaining: a test backend proved end to end, its format declared in its
project file, Forma's build embedding an application's files through it, the application answering a lookup through
`IStringLocale<T>`, and a run reading the same entry, as
[D14](../DECISIONS.md#d14-each-file-read-through-the-formats-of-the-build-that-reads-it) and
[D18](../DECISIONS.md#d18-every-format-a-projects-build-gives-each-file-through-its-own) decide. No record says whether
that proof is built.

### 22. The examples gate at the Forma commit CI pins

The three examples
[D19](../DECISIONS.md#d19-examples-that-prove-the-extension-points-held-to-localis-exact-report) sets out are built, and
the examples gate, `./build.ps1 -Part Examples`, part of the full gate, holds Locali's reports over each example and its
missteps to the expected ones, as the [examples design](accepted/examples-design.md#the-examples-gate) sets out. The
gate packs Forma's packages from the sibling checkout, which CI checks out at the commit `forma-commit.txt` pins,
Forma's `1.0.0-rc.1`. The features status left CI's pin as the work remaining, and no record says what it still needs.

## Outstanding work

None.

## Proposed

- **F# code read through the SDK's F# compiler** — Locali reads an F# project's locale files and builds its
  references, as [D4](../DECISIONS.md#d4-locali-reads-every-language-the-runtime-serves) and
  [D31](../DECISIONS.md#d31-a-run-compiles-an-f-reference-no-build-has-written) decide, and leaves its callsites unread.
  Compiling F# code through `FSharp.Compiler.Service` from the SDK's FSharp folder, as C# and Visual Basic compile on
  the SDK's Roslyn, would find F# callsites and read an F# application's own files. It waits for the maintainer to
  order it.

## Deferred

None.

## Rejected proposals

None.
