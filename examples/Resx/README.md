# RESX: a format whose extension the SDK claims

Contoso's billing application, written against Microsoft's `IStringLocalizer<T>` and localized in RESX files that
Forma's localization reads. It shows that:

- a format can take an extension the SDK already builds: Forma's build embeds each `.resx` locale file as written, and
  the SDK goes on compiling every other `.resx` file into resources;
- code written against Microsoft's localization keeps its lookups, `localizer["Invoice {0}", number]`, and Forma's
  adapter answers them from Forma's locale files;
- Locali checks those lookups against the files, as it checks Forma's own.

## Projects

| Project | What it is |
| --- | --- |
| `Contoso.Localization.Resx` | The format's package. It reads a RESX file through .NET's XML reader, and declares the format with a `LocaleFileFormat` item in its project file. |
| `Contoso.Billing.Web` | The billing application: an ASP.NET Core application whose invoice page takes `IStringLocalizer<InvoicePage>`. It references the format's package, Forma's runtime and Forma's adapter for Microsoft's localizer, and keeps a designer `Properties/Resources.resx`, which the SDK compiles. |

## How it works

### The format

`Contoso.Localization.Resx` implements Forma's `ILocaleFileFormat`, which reads a file, and `ILocaleFileInspector`,
which says where each member and each problem is written. RESX has no nesting, so a file holds one type's entries, and
Forma's layout places it by its name: `.locales/InvoicePage.he.resx` holds the Hebrew of
`Contoso.Billing.Web.InvoicePage`. A file is read as:

- each `data` element is an entry, its `name` the key and its `value` the text;
- a `data` element without a `value` is a null entry, whose text is its key;
- a `data` element carrying a `type` or a `mimetype` gives a value the runtime doesn't read, and the file is refused;
- `$localization` is a `data` element, declaring the file's schema version and culture, and a key starting `$$` stands
  for a key starting `$`. `$shared` holds a section, which RESX can't write, so a file naming it is refused;
- the schema, `resheader`, `assembly` and `metadata` elements, and a `data` element's `comment`, are RESX's own, and
  read past.

```xml
<data name="$localization" xml:space="preserve">
  <value>SchemaVersion: 1.0.0; Culture: he;</value>
</data>
<data name="Invoice {0}" xml:space="preserve">
  <value>חשבונית {0}</value>
</data>
<data name="[$ [Count] plural; one: One line; other: # lines; $]" xml:space="preserve">
  <value>[$ [Count] plural; one: שורה אחת; two: שתי שורות; other: # שורות; $]</value>
</data>
```

The package declares the format in its project file:

```xml
<LocaleFileFormat Include=".resx"
                  Marker="name\s*=\s*[&quot;']\$localization[&quot;']"
                  ImplementationType="Contoso.Localization.Resx.ResxLocaleFileFormat" />
```

The marker tells a locale file from the `.resx` files the SDK compiles, since only a locale file names a
`$localization` entry.

### Two kinds of `.resx` file in one project

The SDK compiles the `.resx` files its default items find, which leave out a folder whose name starts with a dot. The
application's locale files sit in `.locales`, so the SDK never takes them. Forma's build finds them by the format's
extension and marker, and embeds each as written, so the format reads the XML the file holds.
`Properties/Resources.resx` names no `$localization` entry, so it stays the SDK's: compiled into a resource, with the
class the SDK generates for it, which the invoice page reads the support address from.

### Microsoft's localizer, answered by Forma

`InvoicePage` takes `IStringLocalizer<InvoicePage>`, as code written for Microsoft's localization does.
`AddFormaStringLocalizerAdapter()`, registered ahead of `AddLocalization()`, has Forma answer it from the type's locale
files. The key decides how a text is filled:

- a key writing a composite placeholder, `Invoice {0}` or `Total: {0:N2}`, is filled by `string.Format` in the
  request's culture, as Microsoft's localizer fills it;
