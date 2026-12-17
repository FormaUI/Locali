namespace Contoso.Catalog.Web;

using System.Text;

using Forma.Framework.Localization;

/// <summary>The store's front page: the catalog's products and the shopper's cart.</summary>
/// <param name="locale">The page's own texts.</param>
/// <param name="card">The catalog's product card.</param>
/// <param name="cart">The catalog's cart summary.</param>
public sealed class StorePage(IStringLocale<StorePage> locale, ProductCard card, CartSummary cart)
{
    private static readonly Product[] Products =
    [
        new("Garden hose", 24.00m, 3),
        new("Watering can", 12.50m, 1),
        new("Pruning shears", 18.75m, 0),
    ];

    /// <summary>The page as text, in the current culture.</summary>
    /// <param name="itemsInCart">How many items the shopper's cart holds.</param>
    public string Render(int itemsInCart)
    {
        var page = new StringBuilder();
        page.AppendLine(locale["Contoso Garden Store"]);
        page.AppendLine(locale["[$ [Count] plural; one: One product; other: # products; $] in the catalog", Products.Length]);

        foreach (var product in Products)
        {
            page.AppendLine(card.Describe(product));
        }

        page.AppendLine(cart.Describe(itemsInCart));

        return page.ToString();
    }
}
