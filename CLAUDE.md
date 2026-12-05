# Forma.Locali

A standalone CLI localization linter. **.NET 11 · C# latest · console tool · binary name `locali`.**

The linter reads locale files against Forma's localization schema, and reads every `IStringLocale` callsite in C#, Visual Basic and Razor against what the runtime will do with it. It was extracted from the Forma repository and lives beside it; Forma remains both the source of the runtime it mirrors and its primary lint target.

Locali follows [Dev Workflows `v1.0.0-preview.8`](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.8/README.md), whose documents at that tag set its rules: versions, branches, commits, verification, records, releases, the package, and what a session does on its own. The README's *Dev Workflows* section states what the release leaves to Locali. This file holds only what is particular to Locali.

## Task guides

Detailed standards live in `.claude/skills/` and load on demand. Read the matching guide before starting that kind of work — each is authoritative for its area.

| Skill | Read it before |
|---|---|
| `forma-localization` | Touching anything that reads or writes the localization format — a rule, a fixture, a schema type |
| `forma-tests` | Writing or changing any test, or adding a test factory or fake |

## Source of truth

- Do use [README.md](README.md) for everything about the tool itself: the CLI, every rule and where it stays silent, the source layout, how to add a rule, and how the linter runs on the SDK's compiler. It is the authority; this file only says what the repository around it expects.
- Do read `.editorconfig` before writing C#; it is the authority on style, and the root file and `tests/.editorconfig` differ deliberately.
- Do treat the sibling **Forma** repository (`c:\Users\eyal\Development\Projects\formaui-net`) as the reference for how the runtime behaves; a rule is right when it reports exactly what `Forma.Framework.Localization` will get wrong at run time.
- Don't invent scope, status, or style rules when an authoritative file defines them.

## Solution structure

Four projects, one solution:

```text
Forma.Locali.slnx
├── src/Forma.Locali.Engine           # the engine: every rule, the linters, project loading, AddLocaliEngine
├── src/Forma.Locali                  # the `locali` tool around it; assembly name `locali`
├── tests/Forma.Locali.Engine.Tests   # the engine's tests
└── tests/Forma.Locali.Tests          # the tool's tests, and the loads only a run of the built tool shows
```

- Do keep the dependency on the runtime as cross-repository `ProjectReference`s from the engine into `..\formaui-net\src\Framework\Forma.Framework.Localization`, whose file layout and parsers the rules call, and `..\formaui-net\src\Framework\Forma.Framework.Localization.Json`, whose format reads the files. The Forma repository must sit beside this one, in a folder named `formaui-net`, for the solution to build.
- Do compile against the real runtime rather than re-implementing any of its parsing here; the linter's promise is that a rule and the runtime cannot disagree, and it keeps that promise by calling the runtime's own parser, plural rules, and schema types.
- Do keep a folder and its namespace in step from the project's root namespace, which is `Forma.Locali` in both source projects and `Forma.Locali.Tests` in both test projects, so `src/Forma.Locali.Engine/Rules/Files/` holds `Forma.Locali.Rules.Files`.
- Do reference the narrowest thing that supplies what the code uses, give every project its own reference for what it uses directly, and keep no reference no code uses.
- Don't add a Roslyn package with runtime assets, such as `Microsoft.CodeAnalysis.Workspaces`, or raise `Microsoft.CodeAnalysis.CSharp` or `Microsoft.CodeAnalysis.VisualBasic` beyond the API the code needs: the linter runs on the installed SDK's compiler, bound by `SdkCompiler`, and the README's *Roslyn Is The SDK's Compiler* section says why. Do leave `ExcludeAssets="runtime"` and `PrivateAssets="all"` on them and on the `Microsoft.Build` references, so none of them reaches the tool's package.

## Rules

- Do treat a false positive as the worst defect a rule can have: the linter runs in build gates, so a rule fires only where the failure is certain, and the README's *Where a rule stays silent* section is binding.
- Do follow the README's *Adding a rule* steps exactly — code in the catalogue and its `All` list, checker under `Rules/Files/`, `Rules/Sources/`, or `Rules/Projects/`, registration in `AddLocaliEngine`, registration in the matching test factory — because `LintCodesTests` enforces the catalogue and the family ranges.
- Do run a new rule over the sibling Forma repository's `src` before trusting it; the tree lints clean, so anything a new rule reports there is a false positive.
- Do write a diagnostic message as one sentence saying what is wrong and what the runtime does about it, matching the voice of the existing messages.
- Don't widen an existing rule and its message in one change without re-reading the README's table row for it; the row states what the rule reports and drifts silently.

## Comments and documentation

- Do spell behaviour the British way, the one exception to US English.
- Do re-read the README's rule tables and layout table after a change to a rule or to the source layout; they are where this repository drifts, and nothing in the build says so.

## Naming

- Do name a field, local, or parameter for the role its value plays rather than for its type or its mechanism, and spell it out; abbreviations and single letters belong to loop counters alone.
- Do name a checker `{WhatItChecks}Checker` and its file after it, reporting one `LintCode`; a rule that needs to report two different things is two rules.
- Do suffix asynchronous methods with `Async`.
- Don't leave a name that has drifted from what it holds; a rename is cheap and the compiler proves it.

## Build and verification

```powershell
./build.ps1                    # the fast gate: the documents' links, the build, both test projects, the format check
./build.ps1 -Part Documents    # the documents' links alone
./build.ps1 -Full              # the full gate: the fast gate, then the package packed and verified
```

No project sets `GenerateDocumentationFile`, so nothing reports an undocumented public member. Turn it on for one throwaway build to list them:

```powershell
dotnet build Forma.Locali.slnx -p:GenerateDocumentationFile=true --no-incremental -v:q -nologo |
    Select-String CS1591
```

- Do run a change's affected set as the README's *Dev Workflows* section states it.
- Do run the `CS1591` sweep after adding or changing public API, and ignore the hits under `tests/`, which are test method names.
- Do finish by running the tool itself over the sibling Forma repository when a change touches what a rule reports:

  ```powershell
  dotnet run --project src/Forma.Locali -- --path ../formaui-net/Forma.slnx --exclude "*/Fixtures/*"
  ```

## Working agreement

- Do keep changes minimal and on-scope.
- Don't retrofit new conventions onto existing code unless asked.
