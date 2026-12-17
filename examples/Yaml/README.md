# YAML: a third party's locale file format

A garden store whose product catalog is localized in YAML, through a locale file format a third party publishes as a
package. It shows how a format outside Forma plugs into Forma's localization:

- the format is declared once, in its package's project file, and reaches every project that needs it;
- the store reads its catalog's YAML files without referencing the format itself;
- a locale pack adds French to the catalog from outside it;
- Locali reads the YAML files as Forma's runtime reads them, and reports a problem where the file writes it.

## Projects

| Project | What it is |
| --- | --- |
| `Contoso.Localization.Yaml` | The format's package. It reads a YAML locale file through YamlDotNet's parser, and declares the format with a `LocaleFileFormat` item in its project file. |
| `Contoso.Catalog` | The catalog: a library whose types, `ProductCard` and `CartSummary`, look up their texts in Hebrew and Spanish YAML files. It references the format's package. |
| `Contoso.Catalog.Locales.French` | A locale pack giving the catalog's types French, in YAML. |
| `Contoso.Catalog.Web` | The store: an ASP.NET Core application whose own texts are JSON. It references the catalog, the pack and Forma's JSON format, and never the YAML package. |

## How it works

### The format

`Contoso.Localization.Yaml` implements Forma's `ILocaleFileFormat`, which reads a file, and `ILocaleFileInspector`,
which says where each member and each problem is written, so a linter reports a problem at its line and column. A file
is read as Forma's JSON format reads its own:

- a mapping is a section, and a scalar is an entry's text;
- a plain `~` or `null`, or a value left empty, is a null entry, whose text is its key;
- `$localization` declares the file's schema version and culture, `$shared` holds the texts every type shares, and a
  key starting `$$` stands for a key starting `$`;
- holes, such as `{Price}`, and plural and gender expressions, such as `[$ [Count] plural; one: …; other: …; $]`, are
  text, which the runtime reads.

```yaml
$localization: "SchemaVersion: 1.0.0; Culture: he;"
$shared:
  Checkout: "לתשלום"
ProductCard:
  "{Price} each": "{Price} ליחידה"
  "[$ [Count] plural; one: One in stock; other: # in stock; $]": "[$ [Count] plural; one: פריט אחד במלאי; two: שני פריטים במלאי; other: # פריטים במלאי; $]"
```

The package declares the format in its project file. Forma's build writes the declaration into the build files the
package carries:

```xml
<LocaleFileFormat Include=".yaml"
                  Marker="(?m)^['&quot;]?\$localization['&quot;]?[ \t]*:"
                  ImplementationType="Contoso.Localization.Yaml.YamlLocaleFileFormat" />
```

- `Include` is the extension a locale file of the format ends with.
- `Marker` is the pattern a file's text matches where it writes the `$localization` entry, which tells a locale file
  from another file with the same extension.
- `ImplementationType` is the type the runtime creates to read the files.

### How the format reaches the store

NuGet carries a package's `buildTransitive` files to every project that references it, directly or through a project
that does. The catalog references the format's package, so the store, which references the catalog, gets the
declaration too. Forma's build then embeds the catalog's `.yaml` files, records the format in the store, and the
store's runtime reads them, with no reference of its own to the YAML package.

### French from a locale pack

`Contoso.Catalog.Locales.French` is a locale pack: `IsLocalePack` makes it one, and `LocalePackCulture` names its
culture. It holds `Contoso.Catalog/fr.yaml`, the French for the catalog's types, under the folder named for the
catalog's namespace. The store references the pack's project, and Forma's build records the pack in the store, so the
store reads its French at run time.

## Build and run

The example needs the .NET 11 SDK and nuget.org. Pack the format first, into the `packages` folder the example's
`nuget.config` names, as its publisher would publish it, then build:

```shell
dotnet pack src/Contoso.Localization.Yaml -c Release -o packages
dotnet build Contoso.Catalog.slnx
dotnet run --project src/Contoso.Catalog.Web --urls http://localhost:5000
```

