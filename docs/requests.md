# Requests

[Roadmap](roadmap.md) · [Changelog](../CHANGELOG.md)

The requests between Locali and other projects, as Dev-Workflows'
[Requesting](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.11/docs/requesting.md) sets out, newest
first. Each is under Locali's number, and says what was needed, never which consumer asked.

- **A request another project filed with Locali** gives the release the maintainer plans to answer it in while it's
  open, and the release that answers it.
- **A request Locali files with another project** gives the producer's number for it once the producer has one, and
  stays until Locali takes the release that answers it, in the commit that names that release.

The requests Locali filed before request 5 are numbered apart, from L1 to L7, and each was closed by the take of the
release that answered it. The next number is 6.

## 5. The verification runs take less time, measured

*Open · changes the repository alone, so no release answers it*

- **Need** — faster builds, test runs and gates, each change kept only where paired runs before and after it show it
  helps under the machine's usual load, and none giving up correctness, determinism, isolation or coverage. From
  2026-11-09 to 2026-12-29 the fast gate took a median 202 s, `dotnet test` outside a gate 39 s, and `dotnet build`
  outside a gate 45 s, over the runs of 20 s or more. In order, it asks for:
  1. what a test run's fixed cost is, a median 14.7 s outside the test platform even with `--no-build`;
  2. tests run on the build already on disk;
  3. the test environment's start-up;
  4. shared infrastructure, with each test kept isolated;
  5. independent steps run concurrently, within the machine's room;
  6. fewer whole-solution operations;
  7. the slowest checks that remain.
- **Acceptance** — the requester holds, for each change, what it changed and its paired runs, with the difference against
  the spread between runs of one commit, and for each item left unchanged, what was found.

## 4. A run checks each localization package it bundles, not the core alone

*Answered · `1.0.0-rc.1`*

- **Need** — Forma's packages will each carry the version of the latest Forma release that changed it, so
  `formaui-net.Framework.Localization.Json` can move while `formaui-net.Framework.Localization` doesn't, and a project
  checked by the core's version alone can look matched while Locali reads its files apart from its runtime. Each line
  of `forma-targets.json` gains `packages`, the version of each component Locali bundles, by package id, written from
  the targeted Forma release's `release-manifest.json` as a release is prepared and held to it by the release check.
  `forma-commit.txt` stays, the commit the Forma tag points to. A run reads the version each project resolves for each
  component it uses, offline, and compares it with the record, under the rules the core's version follows now: a
  difference is uncertainty, findings resting on behaviour the components may not share are inconclusive,
  `--strict-runtime` covers each component, and a matching Locali release is recommended where one is recorded.
- **Acceptance** — a Locali release records the packages of the Forma release it targets and checks each component, and a
  Forma release that changes only other packages leaves a project matched.
- **Answered in** — the last line of `forma-targets.json` lists the version of each package Locali bundles, and the release
  check holds it to the release manifest of the Forma release it names. A run checks each package a project takes
  against it, as [D34](decisions.md#d34-each-package-locali-bundles-checked-at-its-own-version) decided: a project
  is mismatched where any package is at another version, LOC0030 reports each such package under `--strict-runtime`,
  and the JSON report lists each package's version.

## 3. A run reads a referenced project's built assembly where design-time builds keep no reference assembly

*Answered · `1.0.0-preview.29`*

- **Need** — a project whose design-time builds write their intermediates apart from its build's never has a
  reference assembly where a run looks for one, so every project it references was compiled from source, unless a
  property of its own sent the design-time builds back. A run over it needed to lint at the speed of a built tree
  without that property.
- **Answered in** — where a reference assembly is missing, the run reads the assembly the referenced project's build wrote,
  and compiles from source only the references neither leaves on disk. The console and the JSON report count the
  references read each way.

## 2. A run given one project judges only the globs within what it reads

*Answered · `1.0.0-preview.28`*

- **Need** — a project that gates each of its projects alone, with one `.locali.json` for all of them, got a LOC0021
  warning in each run for every glob naming another project's files.
- **Answered in** — a glob that can match a file outside what the run reads, the folder of the solution or project it was
  given, the directory or the one file, is no longer LOC0021 for matching nothing. A hint naming an assembly the run
  neither builds nor references is LOC0021 only in a run reading the configuration's whole folder.

## 1. A run given a solution reads only the files of the projects it loads

*Answered · `1.0.0-preview.27`*

- **Need** — a folder beside a solution's projects, kept on one machine for throwaway projects, failed a run there
  with what its experiments held, and an `excludeFiles` glob naming it was a LOC0021 warning on every clone without
  it.
- **Answered in** — a run given a solution or a project reads the files of the projects it loads, and an `excludeFiles` glob
  that matches no file is no longer LOC0021.
