namespace Contoso.Pricing

/// Contoso's shipping: free for an order whose subtotal reaches a threshold, a flat rate below it, and a delivery time.
type ShippingPolicy(freeFrom: decimal, rate: decimal, deliveryDays: int) =

    /// The subtotal from which shipping is free.
    member _.FreeFrom = freeFrom

    /// The days an order takes to arrive.
    member _.DeliveryDays = deliveryDays

    /// What shipping costs for an order of the subtotal given.
    member _.CostFor(subtotal: decimal) = if subtotal >= freeFrom then 0m else rate

    /// A quote for the lines given, taking the discount given, shipped under this policy.
    member policy.Quote(lines: QuoteLine seq, discountPercent: int) =
        let lines = List.ofSeq lines
        let subtotal = lines |> List.sumBy (fun line -> decimal line.Quantity * line.UnitPrice)

        { Lines = lines
          DiscountPercent = discountPercent
          Shipping = policy.CostFor subtotal }
