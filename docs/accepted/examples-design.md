# Examples Design

The design of Locali's examples, as [D19](../../DECISIONS.md#d19-examples-that-prove-the-extension-points-held-to-localis-exact-report)
decided: what each example proves, how it's laid out, how Locali is held to an exact report over it, and how the
examples gate builds and checks them. It's for whoever builds or changes an example. A reader who wants to use an
example reads that example's own README.

## What the examples are

Each example is a small solution a host could ship. It proves one way Forma's localization extends, that Forma's
build and runtime carry it, and that Locali reads it as the runtime does. Each one serves three readers:

- a host, as documentation of how to localize that way;
- a format's author, as a reference implementation;
- Forma and Locali, as a regression test of their build, runtime and linter together.

Every example keeps these rules:

- **Public API alone.** It takes Forma and the format packages as packages, and uses their public API. There's no
  internal access, no special registration path, no exception in Locali for an example, and no change to Forma that
  exists only to make an example pass.
- **A limitation it exposes is a finding.** It's fixed in Locali, or asked of Forma as a request, before the example
  lands. The example never works around it.
- **Usable alone.** Its README says what it demonstrates, its projects and dependencies, how to build and run it, how
  to run Locali over it, and its missteps with what Locali reports for each. It needs nothing from another example or
  from Locali's development.
- **Real code.** Its applications run and answer in each culture they ship, and its libraries are what a host would
  publish. Nothing in it exists only to give Locali something to find.

## Layout

```text
examples/
├── README.md                        # the examples, one line each
├── Yaml/
│   ├── README.md
│   ├── Contoso.Catalog.slnx
│   ├── nuget.config                 # nuget.org, the example's packed format package, its own package folder
│   ├── Directory.Build.props        # the example's build settings, stopping Locali's build files
│   ├── Directory.Packages.props     # every version, Forma's among them
│   ├── src/…                        # the example's projects
│   └── locali/
│       ├── expected.json            # the report over the example as written
│       └── missteps/{name}/         # a misstep: the files it changes, and its expected.json
├── Resx/                            # laid out as Yaml
└── FSharp/                          # laid out as Yaml
```

An example's format package is a project of the example. Its README packs it into the example's own package folder
before the rest restores it, as a host publishing a format would.

## YAML: a third party's format

YAML proves a format a third party publishes, reaching every project that needs it through its package.

| Project | What it is |
| --- | --- |
| `Contoso.Localization.Yaml` | The format's package. It declares the format once, with a `LocaleFileFormat` item in its project file, so Forma's build carries the declaration to each project the package reaches. Its reader and inspector read YAML through YamlDotNet's parser. |
| `Contoso.Catalog` | A library with Hebrew and Spanish locale files in YAML. It references the format's package. |
| `Contoso.Catalog.Locales.French` | A locale pack giving the library's types French, in YAML. |
| `Contoso.Catalog.Web` | An ASP.NET Core application whose own texts are JSON. It references the library, the pack and Forma's JSON package, and never the YAML package. |

- **The format reads Forma's whole model.** A YAML mapping is a section, a scalar is a text, and `~` or `null` is a
  null entry. The reserved names `$localization`, `$shared` and the `$$` escape are read as the JSON format reads
  them, and holes and plural and gender expressions are text, which the runtime reads.
- **The inspector keeps positions.** Each member and finding carries the line and column YamlDotNet's parser gives,
  so Locali reports a YAML file's problem where it's written.
- **The format reaches the application through the library.** NuGet carries a package's `buildTransitive` assets to
  each project referencing the project that references it. The application reads the library's YAML files with no
  reference to the YAML package of its own, and the example proves it.

```yaml
$localization: "SchemaVersion: 1.0.0; Culture: he;"
ProductCard:
  "Add to cart": "הוספה לעגלה"
  "[$ [Count] plural; one: One in stock; other: # in stock; $]": "[$ [Count] plural; one: פריט אחד במלאי; two: שני פריטים במלאי; other: # פריטים במלאי; $]"
```

**Missteps:**

- An entry removed from the library's Hebrew file.
- A malformed YAML file.
- The library and the locale pack referencing the YAML package with `PrivateAssets="all"`, so the format's build
  files reach the application through neither. Removing a reference the application never had changes nothing, so
  the misstep is built where a host would make it, on every path the format takes.
- The locale pack taking the YAML package without its build assets.

## RESX: a format the SDK already claims

RESX proves a format whose extension the SDK claims: the SDK compiles each `.resx` file its default items find into
a resource, which no format reads. Its default items leave out a folder whose name starts with a dot, so a locale file
in `.locales` stays Forma's, and Forma's build embeds it as written.

| Project | What it is |
| --- | --- |
| `Contoso.Localization.Resx` | The format's package. It declares the format with a `LocaleFileFormat` item in its project file, whose marker, a `$localization` entry, tells a locale file from the `.resx` files the SDK compiles. |
| `Contoso.Billing.Web` | An ASP.NET Core application written against `IStringLocalizer<T>`, registered with `AddFormaLocalization()` and `AddFormaStringLocalizerAdapter()`. It keeps a designer `Properties/Resources.resx`, which the SDK still compiles. |

- **A file holds a type's entries.** RESX has no nesting, so each file holds one type's entries, placed on the type's
  path as Forma's layout reads it. `$localization` and `$shared` are entries under their reserved names, and the
  format's README states the whole mapping, null entries included.
