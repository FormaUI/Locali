# Requests

The requests between Locali and other projects, as Dev-Workflows'
[Requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-rc.1/docs/requests.md) sets out. Each says
what was needed, never which consumer asked.

## Filed with other projects

Each request Locali files keeps its number here until Locali takes the release that answers it, in the commit that
names that release. The next is L7.

## Answered for other projects

The requests other projects filed with Locali, newest first: each under Locali's number, with what was needed, the
release the maintainer plans to answer it in while it's open, and the release that answers it. The next is 5.

### 4. A run checks each localization package it bundles, not the core alone

*Open. Forma's `1.0.0-preview.32`, its first release under package versions of their own, publishes every package at
one version, so the core's version holds for it; a package can stay at its version while others move from the release
after. Dev-Workflows' `1.0.0-rc.3` carries the command that reads a release's manifest, and Locali takes it once Forma
releases `1.0.0-rc.1`, as [D33](decisions.md#d33-locali-takes-dev-workflows-rc3-once-forma-releases-100-rc1) decided;
the maintainer hasn't planned the release that answers it.*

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
