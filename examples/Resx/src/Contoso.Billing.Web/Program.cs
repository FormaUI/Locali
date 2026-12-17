using Contoso.Billing.Web;

using Forma.Framework.Localization.Runtime;
using Forma.Framework.Localization.StringLocalizerAdapter;

var builder = WebApplication.CreateBuilder(args);

// Forma's adapter answers IStringLocalizer<T>, registered ahead of Microsoft's localization, which adds a localizer only
// where none is registered.
builder.Services.AddFormaLocalization();
builder.Services.AddFormaStringLocalizerAdapter();
builder.Services.AddLocalization();
builder.Services.AddTransient<InvoicePage>();

var app = builder.Build();

// The culture comes from the request's query, as /?culture=he&lines=2 asks.
app.UseRequestLocalization(options => options
    .AddSupportedCultures("en", "he", "es")
    .AddSupportedUICultures("en", "he", "es")
    .SetDefaultCulture("en"));

app.MapGet("/", (InvoicePage page, int? lines, bool? paid) => page.Render("INV-1042", lines ?? 1, 412.50m, paid ?? false));

app.Run();
