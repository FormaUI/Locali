# Linting rules

Every rule `locali` reports, one entry each. An entry says what the rule reports, why it
matters at run time, what fixes it, and where it deliberately stays silent. The linting
configuration reports under 100, a file rule in the 100s, and a callsite rule in the 200s, so
the range names the family.

An **error** is something the runtime will get wrong; a **warning** is something worth changing
that still loads. A default run reports errors; `--severity warning` reports both.

Only a diagnostic fails a run. A run also says what it couldn't verify, as the next section sets
out, and writes an obsolete notice where the linting configuration names a rule or an entry
Locali has retired, as [the linting configuration](#linting-configuration-loc0020loc0099) sets out; neither
fails a run.

## Projects on another version of the runtime

A project that takes a package of Forma's localization runtime Locali bundles at another version
than the one Locali targets of it may define what Locali's runtime doesn't. In such a project, a
finding that rests on a construct Locali's runtime doesn't define, or supports at another value,
is **inconclusive**, and so is every finding that depends on that construct. An inconclusive
finding never fails a run: the summary counts them, `--verbose` lists each under its code, and the
JSON report lists them for each project. Every other finding is reported at its severity, whatever
the version.

A finding is inconclusive where it rests on:

- a key of the runtime's config file the runtime doesn't read, or a path token it doesn't know,
  under LOC0022;
- a `SchemaVersion` of three numbers other than the one Locali's runtime defines, under LOC0106;
- a metadata field the schema doesn't define, under LOC0107;
- a `$shared` that follows only reserved entries Locali's runtime doesn't define, under LOC0114;
- a reserved entry or section Locali's runtime doesn't define, under LOC0115;
- an expression's keyword or field Locali's runtime doesn't define, under LOC0203;
- a finding of a file's format that no rule names, where the format says it rests on a construct
  the runtime doesn't define or supports at another value, under LOC0126.

A finding at a reserved entry or section Locali's runtime doesn't define, or beneath one, depends
on it, and so does every finding in a file whose schema is of another major. JSON that stops
parsing, under LOC0100, and a duplicate key, LOC0111, hold whatever the version. A project rule's finding may depend on any of the project's
files and lookups, so it's inconclusive wherever they hold one of these constructs, except
LOC0030, which is about the version itself.

## Each project's formats

A project's build says the formats its locale files are read through, and the run reads each file
through the format whose extension its name ends with, as Forma's runtime does. The run asks each
project's build through Forma's `GetLocaleFileFormats` target, in the build it runs to load the
project, for each format's extension and implementation type. A format declares itself with one
`LocaleFileFormat` item in its project file, which reaches a project through the format's package
or its project reference, and Forma's JSON backend, `Forma.Framework.Localization.Json`, declares
the format for `.json`. The localization core's `LocaleFileFormat` attribute, read from the
metadata of the assemblies the project references, says which of them holds each implementation.
An F# project's build is asked too, so its locale files are read while its callsites go unread,
and a lookup in C# or Visual Basic on one of its types is checked against them. Where no build
has written the F# project's assembly, the run has the SDK's F# compiler write its reference
assembly, so the F# project's types resolve in the projects referencing it. The compiler is the one
the project's build runs through the .NET host, and it runs only where the F# project is restored
and every reference and source file its arguments name is on disk, so a lookup on an F# type
whose project references another no build has written, or whose project the compiler fails on,
goes unchecked, under `notCompiled`.
The run lists such a project as one whose code went unread, in the console after the summary and
in the report, which never fails a run.
An F# library is read in the reading of each application referencing it, and an F# project is no
application of the run, since placing an application's own files takes its code.

- A file whose name ends with a format's extension is one of the project's locale files, read
  through that format, and a file ending with none is no locale file, as to its runtime. The
  extension is matched as written, as the build embedding the file matches it, so `he.JSON` is no
  file of the format for `.json`. No format takes precedence over another.
- A file the project's build compiles into a binary resource is no locale file, whatever its
  extension, since the build embeds the compiled stream in its place. The SDK compiles each `.resx`
  and `.restext` resource that names no type, such as a designer's `Properties/Resources.he.resx`;
  Forma's build from `1.0.0-preview.32` names a type that keeps each locale file it embeds as
  written.
- An application reads its own files and lookups, and those of each project it references,
  directly or through another, through the formats its build gives. A test project speaks for no
  application.
- An application reads a locale pack of the run it reaches only where its runtime reads the
  pack, as LOC0128 sets out: where its build, or the build of an assembly it references, records
  the pack. Any other pack it reaches is unread in the application's reading and answers none of
  its lookups. An application running code that writes `LocalizationOptions.LocalePacks`, or code
  the run can't read that may, reads every pack it reaches. Applications share a reading only
  where they leave the same packs unread.
- A library's build hands an application the files of its own formats and each file it embeds
  by name, whatever its extension, but for one it compiles. In an application's reading, a
  library's locale files are those of these the application's formats read.
- A library's file of another format that its build copies beside its output, or its published
  output, reaches the application's folder, where the host's folder may read it as the host's
  own, so the run lists it unread in the application's reading. Any other file of another
  format reaches no application. Where the library's build can't say its formats, or the run
  didn't read its items, the run lists unread each file the library may hand over.
- A project no application of the run references is read on its own, through its own formats,
  and so is each project it references, for its lookups.
- A project that applications read through different formats is read in each of their readings.
  A finding that holds in only some of them names the applications it holds in, as in "This holds
  for 'Contoso.App'.", and applications reading through the same loaded formats share one reading.
- A project on Forma's runtime `1.0.0-preview.31` or earlier reads its `.json` files through
  Forma's JSON, the format the tool carries, since its runtime reads JSON alone, and so does a
  project whose build has no `GetLocaleFileFormats` and that compiles against no runtime. A
  project on a later runtime whose build gives no format has no locale file, since its runtime
  reads none.
- A project owns the files beneath its folder and each file it embeds from elsewhere. A `.json`
  file no project of the run owns is read through Forma's JSON, and a file of another extension
  no project owns goes unread.
- Forma's JSON is told by its implementation rather than by its extension, and is read through
  the tool's own copy. A build declaring it for another extension is LOC0033, and another format
  for `.json` files is another format.
- A format the tool doesn't carry is loaded from the runtime assembly the project's build copies,
  into a load context of its own, wherever a project the reading reaches has a file of its
  extension. The context binds Forma's localization core, and the culture library beneath it, to
  Locali's own, .NET's shared framework to the framework's, and every other dependency to the
  project's runtime assets alone. Those are the assemblies the project's build runs: each
  reference's runtime assembly, each file the build copies beside the application, and each
  assembly of another shared framework the project references, as ASP.NET Core's, from its
  installed version. Projects whose backend and runtime assets are the same files share one
  context for the run, kept apart from a project whose runtime can't be held to a version. The backend
  runs in Locali's process; its context separates its dependencies, and it isn't a sandbox.
- Where a format can't be loaded, the run reads none of the files of its extension: LOC0031
  reports a runtime assembly that isn't on disk, LOC0033 a format that can't be used, and a
  project on another version of the runtime isn't read through such a format at all. Where no
  assembly the project references holds a format's implementation, its files go unread as well.
- The run can't ask a project's build for its formats where:
  - the project was loaded without its restore output, which LOC0216 reports alone;
  - its build has `GetLocaleFileFormats` and the target didn't succeed, where the reason names the
    first error the build reported;
  - it would not load;
  - its build has no `GetLocaleFileFormats` and the version of the runtime it takes can't be
    read.

  The run reads none of such a project's files, in its own reading or an application's, and
  takes none of them for a locale file.

A project whose files the run reads none of may keep any of its entries in them, so no rule reads
its files together, and no rule holds its lookups, or a lookup of one of its types, to a type's
entries. The rules over names still hold each file that is certainly one of its locale files,
such as LOC0025.

A file the run leaves unread beside files it reads leaves the rest checked. Such a file is one of
a format the run can't load, one a loaded format throws reading, or one of a locale pack that no
project of a reading references, which is unread in that reading, whatever its extension. A file
of a pack the reading's applications reference and leave unrecorded is unread too, and keeps no
entry, since their runtime never reads it. Any other such file may
keep any entry for the types of the assembly it localizes, its project's or the one a pack's file
names, in the culture its name gives it. So a finding that an entry or a type's localization is
missing is **inconclusive** where such a file may supply it, in a culture the finding concerns:
one localizing the type's assembly, or one of the application whose lookup reads the type, named
for the type's assembly as an application's files for another assembly are. That holds for
LOC0119, LOC0207 and LOC0217. An inconclusive finding never fails a run: the summary counts them
apart from those of a project on another version, `--verbose` lists each under its code, and the
JSON report counts them and lists each under its project's `formats`. Every other finding of the
project is reported, and a lookup such a file may answer counts as short of fully checked, for
`unavailableFormat`.

A restored project holding files of its own that the run doesn't read through their format, with
no diagnostic saying so, as a format the tool doesn't carry in a project on another version of
the runtime, is a **notice**, which never fails a run. The summary counts those projects, and counts each locale
file the run left unread, whatever left it so. `--verbose` lists each such project and file with
why, and the JSON report's `formats` lists, for each project the run checks, each format it was
read through and the files the run read and left unread for it.

## Linting configuration (LOC0020–LOC0099)

Two files configure two things. `.locali.json` is the linter's own, and a run reads one: the
nearest found at or above the path the run was given, so the solution, a project, and a single
file all lint under the same file, and one beneath it is not read and is reported. The runtime
never reads it. `.locale.json` is the runtime's: one optional file per assembly, at its
project's root, which the linter reads through the runtime's own reader and never writes a key
of its own into.

```json
{
  "localeSources": {
    "**": ["pack", "host"],
    "src/Forma.AddOns/*": ["embedded"],
    "src/Forma.Blazor.Showcase/**": ["embedded", "pack", "host"]
  },
  "ignoreDiagnostics": {
    "**/Forma.Blazor.Showcase/**/LocalizationPage.razor": ["LOC0207"]
  },
  "excludeFiles": ["*/Fixtures/*"],
  "hints": {
    "localeMembers": [
      {
        "assembly": "Forma.Blazor",
        "type": "Forma.Blazor.Components.FormaComponentBase",
        "member": "L",
        "typeMember": "LocaleSourceType"
      }
    ],
    "localeKeys": [
      {
        "assembly": "Forma.Blazor",
        "type": "Forma.Blazor.Components.FormaComponentBase",
        "method": "T",
        "parameter": "key",
        "locale": "L"
      }
    ]
  }
}
```

`ignoreDiagnostics` pairs a glob with the rules a file it matches is left out of, and is the one
place a per-file exception is written, since a locale file holds entries and nothing a tool
reads. `excludeFiles` mirrors `--exclude`, so a fixture folder is excluded once rather than on
every invocation. Globs are case-insensitive, written with forward slashes, `*` and `**` both
spanning separators, and read relative to the folder the file sits in. Comments and trailing
commas are allowed, as in a locale file. Leaving a diagnostic out is never silent: it is counted
in `suppressedCount` and named in the console brief.

A rule Locali has retired reports nowhere, so an `ignoreDiagnostics` line still naming one leaves
nothing out, and an entry it has retired, `formats`, is read for nothing, since each project's
build says its formats. The run writes an **obsolete notice** at the name, under no code, which
never fails a run, at any severity, and the JSON report lists each under `obsolete`:

```text
.locali.json(3,42): obsolete: 'LOC0117' is a rule this linter has retired, so naming it leaves nothing out.
```

Deleting the name ends the notice.

`localeSources` pairs a glob with the places a locale file it matches may come from, any of
`embedded`, a file the assembly embeds in itself, an application's for other assemblies
included; `satellite`, one the build moves into a satellite assembly; `pack`, one a locale pack
carries; and `host`, one in the `.locales` folder at the project's root that the project copies
beside the application rather than embeds. An allow list cannot be merged, so the last line
matching a file speaks for it: lines are written general first and specific after, and a line
that allows nothing, `"**": []`, put first, makes every locale file one a later line has to
claim. A file no line matches has no policy. A locale pack's file is matched where it stands in
the project it localizes, the one building the longest assembly name its name starts with, at
its path in the pack with that assembly's folder left out, so the line over that project says
whether its entries may come from a pack; a file naming no project of the run is matched where
it sits. LOC0025 reports a file from a place its line does not allow, and LOC0021 a line that is
the last match for no file.

`hints` states what the linter cannot read in the code, and changes nothing the runtime does.
`localeMembers` lists members whose locale is read for the type another member of the same
instance returns: the assembly and the type's full metadata name, ``FormaInputBase`1`` for a
generic, declaring the member; `member`, the property returning `IStringLocale`; and
`typeMember`, the property returning `Type`, on that type or one it derives from. A hint is
written for that one declaration: a member overriding or hiding it is a declaration of its own,
read by the flow alone, while an instance that keeps it reads the type member as its own type
overrides it, in source or in the compiled code of the assembly the build runs, so
`typeof(Panel)` names `Panel` and `GetType()` the instance's own type. `localeKeys` lists
methods that look a parameter up as a key: the assembly and the type declaring the method;
`method`, its name, every overload taking text as the parameter alike; `parameter`, the key; and
where the locale it reads comes from, either `locale`, a parameter of the method or a property
or field of its type returning `IStringLocale`, or `typeParameter`, a type parameter of the
method naming the type, as `LocalizableText.For<TSource>` names it. A method a call may run an
override of is never one: it is virtual or abstract, or an override left open.

A library keeps the hints for its own members in a `.locali-hints.json` at its project's root,
an object holding a `localeMembers` list and a `localeKeys` list, and ships it at its package's
root: `<None Include=".locali-hints.json" Pack="true" PackagePath="" />`. The hints travel with
the library: a run building it reads the file for each project of the run, unasked, so the hints
are held to the code they describe, and a run restoring it reads the copy each package carries,
unasked, from where each project of the run restored the version it references. A library's file
names only the assemblies the library builds or ships, and a hint for another library's assembly
is written in the application's `.locali.json`. What is wrong in a package's file is reported as
a warning, since the run restoring the package cannot change it. A repository's `.locali.json`
never travels with its packages.

The flow follows a hinted member without any hint first, so no hint vouches for itself or
another. Where it reaches the member's type on its own, the hint is verified when it reads the
same type and set aside, which LOC0029 reports, when it reads another; where it reaches none, as
over a compiled library, the hint's type is the one read, and a finding resting on it names the
hint. A key hint for a method the run builds is held to the method's body, and to the body of
each method of the run it passes the key on to: every lookup of the parameter there must be
reached with the call's text as written on every path that text does not decide, in the locale
the hint names, and a body that does not bear the hint out sets it aside, which LOC0029 reports.
A hint the body bears out answers for the calls a library's consumers make, which their own runs
read, so the method's key is not counted unchecked; and in a run that only references the
method, every call to it is a lookup of the key it passes, in the locale the hint names. LOC0028
reports a hint naming what is not there, LOC0029 two hints relating one member to different type
members, or one method differently, which leaves it to neither, and LOC0021 a hint naming an
assembly that a run reading the configuration's whole folder neither builds nor references.

### LOC0020 — The linting configuration cannot be read

**Reports.** A `.locali.json` or a `.locali-hints.json` that is not readable JSON or does not
follow its shape, as a glob written empty does not, or a `.locali.json` naming a rule this
linter does not define and never retired, in either list. A restored package's `.locali-hints.json` is reported as a warning,
since the run cannot change it.

**Why it matters.** A typo in a rule identifier would silence nothing and say nothing; the file
is refused instead. The rule over `.locali.json` itself can never be named in its own
`ignoreDiagnostics` list.

**What fixes it.** Correct the file; the message names the key or the identifier it refused.

### LOC0021 — An entry applied to nothing

**Reports.** A glob in `ignoreDiagnostics` that matched no file the run reached, a
`localeSources` line that is the last match for no locale file of a project beneath the path,
because none matches it or a later line claims every file it matches, or a hint naming an
assembly no project of the run builds or references.

**Why it matters.** A file moved out of the tree is exactly when its exceptions go stale, and an
exception that names nothing sits unnoticed until it excuses the wrong file. A `localeSources`
line outlives the files it was written for the same way, or is written after a broader line that
already claims its files, and then reads as a policy nothing is held to.

**What fixes it.** Delete the entry, point it at the file's new place, or move the line after
the broader one that overrides it.

**Silent where.** An `excludeFiles` glob is held to nothing, as `--exclude` is: the folder it
names, such as a sandbox or a build's output, may exist on one machine alone. Every other glob
is held only to what the run reads: the folder `--path` names, the folder the solution or
project it names sits in, or the one file it names. A glob is reported only where every path it
can match, each starting with its text up to the first wildcard, lies there, so a run given one
project, or a solution in a folder below the configuration's, says nothing of an entry written
for the rest of the tree. A hint is held only to a run reading the configuration's whole folder,
since the project building the assembly it names may sit anywhere beneath it. An
`ignoreDiagnostics` glob is held to every file beneath the path, read or not, so one written for
a project that another solution in the same folder builds counts as applied in either solution's
run. A `localeSources` line counts as applied for every locale file it is the last match for,
whether or not the file's source could be told, and whether or not the run loads the project
the file belongs to, so one written for a project that another solution in the same folder
builds counts as applied in either solution's run as well. It counts as applied for every file
that may be a locale file of a project whose formats its build couldn't say, as
[Each project's formats](#each-projects-formats) sets out, a pack's file where it stands in the
project it localizes.

### LOC0022 — The runtime's config file is wrong or misplaced

**Reports.** A `.locale.json` that is not readable JSON, names a key the runtime does not read,
gives a value the runtime would refuse, is one of two embedded for an assembly, is embedded
anywhere but the project's root, sits in a host's `.locales` folder, or sits anywhere in a
locale pack.

**Why it matters.** The runtime passes over a key it does not read, so a misspelled one steers
nothing; it refuses every lookup in an assembly that embeds two config files; it reads a file
embedded beneath the root as the assembly's all the same, so the one place it may sit is stated
at lint time; and it reads no config from a host's folder or a locale pack at all, reading each
of their names from the root namespace the assembly it names declares for itself.

**What fixes it.** Keep the keys to `rootNamespace`, `rootDir`, `localesDir` and `paths`, each
as the runtime spells it; a malformed path is reported at the token that is wrong. Embed one
file, at the project's root, and lay none in a host's folder or a locale pack.

**Silent where.** The file reads cleanly and sits where it belongs. The type-bound rules then
read the project's files through it, as the runtime does. In a project on another version of
the runtime, a key the runtime doesn't read and a path token it doesn't know are inconclusive, as
[Projects on another version of the runtime](#projects-on-another-version-of-the-runtime) sets
out.

### LOC0023 — The root namespace holds none of the project's types

**Reports.** The root namespace the runtime counts a type's name from, `rootNamespace` in the
project's `.locale.json` or the assembly's name where none is declared, when no type of the
project is under it. A declared one is reported at the config file; an undeclared one at the
project, and only where the project embeds a locale file of its own, any but an application's
file whose longest assembly name is another's, or a locale pack places a file for it under the
root and nowhere else.

**Why it matters.** A project's `RootNamespace` and its config's `rootNamespace` drift apart when
one is renamed without the other, or when a project whose root namespace is not its assembly's
name never declares it. The runtime then reads every type by its full name, so the embedded
files still load, but a host's folder or a locale pack laying the assembly's files out by the
root namespace reaches no type, without a word.

**What fixes it.** Declare the namespace the project's types share as `rootNamespace`; the
report names the project's own `RootNamespace` where the types sit under it.

**Silent where.** A type of the project is under the root namespace, whatever the project's
`RootNamespace` says, since the runtime never reads that; the project declares no types, or did
not compile; the project's items could not be read, so no config file is known to be embedded;
a locale pack's files for the project spell full type names rather than the root, which the
runtime reads for a type outside it; or the config file will not read, which is LOC0022's.

### LOC0024 — A pack file names an assembly the solution does not have

**Reports.** A culture-named file of a locale pack, a project declaring `IsLocalePack`, whose
name, read without its culture, starts with no assembly a project of the solution builds or
references. It is reported at the file, naming what the file stands for.

**Why it matters.** A pack's file names are the only thing that says which assemblies it
localizes, and the runtime matches a name to an assembly by its start and nothing else. A
misspelled name loads with the pack, answers no lookup, and every type it was written for renders
in the source language without a word.

**What fixes it.** Start the name with the assembly's exactly, `Forma.Blazor.Composer` rather than
the namespace its types share, in a folder, `Forma.Blazor.Composer/he.json`, or after a culture
folder, `he/Forma.Blazor.Composer.json`.

**Silent where.** The run named a project or a directory rather than a solution, since only a
solution lists every project a name could start with; a project of the solution did not compile,
or is one whose code the linter does not read and whose build never reached its compiler, so its
assembly's name cannot be told; the
name starts with an assembly a project references from a package, whose types are out of reach;
or the pack's items could not be read.

### LOC0025 — A locale file from a source the configuration does not allow

**Reports.** A culture-named locale file that comes from a source the last `localeSources` line
matching it does not name: embedded in the assembly, moved into a satellite assembly, carried by
a locale pack, or copied beside the application from the `.locales` folder at the project's
root. A pack's file is held to the line over the project it localizes, so a pack's files for an
assembly whose line allows embedding alone are reported one by one. It is reported at the file,
naming the source it comes from and the sources the line allows.

**Why it matters.** The runtime reads every source it finds, so a repository that keeps its
entries in packs cannot tell from a build that someone embedded a Hebrew file in an
assembly again: both load, the pack wins where they share a key, and the stray file answers
alone where they do not. The rule turns the repository's choice of where entries live
into something the gate holds it to.

**What fixes it.** Move the file to a source its line allows, or add a later `localeSources`
line for the tree that keeps its files there, as an application does for the strings it embeds
itself.

**Silent where.** No `localeSources` line matches the file, since the policy is the
repository's to declare; the file is not named for a culture; the project's items could not be
read, so whether it embeds the file cannot be told; or the project neither embeds the file nor
keeps it in its host folder, or a satellite assembly holds it under a name whose culture is not
the satellite's, which LOC0124 reports, so the runtime never reads it and no source answers for
it. It is a warning because the file loads.

### LOC0026 — A `.locali.json` the run does not read

**Reports.** A `.locali.json` found beneath the path the run was given, other than the one the
run reads, and for a solution or a project, one among the projects the run loads or in a folder
above one of them. It is reported at that file.

**Why it matters.** A run reads one `.locali.json`, the nearest at or above the path it was
given, and merges nothing from any other. A second file beneath it was written expecting to
apply, and every exclusion, exception, and source it names applies to nothing.

**What fixes it.** Move its entries into the file the run reads, with paths written from
there, and delete it.

**Silent where.** The only `.locali.json` beneath the path is the one read. A run given a
folder above every configuration reads none, and then reports each it finds. A run given a
solution or a project is silent on one in a folder no project it loads owns or sits beneath,
such as a sandbox's, since it reads nothing there.

### LOC0027 — An assembly named for a culture

**Reports.** A part of the root namespace the build embeds a project's locale files under, the
assembly's name unless the project names another, that is a culture written exactly as .NET
names it, `Contoso.my.Widgets`, where the project embeds a file under it. It is reported at the
project, naming the part and a file the runtime misreads.

**Why it matters.** The runtime takes the first part of a file's name that is a culture as the
file's culture, and an embedded file's name starts with the root namespace, so every file the
project embeds is read for that culture instead of its own, and a type renders in the source
language for every reader of the culture its files were written in.

**What fixes it.** Rename the assembly or the root namespace, here, where it is built, the one
place the name can change.

**Silent where.** The part is a culture in another case, `He`, which .NET does not name; the
project embeds no locale file under the root namespace, or its items could not be read; every
file it embeds there is one a satellite assembly holds under a name whose culture is not the
satellite's, which the runtime never reads and LOC0124 reports; the project did not compile; the
project is a locale pack, whose files are embedded under their paths alone; or the assembly's
name holds the culture and the root namespace another name, since the files the name misreads
are then an application's or a pack's, and LOC0024 reports a pack's.

### LOC0028 — A hint names what is not there

**Reports.** A hint whose type is not one its assembly declares, whose member is not a property
of that type returning `IStringLocale` or is abstract, so every instance reads an override or an
implementation the hint was not written for, or whose type member is not a property of that
type, or of one it derives from, returning `Type`; a key hint naming no method of that type
taking text as its parameter, a method a call may run an override of, or a locale or type
parameter one of its overloads lacks; or a hint in a library's `.locali-hints.json` naming an
assembly the library neither builds nor ships. It is reported where the hint is written, as a
warning where that is a restored package's file.

**Why it matters.** A hint naming nothing relates nothing, and the lookups it was written for go
unchecked without a word, which is exactly what a typo in a member's name or a renamed type
would do.

**What fixes it.** Correct the name the message quotes, from the type's full metadata name in
the assembly that declares it, and write a hint for another library's assembly in the
application's `.locali.json`; a package's file is corrected in the library and shipped again.

**Silent where.** The hint names an assembly the run neither builds nor references, which is
LOC0021's to report, since the hint may be written for a run that does.

### LOC0029 — A hint disagrees

**Reports.** Two hints relating one member to different type members, or one method's key
differently, at each; or a hint the code contradicts: where the flow, followed without hints,
reaches one type for the member's locale on an instance, and the type member the hint names
reads another, once per hint, naming both and the instance; or where the body of a method a key
hint names, in a project of the run, looks the parameter up nowhere, itself or through a method
of the run it passes it to, only on paths its text decides or after changing it, or in another
locale than the hint names.

**Why it matters.** A run over the library's source checks the flow's type, but a run that
cannot follow the flow, as one over the compiled library in an application, has the hint alone,
and would hold every lookup through the member to the wrong type's files, or every call of the
method to a key it never looks up. Two disagreeing hints leave the member to neither, so its
lookups go unchecked.

**What fixes it.** Relate the member to the type member its locale is really read for, name the
locale a method really looks its key up in, or delete the hint the code no longer follows.

**Silent where.** The flow reaches no type on its own, or the type member tells none, since
nothing then contradicts the hint; the instance overrides the hinted member, whose override the
hint was not written for; or hints repeat one relationship, as a package's and an application's
may.

### LOC0030 — A runtime Locali does not target

**Reports.** Under `--strict-runtime`, a project that takes a package of Forma's localization
runtime Locali bundles, `formaui-net.Framework.Culture`, `formaui-net.Framework.Events`,
`formaui-net.Framework.Localization` or `formaui-net.Framework.Localization.Json`, as a package
at a version other than the one the release of Locali targets of it, which the JSON report lists
under `localizationPackages`. It is reported at the project once for each such package, naming
the package, both versions and, where Locali records one, the release of Locali that targets
every version the project takes.

**Why it matters.** Locali reads a project's files and lookups through the core it was built
against: its parser, its plural and gender rules, its expressions and its naming. Where the
project runs another version, Locali may not understand everything that version defines. A
version difference is uncertainty rather than a fault, so a run without `--strict-runtime`
reports no diagnostic for it. It says once for each version it finds that Locali targets another,
and holds a finding that rests on what Locali's runtime doesn't define there inconclusive, as
[Projects on another version of the runtime](#projects-on-another-version-of-the-runtime) sets
out. `--strict-runtime` is for a host that requires the match.

**What fixes it.** Take the release of Locali that targets the versions the project takes, or
move the project to the versions Locali targets.

**Silent where.** The run doesn't pass `--strict-runtime`. The project takes the package from its
source or as an assembly named by its path, or takes a package whose version can't be read,
since nothing then ties it to a release, and the JSON report lists it under the project's
`packages` as `unverified` instead. The project compiles against no core, whatever other package
of the runtime it takes.

### LOC0031 — A format with no runtime assembly

**Reports.** A format a project reads its locale files through, one the tool doesn't carry, whose
runtime assembly isn't on disk, at the project, naming the format and the assembly it looked for.
A project whose build never ran stands its backend's source in for the assembly, which has none.

**Why it matters.** The run reads the project's files through the backend its application runs,
loaded from the assembly the project's build copies. Without that assembly it reads none of
the files of its extension.

**What fixes it.** Build the project before the run, or restore it where the backend comes from
a package.

**Silent where.** The project was loaded without its restore output, which LOC0216 reports alone,
since its formats can't be known. The project takes a package of Forma's localization runtime
at another version, whose backend the run doesn't load. No project the reading reaches has a file of the
format's extension, so the run doesn't load it. The format is Forma's JSON, which the tool
carries.

### LOC0033 — A format that can't be used

**Reports.** A format a project reads its locale files through that the run can't use, at the
project, saying why:

- its type isn't public, is abstract or an open generic, or has no public parameterless
  constructor;
- its type doesn't implement both `ILocaleFileFormat` and `ILocaleFileInspector`;
- its assembly, or a dependency, won't load, as a dependency among neither the project's runtime
  assets nor the shared framework;
- creating it, or reading its extension, throws;
- its extension isn't one a file name can end in, or isn't the one the project's build declares
  it for, which holds for Forma's JSON, the format the tool carries, as well.

A format the run loaded that throws reading or inspecting a file, or returns what can't be read,
as no inspection or a file without its root, is reported at that file, once, saying what it did.

**Why it matters.** The run reads none of the files of a format it can't use, or none of a file the
format fails on, so nothing checks them.

**What fixes it.** Fix the backend, or reference one the run can use.

**Silent where.** The project's runtime can't be held to a version, as a core built from source, and
only running the backend shows the failure: a dependency that won't load, a type that doesn't
implement both interfaces, a constructor that throws, an extension, or a file it fails on. The
failure may then be the version difference the run can't see. A file the format fails inspecting
is silent as well where the file claims to be no locale file, outside the folder of locale files,
with no culture in its name and no marker, since the runtime never reads it. A failure the assembly's metadata shows, as an abstract
type, is reported whatever the version. The project takes a package of Forma's
localization runtime at another version, whose backend the run doesn't load. No project the reading reaches has a file of
the format's extension, so the run doesn't load it. Forma's JSON declared for another extension is
reported whatever the core's version and whether or not a file needs it, since the tool carries
its own copy.

### LOC0035 — A project whose loading build reported an error

**Reports.** A project whose loading build, the build the run runs to load it, reported an
error, or left out a reference it couldn't resolve, once, at the project, naming the first
error, or else the warning with which the build first left out a reference. The build resolves
the project's references as a build does: a reference it can't resolve is a warning, as MSB3245
or MSB9008, and an error where the project treats MSBuild's warnings as errors. The summary
counts the project, and the JSON report lists it under `loadingBuildErrors`, whatever
`--severity` filters.

**Why it matters.** The run reads a project only as far as its build got. A build that stops
before the compiler leaves all of the project's code unread, and a reference left out leaves the
types it declares unknown, so the lookups reading them go unchecked while the run reads clean.

**What fixes it.** Fix what the error names, which `dotnet build` reports too. A path past the
259 characters Windows reads without long paths, as a deep package folder, takes a shorter path
or long paths enabled.

**Silent where.** The project was loaded without its restore output, which LOC0216 reports alone.

## Locale files (LOC0100–LOC0199)

A JSON file is read as a locale file when it carries `$localization`, or is named as one: it
sits in a folder of locale files with a name giving it a culture, or its file name ends in a
culture. A folder of locale files is the one the project's `.locale.json` names as `localesDir`,
`.locales` where it names none or no project sits above the file, and the host's `.locales`
folder at the project's root.
Its culture is read as the runtime reads it, from the project's folder down: the first part of
its name, folders included, that is a culture written exactly as .NET names it, and a part
repeating it is that culture again rather than part of the name. A locale file opens with
`$localization`, then `$shared` where it carries one, then its entries and sections. Of two
`$localization` entries at the top level, the runtime reads the last, so the rules on the
metadata check that one, and LOC0111 reports the repeat.

A locale file is read through the format of its project's build that its extension names, as
[Each project's formats](#each-projects-formats) sets out, under the culture its name gives it.
What the runtime refuses a file for is what its format finds, so a rule that reports a refusal
reports exactly the format's finding, where the format places it: LOC0100, LOC0101, LOC0103,
LOC0104, LOC0106 for another major or a version that is not three numbers, LOC0108, LOC0115,
LOC0116 and LOC0125, and LOC0126 for a finding no rule names. The rest report what the runtime
reads past, and LOC0127 a file it never reads.

### LOC0100 — Not readable JSON

**Reports.** A file carrying `$localization`, or named as a locale file, that is not readable
JSON, whose value is not an object, or that writes anything but a comment after its object: at
the place parsing stops, or at the value after the object.

**Why it matters.** The runtime refuses the file, and every type it would have localized falls
back to the source text.

**What fixes it.** Make it JSON. A `//` or `/* */` comment and a trailing comma are accepted,
as the runtime's own reader accepts them.

### LOC0101 — No metadata entry

**Reports.** A file named as a locale file, in a folder of locale files or with a file name
ending in a culture, that carries no `$localization` entry.

**Why it matters.** The entry is what marks a file as a locale file; without it the build embeds
the file in no assembly, a pack included, and the runtime reads nothing from it beside the
application.

**What fixes it.** Open the file with `"$localization": "SchemaVersion: 1.0.0; Culture: he;"`.

**Silent where.** The file sits outside every folder of locale files and its file name ends in
no culture, so without the entry it is no locale file.

### LOC0102 — The metadata entry is not first

**Reports.** A `$localization` entry that is not the file's first property.

**Why it matters.** The file loads, but the entry that says what the file is sits where a reader
looks last.

**What fixes it.** Move it to the top.

### LOC0103 — Malformed metadata

**Reports.** A `$localization` value that is not text, or that does not follow the `Name: value;`
field grammar.

**Why it matters.** The runtime cannot read the fields, so it refuses the file. The rules on the
fields wait for them to parse, and the rules on the file's entries still run.

**What fixes it.** Write fields as `Name: value;` pairs, the trailing `;` included.

### LOC0104 — A required field is missing

**Reports.** A `$localization` entry omitting `SchemaVersion` or `Culture`.

**Why it matters.** The runtime needs both to read the file, and refuses it without them.

**What fixes it.** Declare both.

### LOC0105 — Required fields out of order

**Reports.** `Culture` declared before `SchemaVersion`.

**Why it matters.** The file loads; the order is the schema's convention, kept for a reader.

**What fixes it.** `SchemaVersion` first, then `Culture`, then any optional field.

### LOC0106 — A schema this build does not define

**Reports.** A `SchemaVersion` other than this build's: an error where its major differs or it
is not three numbers separated by dots, and a warning where only its minor or patch does.

**Why it matters.** The runtime refuses a differing major, and a version it can't read as three
numbers. A differing minor is accepted in either direction, and patch is ignored.

**What fixes it.** Write the file for the schema this build defines.

**Silent where.** In a project on another version of the runtime, a version of three numbers is
inconclusive, as
[Projects on another version of the runtime](#projects-on-another-version-of-the-runtime) sets
out, since that version may define the schema.

### LOC0107 — An unknown metadata field

**Reports.** A `$localization` field the schema does not define.

**Why it matters.** The runtime ignores it, so a misspelled `Author` records nothing; a field a
newer minor schema defines is the one case the warning excuses on purpose.

**What fixes it.** Spell the field as the schema does, or drop it.

**Silent where.** In a project on another version of the runtime, the finding is inconclusive,
as [Projects on another version of the runtime](#projects-on-another-version-of-the-runtime) sets
out, since that version may define the field.

### LOC0108 — The culture disagrees with the file's name

**Reports.** A `Culture` other than the one the file's name gives it: the first part of the
name that is a culture, a folder, `.locales/he/Components.json`, or the end of the file's name,
`Components.he.json`, read from the project's folder down.

**Why it matters.** The runtime refuses the file: the name decides which culture the file is
read for, and the entry has to agree.

**What fixes it.** Make the entry say what the name says.

### LOC0109 — A text fills a hole its key does not name

**Reports.** A text writing `{stord}` for a key that names `{stored}`.

**Why it matters.** The runtime renders `{stord}` literally, in front of a user, and nothing else
complains. A plural expression counting such a name, `[$ [stord] plural; …]`, can't be
evaluated, so the runtime shows the key's own text in place of the whole text, in the source
language, and logs a warning once. A gender expression reading one, `[$ [Ridr] gender; …]`, is
given no gender, so it renders its `other` field.

**What fixes it.** Name the holes the key names. A name may be written as a brace hole or as an
expression's bracketed argument, the two are equivalent, and a text may reorder or drop a name
freely.

**Silent where.** The hole is a category's text inside an ICU expression, which LOC0110 reports
whole.

### LOC0110 — A text writes something shaped like a hole the runtime cannot read

**Reports.** `{0}`, `{a.b}` or `{stored,x}` in a text: a shape that could only have been
meant as a hole, whose name the runtime cannot read or whose alignment is not a number. It also
reports an expression in ICU MessageFormat's shape, `{Count, plural, one {…} other {…}}`, a
`select` or a `selectordinal` written the same way, once for the whole expression.

**Why it matters.** The text renders as written. The runtime reads no ICU expression, so an
ICU plural renders as written in every culture, and the value it was given is dropped.

**What fixes it.** Write the hole as `{Name}`, optionally `{Name,alignment}` or
`{Name:specifier}`. Write an ICU plural as Forma's `[$ [Count] plural; one: …; other: …; $]`, and
an ICU `select` by gender as `[$ [Name] gender; female: …; male: …; other: …; $]`.

**Silent where.** The text contains a space, as `{ color: red }` or `{colour, red}` does, and
isn't an ICU expression: that is prose, rendered as written and meant to be. An ICU expression
holds spaces, but no prose writes an argument, its kind and a category opening its text in braces.
The text is a composite key's, `Total: {0:N2}`, whose key writes a composite placeholder and no hole
or expression of Forma's, and the shape is a placeholder the key writes: Forma's adapter for
Microsoft's `IStringLocalizer` fills it with `string.Format`, and a lookup through `IStringLocale`
reads the key's own placeholder, which LOC0206 reports at its callsite. LOC0206 is the same rule
at a callsite.

### LOC0111 — A duplicate key

**Reports.** A key declared more than once in one section.

**Why it matters.** Every text but the last is dropped, silently.

**What fixes it.** Keep one. A key repeating across sections is two types sharing a string, which
LOC0113 reads instead.

### LOC0112 — A file or section names a type that does not exist

**Reports.** A file no type reads, a section naming no type, or the entries outside any section
in a file read for its sections alone; and a file no path in force places. Every report names
the anchors the runtime places the file at, and a library's file whose name starts with an
assembly's name is reported as one only an application or a locale pack reads by that name.

**Why it matters.** The runtime reads entries by the owning type's full name, from a
file's position and the sections inside it, so a moved folder, a renamed type or a misspelled
section strands its entries while every other check stays green.

**What fixes it.** Put the file where the type's name says, or name the type in a section: from
the file's position, or from the assembly's root with a leading `@.`. The rule reads through the
runtime's own source, from the root down to the type, for every type the project declares and
every culture its files carry, under the name the build gives each file, an explicit
`LogicalName` included, and through the `.locale.json` the project embeds. A locale pack's files
whose longest assembly name is the project's are read the same way, from the project's root
namespace, so a pack's file is reported where it sits in the pack. An application's file is read
as well for every assembly of the run its name starts with, from that assembly's root namespace,
and held to that assembly's types.

**Silent where.** The run did not name the project's files; the file is a host's, one the
project does not embed; the project is an application, an executable or a library its build
marks as one, and the file's name starts with the name of an assembly no project of the run
builds, whose types are out of reach, or goes on, past the longest assembly name it starts with
or the application's own root, into a part that starts no namespace of that assembly's types,
which an assembly the run does not know, loaded at run time, could start; or the file is a
locale pack's whose name starts with no assembly a project of the run builds, which LOC0024
reports where it starts with none the solution builds or references.

### LOC0113 — A key worded two ways across sections

**Reports.** Sections of one file that give the same key different texts, each after the first
naming the section it differs from. A `null` reads as the key text, and the last declaration in
a section is the one compared.

**Why it matters.** Both load, so the same source text reads two ways across the application.

**What fixes it.** Agree the texts, or say in `.locali.json` that they differ on purpose,
where a text agrees in gender or number with the thing its type describes. That case is
why the rule is a warning.

### LOC0114 — A reserved entry out of order

**Reports.** A `$shared` before `$localization`, or either after an entry or a section.

**Why it matters.** The file loads; a file leads with what it is and what it shares.

**What fixes it.** `$localization`, then `$shared`, then the rest.

**Silent where.** In a project on another version of the runtime, a `$shared` that follows only
reserved entries the runtime doesn't define is inconclusive, as
[Projects on another version of the runtime](#projects-on-another-version-of-the-runtime) sets
out, since that version may define one to come first.

### LOC0115 — A key shaped like a reserved entry the runtime does not define

**Reports.** A key or section, at any level and empty or not, that is `$` followed by one
lowercase word and nothing else — `$import`, `$shraed` — which the runtime does not define.

**Why it matters.** The runtime refuses the file rather than read the key as text.

**What fixes it.** Spell the reserved entry as defined, or escape a key meant as text with a
doubled sign: `$$price` is the text `$price`.

**Silent where.** Anything else starting with `$` is prose: `$`, `$ per month`, `$5 off`,
`$USD`, `$camelCase`, `$price/month`, because an uppercase letter, a digit, a dot or a space
breaks the shape. LOC0212 is the same rule at a callsite. In a project on another version of the
runtime, the finding is inconclusive, as
[Projects on another version of the runtime](#projects-on-another-version-of-the-runtime) sets
out, since that version may define the entry.

### LOC0116 — A malformed `$shared` entry

**Reports.** A `$shared` that is not an object, at its value, and each section a `$shared` nests,
empty or not, another `$shared` among them, at the section's name.

**Why it matters.** The runtime refuses the file. `$shared` holds entries alone, which every
type reached through its node gets unless a section of its own says otherwise.

**What fixes it.** Keep entries only in it; put a nested section beside it.

### LOC0118 — A folder named for a type

**Reports.** A file named for its culture alone whose folder is named for a type of the project,
`Components/Widget/.locales/he.json`.

**Why it matters.** A folder is a namespace, so the file lays the type out as one, and a reader
has to know the folder is a type to tell what the file localizes. The runtime reads it all the
same.

**What fixes it.** Name the file for the type among its namespace folder's locale files,
`Components/.locales/Widget.he.json`.

**Silent where.** A host's folder, which names other assemblies' types the compilation cannot
tell from namespaces; a locale pack's file is read for the project building the longest
assembly name its name starts with, and held to that project's types.

### LOC0119 — A type answered in one culture family and left out of another

**Reports.** A type with entries for one culture family among the project's files and packs,
none at all in another family the project's files or packs also carry: once per type per family
missing it, at a file that does answer the type.

**Why it matters.** A type's entries used to sit beside each other, one file per culture,
where a language falling behind was visible by eye. Split across packs, a type Hebrew answers
and Spanish never received loads correctly and falls back to the source language for every
Spanish reader, with every other check staying green.

**What fixes it.** Localize the type in the missing family, or accept that it renders in the
source language there.

**Silent where.** The project's files and packs carry only one culture family; the type has no
entries in any family, since it is unlocalized rather than uneven, which LOC0217 reports where a
lookup reads it; a regional culture, `es-419` among them, answers where its neutral culture,
`es`, does not, and the reverse, since one stands for the family; or the only entries a culture
carries for the type come from a `$shared` block above it, a folder's or an outer type's, which
answers for every type beneath and says nothing about this one. A `$shared` block in the type's
own section or file is the type's own and counts. Where a file the run left unread may localize
the type in the missing family, the finding is inconclusive, as
[Each project's formats](#each-projects-formats) sets out.

### LOC0120 — Two files give an entry different texts

**Reports.** An entry, a key a type reads in one culture, that two files of one source give
different texts, at the file whose name sorts first, naming the other. A shared entry is reported
for the namespace whose `$shared` holds it. The rule collects every type's entries as the runtime
does, from a project's embedded files as one source and each locale pack's files for the project
as another; an application's files are read as well for every assembly of the run their names
start with.

**Why it matters.** Two files of one source may stand for one name, a culture folder and a
folder's own `.locales` among them, and the runtime reads both. Where they disagree it keeps the
text of the file whose name sorts last, ordinally, and logs the conflict once as a warning, so
one of two wordings is shown and the other is never seen.

**What fixes it.** Give the entry one text, or keep it in one file. A later source is no
conflict: a pack's text wins over the assembly's own as the runtime's order says.

**Silent where.** Two files give the entry the same text; no type reads the entry, of the
project or, for an application's file, of the assembly its name starts with, since a section
naming no type is LOC0112's; one file gives it twice, which LOC0113 reports; the files belong to
two sources; or the files are copied beside the application, a folder the runtime merges from
every project's copies, which no one project shows whole.

### LOC0121 — A name read two ways

**Reports.** An application's file whose name reads both in the application's own namespace and
as a name of another assembly of the run, where a type of each reads one of its sections: in an
application `Epica.App` declaring `Epica.App.Forma.Blazor.Components.Bars.FormaToolbar`,
`.locales/es/Forma.Blazor.Components.Bars.json` with a `FormaToolbar` section answers that type
and `Forma.Blazor`'s `FormaToolbar` alike. It is reported at the file, naming both readings.

**Why it matters.** A lookup reads a file for the type it looks up, so each reading applies where
its type exists, and one section answers two assemblies' types; a key worded for one reads the
same for the other, which nobody chose.

**What fixes it.** Rename the application's namespace that repeats the other assembly's name; a
folder and a dot read alike, so moving the file changes nothing while both names stand.

**Silent where.** The project is a library, whose files are read for its own types alone; no one
section is read for a type of each, though each reading reaches some section; or the other
assembly is no project of the run, so its types are out of reach.

### LOC0122 — A culture written in another case

**Reports.** A part of the name a locale file is embedded under, a folder or a part between dots,
that is a culture written in another case than .NET names it, `ES` or `He` or `en-us`, where the
runtime then misreads the file: the name carries no culture at all, or the part names no type,
namespace or assembly the run knows. It is reported at the file, saying what the runtime makes of
the name, and where the name carries no culture it names a part naming nothing the run knows
before one that names something.

**Why it matters.** The runtime compares a culture exactly, so `.locales/ES/Components.json`
carries no culture and is never read, and `Components.Es.he.json` stands for a type named `Es`
that does not exist, which LOC0112 reports as well; either way its entries are read for no
reader.

**What fixes it.** Write the culture as .NET names it: `es`, `he`, `en-US`.

**Silent where.** The name carries a culture and the part names a type, a namespace or an
assembly the run knows, as `Id` may, which the runtime reads as part of a name on purpose; the
part is in the root namespace, which LOC0027 reads; the file is an application's read for an
assembly whose types are out of reach; the project does not embed the file, or its items could
not be read; the project did not compile, so its types cannot be told; or the project is a locale
pack, whose files name other assemblies' types, which its own project does not show.

### LOC0123 — A second culture in a file's name

**Reports.** A part of the name a locale file is embedded under, a folder or a part between dots,
that is a culture other than the one the name gives the file and names no type, namespace or
assembly the run knows, as `he` is in `.locales/es/he.json` and `es` in
`.locales/he/Components.Widget.es.json`. It is reported at the file, a pack's file in the project
it localizes.

**Why it matters.** The runtime reads the file for the first culture in its name and the second
as part of the name it stands for, so `.locales/es/he.json` holds Spanish entries for a
namespace `he`, which no type reads; LOC0112 reports that as well.

**What fixes it.** Move the file into the folder of the culture it is written for. A part
repeating the file's own culture is that culture again, so `.locales/es/es.json` is read as
`.locales/es.json` is, and `.locales/es/Components.Widget.es.json` as
`.locales/es/Components.Widget.json` is.

**Silent where.** The part names a type, a namespace or an assembly the run knows, which the
runtime reads as part of a name on purpose; the file is an application's read for an assembly
whose types are out of reach; the project does not embed the file, or its items could not be
read; a satellite assembly holds the file under a name whose culture is not the satellite's, so
the runtime never reads it, which LOC0124 reports; or the project did not compile, so its types
cannot be told.

### LOC0124 — A satellite's file named for another culture

**Reports.** A locale file the build moves into a satellite assembly, which the SDK does for an
`EmbeddedResource` item whose file name ends in a culture and that does not set
`WithCulture="false"`, under a name whose first culture is not the satellite's, as the `he`
satellite holds `.locales/es/Widget.he.json` under `Contoso.Widgets/.locales/es/Widget.he.json`.
It is reported at the file, naming the satellite's culture, the name and the culture it gives.

**Why it matters.** The runtime reads a satellite's file for the satellite's culture, and lists
one whose name holds another culture in no culture at all, so none of its entries is ever read
and every lookup it was written for renders in the source language.

**What fixes it.** Let the localization package embed the file, which keeps it in the assembly
under its path, or give the item a `LogicalName` holding the satellite's culture, or none.

**Silent where.** The name holds the satellite's culture, or none, which the runtime reads the
satellite's culture into; the build keeps the file in the assembly itself; or the project's items
could not be read.

### LOC0125 — A value that is neither text nor null

**Reports.** An entry, at any level and in `$shared` too, given a value that is neither text nor
null: a number, `true` or `false`, or an array.

**Why it matters.** The runtime refuses the file, and every type it would have localized falls
back to the source text.

**What fixes it.** Write the value as text, `"42"` rather than `42`, or as `null` to render the
source text.

**Silent where.** The entry is `$shared` or a `$localization` at the top level, which LOC0116 and
LOC0103 report. A key shaped like a reserved entry the runtime does not define is LOC0115 as
well.

### LOC0126 — A finding no rule names

**Reports.** Something a file's format finds wrong with it that no rule of this release of Locali
names, in the format's own words: an error where the runtime refuses the file for it, and a
warning where the runtime reads the file regardless.

**Why it matters.** A format another release of Forma ships may find what this release of Locali
has no rule for. Where the runtime refuses the file, every type it would have localized falls
back to the source text.

**What fixes it.** What the format's message says.

**Silent where.** In a project on another version of the runtime, a finding the format says rests
on a construct the runtime doesn't define, or supports at another value, is inconclusive, as
[Projects on another version of the runtime](#projects-on-another-version-of-the-runtime) sets
out.

### LOC0127 — A locale file no format reads

**Reports.** A file of a format the run knows, carrying `$localization`, in a project whose
runtime reads only the formats its build records and whose build gives no format for the file's
extension, where the build would embed the file were the format one of its own. The run knows
Forma's JSON format, and each format a build of the run gives, by the extension, the marker and
the assembly its `LocaleFileFormat` item writes. A file is the format's where its name ends with the format's
extension and the format's marker finds the metadata entry in it. Such a runtime is one later than
`1.0.0-preview.31`, or one whose version can't be read where the build answers Forma's
`GetLocaleFileFormats`. Once per file, at the file, naming the project, the format and the
assembly implementing it.

**Why it matters.** The build embeds only the files of the project's own formats, and an
application's runtime reads only the formats its build records, so nothing ships the file and no
runtime reads it. A project taking the runtime without a format's package, or taking the package
without the build assets that carry the format, leaves every file of the format out, and its
lookups render the source text with nothing pointing at why.

**What fixes it.** Reference the format's package with its build assets:
`formaui-net.Framework.Localization.Json` for a `.json` file, or the package carrying the assembly
the message names.

**Silent where.**

- The project's build can't say its formats, as [Each project's formats](#each-projects-formats)
  sets out; the run didn't read its items or the patterns its SDK leaves out of them; or its
  `.locale.json` won't read, so the folder of locale files its build reads can't be told.
- The project compiles against no runtime, or against one that reads JSON alone, or is a test
  project, whose files its tests may read themselves.
- The file is the project's `.locale.json`, or no marker of a format the run knows for its
  extension finds the metadata entry in it. Forma's JSON format declares `"$localization"`
  followed by a colon. A format no build of the run gives, or whose item names no assembly, as
Forma's builds up to `1.0.0-preview.31` name none, is one the run doesn't know.
- A build hands the file over all the same: the project, or another project of the run, embeds
  it by name or copies it beside its output or its published output, where an application or a
  host's folder may read it through a format of its own. A project of the run whose items the run
  didn't read, and whose folder holds the file, may too, and so may a project file the run didn't
  load in the project's folder or one above it.
- The build's globs don't take the file. They take a file beneath the folder of locale files at
  any depth, the `.locale.json` naming it, `.locales` by default and always for a locale pack,
  and any other file among the project's default items. They leave out a file beneath
  `node_modules`, one any pattern of the project's `DefaultItemExcludes` matches, as its build
  output, and, outside the folder of locale files, one a pattern of its
  `DefaultExcludesInProjectFolder` matches, as a dot folder. An extension written in another case
  than the format's is no file of the format.

### LOC0128 — A locale pack the application's build doesn't record

**Reports.** An application referencing a locale pack, as a project or as a package, that its
build doesn't record. A pack is a project of the run declaring `IsLocalePack`, or an assembly
carrying the `LocalePackCulture` metadata a pack's build writes. An application's build records a
pack with the `LocalePack` attribute Forma's runtime reads the application's packs from. Once per
pack, at the application's project file, naming the pack.

**Why it matters.** The runtime reads only the packs recorded in the application or in an assembly
loaded beside it, and those its code writes into `LocalizationOptions.LocalePacks`, so in the
pack's cultures every text it carries renders in the source language, or as another source gives
it. The run reads the application without the pack, as its runtime does.

**What fixes it.** Reference the pack's package with its build assets, whose build file records
the pack in the application. From Forma's `1.0.0-preview.32`, the application's build records a
pack it references as a project as well.

**Silent where.**

- The project is no application, or is a test project, whose runner hosts it, or it didn't
  compile.
- The referenced assembly is no project of the run declaring `IsLocalePack` and carries no
  `LocalePackCulture` metadata, so the run can't tell it's a pack.
- An assembly the application references records the pack. The runtime reads a marked assembly's
  records where no marked entry assembly starts the application, as on Android and iOS, and the
  application's code may read any assembly's through `LocalizationOptions.WithRecordedLocales`.
- Code the application runs, its own or that of an assembly it references, writes
  `LocalizationOptions.LocalePacks`, so its runtime may read any pack. Code the run can't read
  counts as writing it where it references Forma's localization: a project whose code goes
  unread, and an assembly the run holds as a reference assembly, which keeps no code. So does an
  assembly missing from the application's compilation.

### LOC0129 — A locale file the build compiles

**Reports.** A file carrying the marker of a format the run knows that its project's build
compiles into a binary resource, once, at the file, naming the project. The run knows a format as
[LOC0127](#loc0127--a-locale-file-no-format-reads) knows it, and the file is the format's where its
name ends with the format's extension and the format's marker finds the metadata entry in it. The
SDK compiles an embedded resource typed `Resx`, and types one with no type `Resx` where its name
ends in `.resx` or `.restext`, as its default items do for each `.resx` file of the project's
folder outside a dot folder. From Forma's `1.0.0-preview.32`, Forma's build takes a locale file
of the project's formats from those default items and embeds it as written, so in a project on
that release the rule reports a file another item compiles, such as one the project adds itself.

**Why it matters.** The build embeds the compiled stream in the file's place, which no format
reads, so the file was written as a locale file and no runtime reads it. Each lookup it answers
renders the source text, with nothing pointing at why.

**What fixes it.** Remove the file from the project's `EmbeddedResource` items, as
`<EmbeddedResource Remove="Strings\InvoicePage.he.resx" />`, so Forma's build embeds it as
written through the project's format, or move it beneath `.locales`, which the SDK's default
items leave out. Where the SDK's default items compile it, taking Forma's `1.0.0-preview.32` fixes
it too, since its build embeds such a file as written.

**Silent where.**

- The project is a test project, whose files its tests may read themselves, or compiles against
  no runtime and is no locale pack.
- No marker of a format the run knows for its extension finds the metadata entry in the file, as
  in a designer's resources, which carry none.
- A build hands the file over as written all the same, as
  [LOC0127](#loc0127--a-locale-file-no-format-reads) sets out, or the project copies it beside its
  output or its published output.

## Callsites (LOC0200–LOC0299)

Callsites are found semantically where the compilation binds `IStringLocale`, and syntactically
otherwise; the semantic path reads the operation tree the compiler binds, which has one shape
for every language it compiles, and the syntactic path reads C# or Visual Basic syntax and
cannot resolve overloads, so the rules that count values stay silent for it. A key written as
a constant is folded by the compiler and checked like a literal on the semantic path. A lookup
inside a type that implements `IStringLocale` is left alone throughout, since such a type
forwards the key its own caller wrote.

A lookup the run cannot check is no diagnostic, since a rule reports only what the evidence the
run established makes certain: a lookup writing its key as an expression, one taking its key
from a parameter some call writes otherwise, and one from which no path reaches a type its
locale is read for. The run counts each as unchecked, its console summary says how many there
were, and the JSON report lists each under `coverage.uncheckedLookups` with its place, its
reasons and what kept it unchecked; for a library's public method whose key its consumers write,
that names the key hint which lets their runs check the calls they make. Forma's runtime
diagnostics, `LocalizationOptions.Diagnostics`, check such a lookup where it runs.

A call to `LocalizableText.For<TSource>`, the runtime's text carried as data, is a lookup too,
found on the semantic path alone: its first argument is the key, read in the entries of its type
argument, and the values are what its `params` parameter gathers:

```csharp
LocalizableText.For<SectionMenu>("{Count} results today", 12)     // right: one value for its one hole
LocalizableText.For<SectionMenu>("{Count} results today", 12, 3)  // LOC0201: one hole, two values
```

A key a lookup takes from a parameter of its own method, `string Label(string key) => L[key]`,
is the calls' to write: each call the run makes to the method that writes the key as text is a
lookup of that text, at the call, read in the type the lookup's locale is when that call reaches
it, so two calls passing different types to one method are each held to their own. A call
passing the key on from a parameter of its own is followed to its own calls in turn. Each call
is read through the method's paths with what it passes: a condition its constant arguments
settle, such as an empty or null test of the key or a flag it passes as `false`, is followed the
one way it goes, so a call the method returns from before the lookup looks nothing up, and a
condition on anything but the key leaves the lookup as reachable as one written under it. The
lookup is counted unchecked, and listed in the run's report, where a call reaching it writes the
key otherwise; where calls the run cannot see may write it: through a delegate, a base or an
interface method, or from outside a library, unless a key hint the method's body bears out names
it; and where a call's text may not be what the lookup reads: a condition on the key the flow
cannot settle, such as `key.StartsWith("raw:")`, stands between the call and the lookup, or the
method writes the parameter first, or reads it in a lambda, a local function or a handler. The
values such a call passes are left uncounted, since the method may fill the holes itself:

```csharp
LocalizableText Title(string key) => LocalizableText.For<SectionMenu>(key);
Title("Results")                                                  // checked: "Results" in SectionMenu's entries
```

Values pair by position to a key's distinct names, its holes and the arguments its expressions
name, in the order each name first appears, so a plural or gender expression's bracketed argument
takes a value the way a brace hole does:

```csharp
L["Stored {stored} of {total}.", written, allowed]        // right: one value per distinct hole
L["Stored {stored} of {total}.", written]                 // LOC0201: two holes, one value
L["Stored {stored} of {total}.", written, allowed, size]  // LOC0201: two holes, three values
L["Stored {total} of {total}.", total]                    // right: a repeated hole counts once
L["Saved."]                                               // right: no holes, no values
L[$"Stored {stored} of {total}."]                         // LOC0211: the key is interpolated
```

A gender expression, `[$ [Rider] gender; female: …; male: …; other: …; $]`, renders the field its
argument's enum value or string spells, whatever its case, and `other` for anything else, a
missing argument and null among them. Its argument takes a value like any other name, and an
expression naming no argument reads the lookup's one value:

```csharp
L["[$ [Rider] gender; female: {Name} won her stage; other: {Name} won the stage; $]", rider.Gender, rider.Name]
L["[$ gender; female: She climbs; other: They climb; $]", rider.Gender]  // right: the one value
```

### LOC0200 — A plural expression reads a name nothing supplies

**Reports.** A plural expression naming an argument, `[$ [count] plural; …]`, in a key looked up
with no value. A lookup supplying values pairs one with the argument, or throws, which LOC0201
reports.

**Why it matters.** The lookup throws `FormatException`, since the key's own text can't be filled.

**What fixes it.** Supply the count: `L[key, count]`.

### LOC0201 — The value count does not match the key's holes and arguments

**Reports.** A lookup supplying more or fewer values than its key has distinct names: its holes
and the arguments its expressions name.

**Why it matters.** The lookup throws.

**What fixes it.** One value per distinct name, in the order each first appears; a repeated name
counts once, whether written as a hole or as an argument.

**Silent where.** The values arrive as one collection, `object?[]` into `params
ReadOnlySpan<object?>`, whose count only the run knows; an `int[]` in the same position cannot
convert, arrives as one boxed value, and is counted. Also silent on the syntactic path, where no
overload resolved.

### LOC0202 — An expression naming no argument is given no value

**Reports.** A key whose expression names no argument, `[$ plural; …]` or `[$ gender; …]`,
looked up with no value.

**Why it matters.** Such an expression reads the single value the lookup supplies, and throws
without one.

**What fixes it.** Supply the one value.

### LOC0203 — A malformed expression at a callsite

**Reports.** A key written at a callsite whose `[$ … $]` expression does not parse, or names a
keyword or a field the runtime does not define.

**Why it matters.** The expression renders as written, silently.

**What fixes it.** Write `[$ [Name] plural; category: text; …; $]` or `[$ [Name] gender; female:
text; male: text; other: text; $]`, with fields the keyword defines and the trailing `;`
included.

**Silent where.** In a project on another version of the runtime, a keyword or a field the
runtime doesn't define is inconclusive, as
[Projects on another version of the runtime](#projects-on-another-version-of-the-runtime) sets
out, since that version may define it. An expression that doesn't parse is reported whatever the
version.

### LOC0204 — A plural expression without `other`

**Reports.** A plural expression that omits the `other` category.

**Why it matters.** A count whose category the expression does not name renders as nothing.

**What fixes it.** Add `other`, which every category the expression leaves out falls back to.

### LOC0205 — A project's Razor markup went unchecked

**Reports.** A project whose `.razor` files produced no generated C#, so their callsites were
not read.

**Why it matters.** The run reads as complete when part of it was never looked at.

**What fixes it.** The linter runs the Razor generator itself; this is the case where Roslyn
loaded but the project produced nothing, and the fallback over `obj/**/generated/` — which needs
`EmitCompilerGeneratedFiles=true` and a full build — came up empty too. Do not ignore it in a
build gate.

### LOC0206 — A key writes text shaped like a hole the runtime cannot read

**Reports.** `{0}`, `{a.b}` or `{stored,x}` in a key at a callsite, and an expression in ICU
MessageFormat's shape, `{Count, plural, one {…} other {…}}`, once for the whole expression.

**Why it matters.** The text renders as written; see LOC0110, the same rule in a file.

**What fixes it.** Write the hole as `{Name}`, and an ICU expression in Forma's form, as LOC0110
sets out.

### LOC0207 — A key is not answered in a culture its type is localized in

**Reports.** A key written at a callsite that a culture localizing its type leaves out, once per
key per culture, at the first callsite writing it. A type's entries and cultures are read from
the assembly declaring it, as the runtime reads them: the files of the project of the run that
builds that assembly, an application's files named for its own assembly among them, and every
locale pack's files for it, with the files the lookup's own application writes for that assembly
laid over them.

A lookup's type is found by following its receiver back to where the runtime decided it: a
locale the registered factory creates for a type, a value typed `IStringLocale<T>`, followed
further where a type of the run derives from `T`, since a locale for it may stand behind one for
`T`, or `LocalizableText.For<TSource>`'s type argument, through locals, fields, properties,
parameters at each call the run makes, or as the container passes them to a constructor no code
calls, constructors, lambdas, local functions, delegates, lazy values, virtual calls on each
type the instance can be, `base.` calls to the member they name, and services to the one
implementation the run's product code registers, counting a test project's own registrations
beside it for a lookup the test holds. Where the walk reaches no type, a hint in the linting
configuration may relate a member to the type member its locale is read for, read as each type
of instance overrides it: `typeof(X)` names `X`, and `GetType()` the instance's own type. The
instances are the lookup's own type, unless it is abstract, and every type of its project
derived from it that keeps the member holding the lookup as it is. So `L["Details columns"]` in
a component deriving from `FormaComponentBase` is held to the component's own files wherever
Forma comes from, and a helper reading a locale its callers pass is held to each caller's type.
A key the lookup takes from a parameter is held, at each call writing it as text, to the type
the lookup reads when that call reaches it. The message names the path the type was reached
through, and the hint where a hint alone supplied it.

A lookup through Microsoft's `IStringLocalizer<T>` with a literal key is held to `T`'s entries
where Forma's adapter answers it in an application running it, a project of product code no
other references, with every project it references. The adapter answers there where the
application calls `AddFormaStringLocalizerAdapter` ahead of every call of Microsoft's
registering its localizer factory on the same service collection, `AddLocalization`, and
`AddViewLocalization`, `AddMvcLocalization` or `AddDataAnnotationsLocalization` on an MVC
builder, chained before it or in an earlier statement of the same block that always makes the
call, and registers neither localizer contract itself. No other rule reads such a lookup, since
the localizer fills a composite key with `string.Format`.

**Why it matters.** Falling back to the key is exactly what the runtime is defined to do, so the
string renders in the source language and every other rule stays green; adding
`L["Details columns"]` to a component whose `he` and `es` files exist leaves both behind without
a word.

**What fixes it.** Localize the key, or declare that its right text is the source text with a
JSON `null`: `"Email": null`. A null entry is *found* — `ResourceNotFound` is `false`,
`RequireMatchingLocalization` passes, `GetAllStrings` lists it — so a key that has to read as
genuinely missing cannot use it, and the warning is the honest answer there.

**Silent where.** The type has no entries at all in the culture, since it is unlocalized there
rather than under-localized, which LOC0119 reports where another culture family localizes it and
LOC0217 where no culture gives it entries of its own; no project of the run builds the type's
assembly, so none of its entries can be read; the walk from the lookup reaches no type, as where
a type is chosen at run time, a locale comes from a factory the code builds itself, one a test
project registers for a lookup it holds, or a string-named one, a local is assigned more than
once or by a deconstruction, a field is written where the walk cannot pair the write with the
object read, or a service has no one implementation the walk can read, as where it is registered
twice, as an instance, through a factory creating no one type, or by a call of the application's
own handed the service collection, or declared outside the run's projects; the types the walk
reaches are alternatives it cannot pair with the lookup, as both sides of a conditional, several
returns, or a value a constructor or a later write may replace; the type member a hint names
returns nothing the walk can read; a type derived from the lookup's own overrides the member
holding the lookup, so its instances never run it; the lookup goes through Microsoft's
`IStringLocalizer` where Forma's adapter answers it in no application running it, so it reads
the localizer's own resources, or the run can't tell whether it does; a parent culture answers,
since `es-419` reads `es` for what it does not declare; or the run did not name the project's
files. Where a file the run left unread may hold the entry, in the culture or one it reads,
the finding is inconclusive, as [Each project's formats](#each-projects-formats) sets out.

### LOC0209 — A key with holes and no words

**Reports.** A key made only of holes and punctuation, `"{count} / {total}"`.

**Why it matters.** It formats a value rather than says anything, so there is nothing for anyone
localizing it to read and no entry a locale file could hold for it; `null` marks a key whose
text is the source text, and there is no text here to mark.

**What fixes it.** Format the value directly, `$"{count} / {total}"`. A single letter of prose
clears the rule.

### LOC0210 — An expression key with no words in any field

**Reports.** An expression whose fields carry no words, as a plural one carrying only `#`,
`"[$ plural; other: #; $]"`, with no words around it either.

**Why it matters.** As LOC0209: a number formatted, not a sentence localized.

**What fixes it.** `count.ToString("N0", culture)`, or a field with a word in it.

### LOC0211 — A key written as an interpolated string with holes

**Reports.** `L[$"Stored {stored} of {total}."]`.

**Why it matters.** The string formats before the lookup, so the runtime receives the formatted
text as the key, which no entry is keyed by.

**What fixes it.** A literal key with the values beside it, `L["Stored {Stored} of {Total}.",
stored, total]`. An interpolated string with no holes folds to a constant and is checked like a
literal.

### LOC0212 — A lookup writes a key shaped like a reserved entry

**Reports.** `L["$import"]`: `$` followed by one lowercase word, which the runtime reserves.

**Why it matters.** No file can answer it, since a file naming it fails to load, so the lookup
always falls back to the key.

**What fixes it.** `L["$$import"]` for the text `$import`; see LOC0115.

### LOC0213 — A lookup supplies `string.Format`'s format text

**Reports.** `string.Format(L[key], value)`: the lookup written as the format text, whether by
position or by the `format` name.

**Why it matters.** The runtime already fills a lookup's holes, so `string.Format` reads the
localized result as a second composite format string. `"Stored {0} of {1}."` survives by
accident, since `{0}` is also an index; `"Stored {stored} of {total}."` throws `FormatException`
the moment any culture is active.

**What fixes it.** Pass the values to the lookup and drop `string.Format`.

**Silent where.** The lookup is a value beside the format text, `string.Format("Found {0}.",
L[key])`; or the result is stored, formatted later or passed through a method, which the rule
cannot follow. Without a bound compilation, only the lookup written as the unnamed or
`format`-named first argument is certain. A call to `LocalizableText.For` is never read as
format text, since it returns text carried as data.

### LOC0216 — A project was not restored

**Reports.** A project that references packages, loaded without the assets file restore writes,
once, at the project.

**Why it matters.** The build reads a project's packages from that file, so without it the types
the packages declare are unknown: a component deriving from a package's base, or a locale
reached through a package's service, is followed nowhere, and a run reads clean while checking
less than it would, with no word why. The project's locale files go unread too, since its build
can't say its formats, as [Each project's formats](#each-projects-formats) sets out.

**What fixes it.** Restore the solution, `dotnet restore`, or build it, before linting it.

**Silent where.** The project references no package, so restore gives it nothing to read; or its
assets file is there, however old.

### LOC0217 — A type lookups read is localized in no culture

**Reports.** A type a lookup reads with no entries of its own in any culture its assembly's
locale files and packs carry, in each of those cultures where no entry reaches it at all: none
from a `$shared` block above it, none in a parent culture, and none in the files the lookup's own
application writes for that assembly. Once per type per culture, at the first callsite reading
it. The type is found as LOC0207 finds it, and the message names the path it was reached
through, and the hint where a hint alone supplied it.

**Why it matters.** A type with no entries of its own reads as one left unlocalized on purpose:
LOC0119 compares none of its cultures, and LOC0207 checks its keys only where a `$shared` block
above it gives it entries. A new component whose section was never written renders every key in
the source language wherever nothing else reaches it, with every other check green. Forma's
runtime diagnostics report the same type as event 6, but only once a run renders it.

**What fixes it.** Add the type's section, or its own file, to each culture's locale files.

**Silent where.** The type has entries of its own in any culture its assembly's files carry, a
`$shared` block in its own section or file among them, since LOC0119 holds it to the families it
leaves out; a culture where a `$shared` block above it gives it entries, to which LOC0207 holds
its keys, or where a parent culture or the lookup's application gives it any; its assembly's
files carry no culture; no project of the run builds the type's assembly; or the walk from the
lookup reaches no type, or only alternatives it cannot pair with the lookup, as for LOC0207.
Where a file the run left unread may give the type entries, in any culture, the finding is
inconclusive, as [Each project's formats](#each-projects-formats) sets out.

### LOC0218 — A gender expression without `other`

**Reports.** A gender expression that omits the `other` field.

**Why it matters.** A gender its fields do not name, a missing argument, null, or a value that is
neither an enum nor a string, renders as nothing.

**What fixes it.** Add `other`, which every gender the expression leaves out falls back to.

### LOC0219 — A gender expression reads a name nothing supplies

**Reports.** A gender expression naming an argument, `[$ [Rider] gender; …]`, in a key looked up
with no value.

**Why it matters.** The expression always renders its `other` field, so the genders it names are
never written.

**What fixes it.** Supply the gender: `L[key, rider.Gender]`.

### LOC0220 — Forma's adapter registered after Microsoft's localization

**Reports.** A call to `AddFormaStringLocalizerAdapter` that runs after a call of Microsoft's
registering its localizer factory on the same service collection, with no call between them
removing or replacing a registration, at the adapter's call, naming Microsoft's. The call of
Microsoft's runs before every call registering the adapter in each application running the
project, an application being a project of product code no other references, with every project
it references.

- Microsoft's calls registering the factory are `AddLocalization`, and `AddViewLocalization`,
  `AddMvcLocalization` and `AddDataAnnotationsLocalization` on an MVC builder.
  `AddRequestLocalization` and `UseRequestLocalization`, which configure the request's culture,
  register none, and neither does an application's own call, whatever its name or namespace.
- A call runs after another where it is chained on it, or where its statement follows the
  other's in the same block and the other's statement always makes the other call, with no
  condition, conditional access or lambda deciding whether it runs.
- Two calls register on the same collection where each is chained from a collection written
  alike that names the same member, local or parameter.

**Why it matters.** Both register Microsoft's localizer factory only where nothing is registered
yet, so the adapter registers nothing. Microsoft's localizer then answers every lookup through
`IStringLocalizer` from its own resources, and none reads Forma's locale files.

**What fixes it.** Call `AddFormaStringLocalizerAdapter` before Microsoft's localization.

**Silent where.** The project is a test project, or the run can't establish the order on the
same collection: the calls sit in different methods or blocks, or on collections written
differently; Microsoft's call may not run, as under an `if`; a call between them, as `RemoveAll`
or `Replace`, removes or replaces a registration; or another call registering the adapter in an
application running the project may run first, as one in a helper method, or one the application
referencing the project makes before calling into it. Where that leaves the run unable to tell
whether the adapter answers, each lookup through `IStringLocalizer` the application runs counts
as unchecked under `adapterUnknown`, naming Microsoft's call.
