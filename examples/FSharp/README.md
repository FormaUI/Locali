# F#: a library in a language Locali doesn't read

Contoso's pricing library, written in F# and localized in YAML, and a C# console application that prints its quotes.
It shows that:

- an F# library takes Forma's localization as a C# library does: it looks its texts up through `IStringLocale<T>`, and
  Forma's build embeds its YAML locale files through the format's package;
- a C# application looks up texts of the library's types, which the runtime reads from the library's locale files;
- Locali reads the F# library's locale files and checks each C# lookup on the library's types against them. It doesn't
  read F# code, so the library's own lookups go unchecked, and the run says so.

## Projects

| Project | What it is |
| --- | --- |
| `Contoso.Localization.Yaml` | The YAML format's package, as the [YAML example](../Yaml/README.md) builds it. |
| `Contoso.Pricing` | The pricing library, in F#: a quote, a shipping policy, and `QuoteWriter`, which writes a quote's lines through `IStringLocale<QuoteWriter>`. Its Hebrew and Spanish YAML files hold the texts of `QuoteWriter` and `ShippingPolicy`. It references Forma's localization and the format's package. |
| `Contoso.Pricing.Cli` | A C# console application that prints two quotes in the culture its command line names. `QuotePrinter` adds what the shipping policy promises, through `IStringLocale<ShippingPolicy>`. It references the library and Forma's runtime. |

## How it works

### F# code, Forma's lookups

`QuoteWriter` takes `IStringLocale<QuoteWriter>` and fills each text's holes from the values it passes, in the order
the holes first appear:

```fsharp
let text (name: string) (values: objnull array) = string locale.[name, ReadOnlySpan<objnull>(values)]

text "{Quantity} × {Product} at {Price}" [| box line.Quantity; box line.Product; money line.UnitPrice |]
```

The indexer takes its values as `params ReadOnlySpan<object?>`, which F# sees as a span of `objnull`, the type `box`
gives under nullness checking.

### One file for each culture

`.locales/he.yaml` is named for its culture alone, so the runtime reads it for the library's root namespace,
`Contoso.Pricing`, and each section in it names a type below that namespace:

```yaml
$localization: "SchemaVersion: 1.0.0; Culture: he;"
QuoteWriter:
  "Subtotal: {Amount}": "סכום ביניים: {Amount}"
ShippingPolicy:
  "Free shipping": "משלוח חינם"
  "Arrives in [$ [Days] plural; one: one day; other: # days; $]": "יגיע בתוך [$ [Days] plural; one: יום אחד; two: יומיים; other: # ימים; $]"
```

The C# application's `IStringLocale<ShippingPolicy>` reads the `ShippingPolicy` section, as the library's own lookups
read `QuoteWriter`'s.

## Build and run

The example needs the .NET 11 SDK and nuget.org. Pack the format first, into the `packages` folder the example's
`nuget.config` names, as its publisher would publish it, then build:

```shell
dotnet pack src/Contoso.Localization.Yaml -c Release -o packages
dotnet build Contoso.Pricing.slnx
```

The application prints a quote for a garden hose, below the threshold for free shipping, and one for watering cans
and pruning shears, above it, taking 10% off.

`dotnet run --project src/Contoso.Pricing.Cli -- en` prints the source texts:

```text
2 × Garden hose at 24.00
Subtotal: 48.00
Shipping: 7.50
Total: 55.50
Free shipping from 100.00
Arrives in 2 days

3 × Watering can at 12.50
4 × Pruning shears at 18.75
Subtotal: 112.50
10% off: -11.25
Shipping: 0.00
Total: 101.25
Free shipping
Arrives in 2 days
```

`dotnet run --project src/Contoso.Pricing.Cli -- he` prints Hebrew, which has a form for two:

```text
2 × Garden hose ב-24.00
סכום ביניים: 48.00
משלוח: 7.50
סה״כ: 55.50
משלוח חינם מ-100.00
יגיע בתוך יומיים

3 × Watering can ב-12.50
4 × Pruning shears ב-18.75
סכום ביניים: 112.50
הנחה של 10%: -11.25
משלוח: 0.00
סה״כ: 101.25
משלוח חינם
יגיע בתוך יומיים
```

`dotnet run --project src/Contoso.Pricing.Cli -- es` prints Spanish, writing amounts the Spanish way:

```text
2 × Garden hose a 24,00
Subtotal: 48,00
Envío: 7,50
Total: 55,50
Envío gratis desde 100,00
Llega en 2 días

3 × Watering can a 12,50
4 × Pruning shears a 18,75
Subtotal: 112,50
10% de descuento: -11,25
Envío: 0,00
Total: 101,25
Envío gratis
Llega en 2 días
```

## Check it with Locali

Locali reads the example once the format is packed and the example restored, built or not. In a tree never built,
the SDK's F# compiler writes the library's reference assembly for the run, so the application's lookups on the
library's types are checked all the same:

```shell
dotnet pack src/Contoso.Localization.Yaml -c Release -o packages
dotnet restore Contoso.Pricing.slnx
dotnet tool install --global formaui-net.Locali --prerelease
locali --path Contoso.Pricing.slnx --severity warning
```

It reads both YAML files through the format the library's build gives, checks each of the application's three lookups
through `IStringLocale<ShippingPolicy>` against them, and reports nothing. It lists `Contoso.Pricing.fsproj` as a
project whose code it doesn't read, so `QuoteWriter`'s lookups go unchecked.
[`locali/expected.json`](locali/expected.json) is its report.

## Missteps

Each folder under [`locali/missteps`](locali/missteps) holds the files a misstep changes, at their paths in the
example. Copy them over the example, and delete each file its `expected.json` lists under `remove`, to make the
misstep. Its `expected.json` is Locali's report over it.

### An entry left out

[`missing-entry`](locali/missteps/missing-entry) leaves `Free shipping` out of the Hebrew file, so the application
prints it in English under `he`. Locali reports LOC0207 at the C# lookup, naming the text and the culture.

### A library without the format

[`runtime-without-format`](locali/missteps/runtime-without-format) drops the library's reference to the format's
package, so the library's build gives no format for `.yaml` files and embeds neither YAML file, and the application
prints its source texts in every culture. Locali reports LOC0127 at each YAML file, naming the project, the extension
and the format that reads it.
