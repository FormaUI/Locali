namespace Contoso.Pricing

open System

/// A line of a quote: a product, how many of it, and the price of one.
type QuoteLine =
    { Product: string
      Quantity: int
      UnitPrice: decimal }

/// A quote for an order: its lines, the discount it takes, and what its shipping costs.
type Quote =
    { Lines: QuoteLine list
      DiscountPercent: int
      Shipping: decimal }

    /// What the lines cost before the discount.
    member quote.Subtotal =
        quote.Lines |> List.sumBy (fun line -> decimal line.Quantity * line.UnitPrice)

    /// What the discount takes off the subtotal.
    member quote.Discount =
        Math.Round(quote.Subtotal * decimal quote.DiscountPercent / 100m, 2)

    /// What the order costs, shipping included.
    member quote.Total = quote.Subtotal - quote.Discount + quote.Shipping