- a key writing Forma's holes or expressions, `Questions? Write to {Address}.` or a plural, is filled by Forma, its
  values paired with its holes in the order the holes first appear.

## Build and run

The example needs the .NET 11 SDK and nuget.org. Pack the format first, into the `packages` folder the example's
`nuget.config` names, as its publisher would publish it, then build:

```shell
dotnet pack src/Contoso.Localization.Resx -c Release -o packages
dotnet build Contoso.Billing.slnx
dotnet run --project src/Contoso.Billing.Web --urls http://localhost:5000
```

The application shows invoice `INV-1042` in the culture the query names, from `http://localhost:5000`, with as many
lines as `lines` says, paid where `paid` is `true`.

`GET /?culture=en&lines=1` answers in the source texts:

```text
Contoso Billing
Invoice INV-1042
One line
Total: 412.50
Payment due
Questions? Write to billing@contoso.example.
```

`GET /?culture=he&lines=2` answers in Hebrew, which has a form for two:

```text
קונטוסו חיובים
חשבונית INV-1042
שתי שורות
סה״כ: 412.50
ממתין לתשלום
שאלות? כתבו אל billing@contoso.example.
```

`GET /?culture=es&lines=3&paid=true` answers in Spanish, whose file gives `Total: {0:N2}` as a null entry, and fills it
in the Spanish way:

```text
Facturación Contoso
Factura INV-1042
3 líneas
Total: 412,50
Pagada
¿Preguntas? Escriba a billing@contoso.example.
```

## Check it with Locali

Locali reads the example after its build:

```shell
dotnet tool install --global formaui-net.Locali --prerelease
locali --path Contoso.Billing.slnx --severity warning
```

It reads both locale files, checks each of the six lookups through `IStringLocalizer<InvoicePage>` against them, since
the application registers Forma's adapter ahead of Microsoft's localization, and reports nothing. The designer's
`Properties/Resources.resx` files carry no `$localization` entry, so Locali leaves them to the SDK.
[`locali/expected.json`](locali/expected.json) is its report.

## Missteps

Each folder under [`locali/missteps`](locali/missteps) holds the files a misstep changes, at their paths in the
example. Copy them over the example, and delete each file its `expected.json` lists under `remove`, to make the
misstep. Its `expected.json` is Locali's report over it.

### An entry left out

[`missing-entry`](locali/missteps/missing-entry) leaves `Payment due` out of the Hebrew file, so the page shows it in
English under `he`. Locali reports LOC0207 at the lookup, naming the text and the culture.

### The format without its build files

[`format-without-build-assets`](locali/missteps/format-without-build-assets) references the RESX package with
`ExcludeAssets="build;buildTransitive"`, so the application's build gets no format for `.resx` and embeds neither
locale file. The page shows its texts in English in every culture. Locali reports LOC0127 at each locale file, naming
the format and its assembly.

### A locale file where Microsoft's localization keeps one

[`locale-file-in-resources`](locali/missteps/locale-file-in-resources) moves the Hebrew file into `Resources`, where
Microsoft's localization keeps its resource files. Forma's build embeds it as written, under its path in `Resources`,
which places it at no type of the application, so the page shows its texts in English under `he`. An assembly loaded
at run time could define a type that path places it at, so Locali reports nothing at the file, and reports LOC0119 at
the Spanish one: `InvoicePage` is localized in `es` and has no entry anywhere for `he`.

### Forma's adapter registered late

[`adapter-registered-late`](locali/missteps/adapter-registered-late) registers Microsoft's localization before Forma's
adapter, as an application adding Forma to code written for Microsoft's localization might. Each registers Microsoft's
localizer factory only where none is registered yet, so the adapter registers nothing, and Microsoft's localizer
answers every lookup from resources the application doesn't have. Locali reports LOC0220 at the adapter's
registration, naming `AddLocalization`, and leaves the lookups to Microsoft's localizer.
