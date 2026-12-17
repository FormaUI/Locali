using Contoso.Catalog;
using Contoso.Catalog.Web;

using Forma.Framework.Localization.Runtime;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFormaLocalization();
builder.Services.AddTransient<ProductCard>();
builder.Services.AddTransient<CartSummary>();
builder.Services.AddTransient<StorePage>();

var app = builder.Build();

// The culture comes from the request's query, as /?culture=he&items=2 asks.
app.UseRequestLocalization(options => options
    .AddSupportedCultures("en", "he", "es", "fr")
    .AddSupportedUICultures("en", "he", "es", "fr")
    .SetDefaultCulture("en"));

app.MapGet("/", (StorePage page, int? items) => page.Render(items ?? 0));

app.Run();
