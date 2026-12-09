# Requests

The requests between Locali and other projects, as Dev Workflows'
[Requests](https://github.com/AlonSoft-net/Dev-Workflows/blob/v1.0.0-preview.17/docs/requests.md) sets out. Each says
what was needed, never which consumer asked.

## Filed with other projects

Each request Locali files keeps its number here until Locali takes the release that answers it, in the commit that
names that release. No request is open; the next is L1.

## Answered for other projects

The requests other projects filed with Locali, newest first: each under Locali's number, with what was needed, the
release the maintainer plans to answer it in while it's open, and the release that answers it. The next is 4.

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
