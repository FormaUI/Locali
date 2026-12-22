# Requests

The requests between Locali and other projects, as Dev-Workflows'
[Requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.3/docs/requests.md) sets out. Each says
what was needed, never which consumer asked.

## Filed with other projects

Each request Locali files keeps its number here until Locali takes the release that answers it, in the commit that
names that release. The next is L8.

### L7. A consumer's test of a .NET tool candidate runs that candidate

*Filed with Dev-Workflows on December 22, 2026, as Dev-Workflows' 23*

- **Needed:** [How a consumer tests a candidate](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.3/docs/requests.md#how-a-consumer-tests-a-candidate)
  says how to keep a candidate that is a .NET tool from standing in for another build of the same version. Restoring
  it into a package cache of its own doesn't, since .NET's local tools resolve through a cache of the machine's
  own, `~/.dotnet/toolResolverCache`. It maps each tool's package id and version to the path a restore found it at,
  and .NET trusts the entry without checking that path. The case: a candidate replaced at the same version after its
  first round was restored into a new package cache for the retest. `dotnet tool restore` reported success and
  restored nothing, and the tool ran the first round's build, whose report was byte-identical to the first round's.
  After the release, a restore and a reinstall of the tool still found the first round's removed folder. Only
  removing that version's element from the tool's entry, `toolResolverCache/1/<package id>`, made the restore take
  the published package. A candidate installed into a tool path of its own, `dotnet tool install --tool-path`, ran
  the replacement.
- **Why:** Locali is a .NET tool its consumers take through their tool manifests. A retest that runs the earlier
  build passes on the code it was meant to replace, and a take after the round can run the candidate rather than the
  published package. Locali `1.0.0-rc.1`'s retest was caught only because the consumer compared the tool's
  assembly with the first round's.
- **Meanwhile:** Locali tells a consumer retesting a candidate replaced at the same version to install it into a tool
  path of its own, and to remove that version's element from the resolver cache before taking the release.
- **Done when:** a Dev-Workflows release says how a consumer tests a .NET tool candidate so the run takes the
  candidate it was given, and so the consumer's take after the round runs the published package.

## Answered for other projects

The requests other projects filed with Locali, newest first: each under Locali's number, with what was needed, the
release the maintainer plans to answer it in while it's open, and the release that answers it. The next is 5.

### 4. A run checks each localization package it bundles, not the core alone

*Answered in `1.0.0-rc.1`*

- **Needed:** Forma's packages will each carry the version of the latest Forma release that changed it, so
  `formaui-net.Framework.Localization.Json` can move while `formaui-net.Framework.Localization` doesn't, and a project
  checked by the core's version alone can look matched while Locali reads its files apart from its runtime. Each line
  of `forma-targets.json` gains `packages`, the version of each component Locali bundles, by package id, written from
  the targeted Forma release's `release-manifest.json` as a release is prepared and held to it by the release check.
  `forma-commit.txt` stays, the commit the Forma tag points to. A run reads the version each project resolves for each
  component it uses, offline, and compares it with the record, under the rules the core's version follows now: a
  difference is uncertainty, findings resting on behaviour the components may not share are inconclusive,
  `--strict-runtime` covers each component, and a matching Locali release is recommended where one is recorded.
- **Done when:** a Locali release records the packages of the Forma release it targets and checks each component, and a
  Forma release that changes only other packages leaves a project matched.
- **Answer:** the last line of `forma-targets.json` lists the version of each package Locali bundles, and the release
  check holds it to the release manifest of the Forma release it names. A run checks each package a project takes
  against it, as [D34](decisions.md#d34-each-package-locali-bundles-checked-at-its-own-version) decided: a project
  is mismatched where any package is at another version, LOC0030 reports each such package under `--strict-runtime`,
  and the JSON report lists each package's version.

### 3. A run reads a referenced project's built assembly where design-time builds keep no reference assembly

*Answered in `1.0.0-preview.29`*

- **Needed:** a project whose design-time builds write their intermediates apart from its build's never has a
  reference assembly where a run looks for one, so every project it references was compiled from source, unless a
  property of its own sent the design-time builds back. A run over it needed to lint at the speed of a built tree
  without that property.
- **Answer:** where a reference assembly is missing, the run reads the assembly the referenced project's build wrote,
  and compiles from source only the references neither leaves on disk. The console and the JSON report count the
  references read each way.

### 2. A run given one project judges only the globs within what it reads

*Answered in `1.0.0-preview.28`*

- **Needed:** a project that gates each of its projects alone, with one `.locali.json` for all of them, got a LOC0021
  warning in each run for every glob naming another project's files.
- **Answer:** a glob that can match a file outside what the run reads, the folder of the solution or project it was
  given, the directory or the one file, is no longer LOC0021 for matching nothing. A hint naming an assembly the run
  neither builds nor references is LOC0021 only in a run reading the configuration's whole folder.

### 1. A run given a solution reads only the files of the projects it loads

*Answered in `1.0.0-preview.27`*

- **Needed:** a folder beside a solution's projects, kept on one machine for throwaway projects, failed a run there
  with what its experiments held, and an `excludeFiles` glob naming it was a LOC0021 warning on every clone without
  it.
- **Answer:** a run given a solution or a project reads the files of the projects it loads, and an `excludeFiles` glob
  that matches no file is no longer LOC0021.
