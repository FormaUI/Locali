using Contoso.Billing.Web;

using Forma.Framework.Localization.Runtime;
using Forma.Framework.Localization.StringLocalizerAdapter;

var builder = WebApplication.CreateBuilder(args);

// Microsoft's localization, then Forma's, with its adapter for IStringLocalizer<T>.
builder.Services.AddLocalization();
builder.Services.AddFormaLocalization();
builder.Services.AddFormaStringLocalizerAdapter();
builder.Services.AddTransient<InvoicePage>();

var app = builder.Build();

// The culture comes from the request's query, as /?culture=he&lines=2 asks.
app.UseRequestLocalization(options => options
    .AddSupportedCultures("en", "he", "es")
    .AddSupportedUICultures("en", "he", "es")
    .SetDefaultCulture("en"));

app.MapGet("/", (InvoicePage page, int? lines, bool? paid) => page.Render("INV-1042", lines ?? 1, 412.50m, paid ?? false));

app.Run();
