namespace Contoso.Catalog;

/// <summary>A product the catalog lists.</summary>
/// <param name="Name">The product's name, as the catalog's data gives it.</param>
/// <param name="Price">The price of one, in the store's currency.</param>
/// <param name="Stock">How many are in stock.</param>
public sealed record Product(string Name, decimal Price, int Stock);