- **Existing code keeps working.** The application's lookups are `IStringLocalizer<T>` lookups, which Locali checks
  where the run sees Forma's adapter registered.

**Missteps:**

- An entry removed from a culture's file.
- The format's package taken without its build assets, so the application's build gives no format for `.resx`.
- A locale file moved into `Resources`, where the SDK's default items take it and the SDK compiles it.
- `AddFormaStringLocalizerAdapter()` registered after `AddLocalization()`, so the adapter registers nothing and
  Microsoft's localizer answers the lookups.

## F#: a language whose code Locali doesn't read

F# proves what Locali reads of a project whose code it can't compile, and proves three things apart.

| Capability | Expected |
| --- | --- |
| Reading an F# project's locale files | Supported: read in the reading of each application referencing it |
| Checking a C# lookup against an F# type's entries | Supported |
| Checking a lookup written in F# | Unsupported, and disclosed at the project level, as [D20](../../DECISIONS.md#d20-a-project-whose-code-the-run-doesnt-read-is-disclosed) sets out |

| Project | What it is |
| --- | --- |
| `Contoso.Pricing` | An F# library with YAML locale files, through the YAML format's package. It looks up its own texts in F#. |
| `Contoso.Pricing.Cli` | A C# console application that prints quotes, looking up texts of the library's types. |

**Missteps:**

- An entry removed from the library's YAML file, which must give LOC0207 at the C# lookup reading it. This misstep
  is mandatory: it's the regression test of the second capability.
- The library taking Forma's runtime without any format.

## Expected reports

Each example has an expected report for its clean state, `locali/expected.json`, and one for each misstep. The
examples gate runs Locali with `--report` over the example's solution and compares the report with it.

```json
{
  "diagnostics": [
    {
      "code": "LOC0207",
      "severity": "error",
      "path": "src/Contoso.Pricing.Cli/QuotePrinter.cs",
      "line": 18,
      "column": 31,
      "names": ["Free shipping", "he"]
    }
  ],
  "coverage": { "lookups": 14, "fullyChecked": 14, "partiallyChecked": 0, "unchecked": 0, "uncheckedLookups": [] },
  "readFiles": ["src/Contoso.Pricing/.locales/he.yaml"],
  "unreadFiles": [],
  "unreadCode": ["src/Contoso.Pricing/Contoso.Pricing.fsproj"]
}
```

- **A report matches** where each field matches exactly, and nothing beside them is in the report:
  - every diagnostic by code, severity, path, line and column;
  - the values its message must name, under `names`, such as a key or a culture;
  - the coverage, in lookups checked and unchecked, and each unchecked lookup;
  - the locale files read and unread;
  - the projects whose code goes unread.
- **A message's wording isn't compared,** so rewording a diagnostic fails no example.
- **Paths are relative to the example's folder,** written with `/`.
- **A misstep's folder** holds the files the misstep changes, at their paths in the example, and its `expected.json`.
  A file the misstep deletes is listed there under `remove`.
- **A report that's wrong, or that doesn't name the cause, is never written down as expected.** It's fixed in Locali,
  or brought to the maintainer as a rule proposal, before the example lands.

## Packages

An example restores every package, Forma's and its own format's among them, into a packages folder of its own, so a
package packed again never loses to a copy cached on the machine.

- **As a reader builds it,** Forma's packages come from nuget.org at the version its `Directory.Packages.props` names,
  the Forma release the Locali release carrying the example takes.
- **In the examples gate,** Forma's packages come from a feed the gate packs from the sibling checkout, at Forma's
  version there: the checkout as it stands locally, and at the pinned commit in CI, as Locali's own build takes
  Forma. The gate adds the feed to a copy's `nuget.config`, mapping `formaui-net.*` to it, sets the copy's
  `FormaVersion` to the checkout's version, and builds the copy.
- **The rest comes from nuget.org:** the framework's packages and YamlDotNet. The examples' restore needs nuget.org,
  as Locali's own does.

## The examples gate

`./build.ps1 -Part Examples` checks every example. It's part of `-Full`, and so of CI's full gate, and stays out of
the fast gate, since it takes minutes. For each example, it:

1. copies the example into `artifacts/examples`, and adds the feed of Forma's packages to the copy's `nuget.config`;
2. packs the example's format package into the copy's package folder;
3. restores and builds the copy's solution, with warnings as errors;
4. runs each application, and holds it to the answers its README shows in each culture;
5. runs the built Locali over the copy, and holds the report to `locali/expected.json`;
6. applies each misstep to a fresh copy, and holds Locali's report over it to the misstep's `expected.json`.

Locali's built tool is the one the gate's build part produced, so the examples check the Locali the gate checks.

- **An application's answers** are the README's: each request to a web application it shows as `` `GET /path` ``, and
  each run of a console application it shows as `` `dotnet run --project <project> -- <arguments>` ``, followed by a
  blank line and a `text` block holding the answer. The gate compares each answer's lines, whatever line endings the
  platform writes.
- **Every report is compared,** and the gate fails once at the end, naming each example and misstep whose report
  differs, with Locali's report beside the expected one under `artifacts/examples`.
- **A misstep starts from the built copy without its build,** restored, since a misstep can break the build it
  changes.
