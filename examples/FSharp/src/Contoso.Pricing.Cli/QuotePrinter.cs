namespace Contoso.Pricing.Cli;

using System.Globalization;

using Forma.Framework.Localization;

/// <summary>Prints a quote: its lines, and what the shipping policy promises for it.</summary>
/// <param name="writer">The pricing library's writer of a quote's lines.</param>
/// <param name="policy">The shipping policy the quote was made under.</param>
/// <param name="shipping">The shipping policy's texts, from the pricing library's locale files.</param>
public sealed class QuotePrinter(QuoteWriter writer, ShippingPolicy policy, IStringLocale<ShippingPolicy> shipping)
{
    /// <summary>The quote's lines, then the shipping policy's, in the current culture.</summary>
    /// <param name="quote">The quote.</param>
    public IReadOnlyList<string> Print(Quote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);

        List<string> lines = [.. writer.Write(quote)];
        lines.Add(quote.Shipping == 0
            ? shipping["Free shipping"]
            : shipping["Free shipping from {Amount}", policy.FreeFrom.ToString("0.00", CultureInfo.CurrentCulture)]);
        lines.Add(shipping["Arrives in [$ [Days] plural; one: one day; other: # days; $]", policy.DeliveryDays]);

        return lines;
    }
}