The store lists the catalog and the shopper's cart in the culture the query names, from `http://localhost:5000`.

`GET /?culture=en&items=2` answers in the catalog's source texts:

```text
Contoso Garden Store
3 products in the catalog
Garden hose: 24.00 each, 3 in stock. Add to cart
Watering can: 12.50 each, One in stock. Add to cart
Pruning shears: 18.75 each, Out of stock. Add to cart
2 items in your cart. Checkout
```

`GET /?culture=he&items=2` answers in Hebrew, from the catalog's YAML and the store's JSON:

```text
חנות הגינה של קונטוסו
3 מוצרים בקטלוג
Garden hose: 24.00 ליחידה, 3 פריטים במלאי. הוספה לעגלה
Watering can: 12.50 ליחידה, פריט אחד במלאי. הוספה לעגלה
Pruning shears: 18.75 ליחידה, אזל מהמלאי. הוספה לעגלה
שני פריטים בעגלה שלך. לתשלום
```

`GET /?culture=es&items=2` answers in Spanish:

```text
Tienda de jardín Contoso
3 productos en el catálogo
Garden hose: 24,00 cada uno, 3 en existencia. Añadir al carrito
Watering can: 12,50 cada uno, Uno en existencia. Añadir al carrito
Pruning shears: 18,75 cada uno, Agotado. Añadir al carrito
2 artículos en tu carrito. Pagar
```

`GET /?culture=fr&items=2` answers in French, from the locale pack:

```text
Jardinerie Contoso
3 produits au catalogue
Garden hose: 24,00 l'unité, 3 en stock. Ajouter au panier
Watering can: 12,50 l'unité, Un en stock. Ajouter au panier
Pruning shears: 18,75 l'unité, Épuisé. Ajouter au panier
2 articles dans votre panier. Payer
```

## Check it with Locali

Locali reads the example after its build:

```shell
dotnet tool install --global formaui-net.Locali --prerelease
locali --path Contoso.Catalog.slnx --severity warning
```

It reads every locale file, YAML and JSON, checks each of the nine lookups against them, and reports nothing.
[`locali/expected.json`](locali/expected.json) is its report.

## Missteps

Each folder under [`locali/missteps`](locali/missteps) holds the files a misstep changes, at their paths in the
example. Copy them over the example to make the misstep. Its `expected.json` is Locali's report over it.

### An entry left out

[`missing-entry`](locali/missteps/missing-entry) leaves `Add to cart` out of the catalog's Hebrew file, so the store
shows it in English under `he`. Locali reports LOC0207 at the lookup, naming the text and the culture.

### A file that isn't YAML

[`malformed-yaml`](locali/missteps/malformed-yaml) leaves a quote unclosed in the catalog's Hebrew file, so the
runtime refuses the file. Locali reports LOC0126 at the quote left unclosed, where YamlDotNet places the error.

### The format kept private

[`format-kept-private`](locali/missteps/format-kept-private) references the YAML package with `PrivateAssets="all"`
from both the catalog and the pack, so its build files reach neither the store nor anything else referencing them.
Forma's build fails the store: it records the format, and the store doesn't compile against the format's assembly.
Locali can't ask the store's build for its formats, so it leaves the store's locale files and code unread, and
reports LOC0035 at the store, naming the build's error.

### A pack without the format's build files

[`pack-without-build-assets`](locali/missteps/pack-without-build-assets) references the YAML package from the pack
with `ExcludeAssets="build;buildTransitive"`. The exclusion reaches the packages the YAML package depends on, Forma's
among them, so the pack's build gets neither the format nor Forma's build files: it embeds no `fr.yaml` and builds no
pack. The store shows the catalog in English under `fr`. Locali reports LOC0127 at `fr.yaml`, which the pack's build
gives no format for, naming the format and its assembly, and LOC0128 at the store, which references the pack and never
reads it.
