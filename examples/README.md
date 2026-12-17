# Examples

Small solutions a host could ship, each showing one way Forma's localization extends and what Locali reports over it.
Each builds and runs on its own, as its README says, and holds Locali to the report in its `locali` folder.

| Example | What it shows |
| --- | --- |
| [YAML](Yaml/README.md) | A locale file format a third party publishes as a package, reaching an application through a library and a locale pack. |
| [RESX](Resx/README.md) | A locale file format whose extension the SDK compiles, read by an application written against Microsoft's `IStringLocalizer` through Forma's adapter. |
| [F#](FSharp/README.md) | A library written in F#, which Locali reads the locale files of, and checks a C# application's lookups on its types against. |
