using System.Globalization;
using System.Text;

using Contoso.Pricing;
using Contoso.Pricing.Cli;

using Forma.Framework.Localization.Runtime;

using Microsoft.Extensions.DependencyInjection;

// The culture comes from the command line, as `dotnet run -- he` asks.
var culture = CultureInfo.GetCultureInfo(args.Length > 0 ? args[0] : "en");
CultureInfo.CurrentCulture = culture;
CultureInfo.CurrentUICulture = culture;
Console.OutputEncoding = Encoding.UTF8;

using var services = new ServiceCollection()
    .AddFormaLocalization()
    .AddSingleton(new ShippingPolicy(100m, 7.50m, 2))
    .AddTransient<QuoteWriter>()
    .AddTransient<QuotePrinter>()
    .BuildServiceProvider();

var policy = services.GetRequiredService<ShippingPolicy>();
var printer = services.GetRequiredService<QuotePrinter>();
Quote[] quotes =
[
    policy.Quote([new QuoteLine("Garden hose", 2, 24.00m)], 0),
    policy.Quote([new QuoteLine("Watering can", 3, 12.50m), new QuoteLine("Pruning shears", 4, 18.75m)], 10),
];

Console.WriteLine(string.Join($"{Environment.NewLine}{Environment.NewLine}", quotes.Select(quote => string.Join(Environment.NewLine, printer.Print(quote)))));
