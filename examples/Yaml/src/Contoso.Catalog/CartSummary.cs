namespace Contoso.Catalog;

using Forma.Framework.Localization;

/// <summary>The summary the catalog shows of a shopper's cart.</summary>
/// <param name="locale">The summary's texts.</param>
public sealed class CartSummary(IStringLocale<CartSummary> locale)
{
    /// <summary>The summary of a cart holding a number of items, in the current culture.</summary>
    /// <param name="items">How many items the cart holds.</param>
    public string Describe(int items)
        => items == 0
            ? locale["Your cart is empty"]
            : $"{locale["[$ [Count] plural; one: One item; other: # items; $] in your cart", items]}. {locale["Checkout"]}";
}
