namespace Contoso.Pricing

open System
open System.Globalization

open Forma.Framework.Localization

/// Writes a quote's lines in the current culture.
type QuoteWriter(locale: IStringLocale<QuoteWriter>) =

    let money (amount: decimal) = box (amount.ToString("0.00", CultureInfo.CurrentCulture))

    let text (name: string) (values: objnull array) = string locale.[name, ReadOnlySpan<objnull>(values)]

    /// The quote's lines: each product, the subtotal, the discount where it takes one, shipping, and the total.
    member _.Write(quote: Quote) : string seq =
        [ for line in quote.Lines do
              text "{Quantity} × {Product} at {Price}" [| box line.Quantity; box line.Product; money line.UnitPrice |]

          text "Subtotal: {Amount}" [| money quote.Subtotal |]

          if quote.DiscountPercent > 0 then
              text "{Percent}% off: -{Amount}" [| box quote.DiscountPercent; money quote.Discount |]

          text "Shipping: {Amount}" [| money quote.Shipping |]
          text "Total: {Amount}" [| money quote.Total |] ]
        :> string seq
