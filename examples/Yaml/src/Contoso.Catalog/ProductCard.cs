namespace Contoso.Catalog;

using System.Globalization;

using Forma.Framework.Localization;

/// <summary>The card the catalog shows for a product.</summary>
/// <param name="locale">The card's texts.</param>
public sealed class ProductCard(IStringLocale<ProductCard> locale)
{
    /// <summary>The card's line for a product, in the current culture.</summary>
    /// <param name="product">The product.</param>
    public string Describe(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        var price = locale["{Price} each", product.Price.ToString("0.00", CultureInfo.CurrentCulture)];
        var stock = product.Stock == 0
            ? locale["Out of stock"]
            : locale["[$ [Count] plural; one: One in stock; other: # in stock; $]", product.Stock];

        return $"{product.Name}: {price}, {stock}. {locale["Add to cart"]}";
    }
}
