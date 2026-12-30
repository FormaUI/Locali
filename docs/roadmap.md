# Roadmap

## Progress

**Latest release** [`1.0.0-rc.1`](../CHANGELOG.md#100-rc1) · **[On dev](#on-dev)** No version chosen

**Current focus** Locali's verification runs take less time, as [request 5](requests.md#5-the-verification-runs-take-less-time-measured) asks.

### In progress

| # | Work | Target | Stage | Next step |
| ---: | --- | --- | --- | --- |
| 24 | Verification runs that take less time, as [request 5](requests.md#5-the-verification-runs-take-less-time-measured) asks | — | Awaiting approval | Land the parallel tests and the gate's concurrent checks once xUnit 4 is decided |

### Next

*None.*

### Blocked

*None.*

## Needs a decision

| Question | Recommendation | Affects |
| --- | --- | --- |
| Do the test projects move from xUnit 3 to xUnit 4? | Yes: it runs the tests of one class in parallel, which takes the code gate from 193 to 360 s down to 58 to 89 s, and Forma's tests run on it | 24 |

## On dev

| # | Change | Target | Model time |
| ---: | --- | --- | --- |
| 23 | The package's individual versions, with its release manifest, as [D39](decisions.md#d39-localis-package-takes-its-version-from-the-comparison-pass-and-every-release-publishes-it) decides | — | 0.4 h |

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
