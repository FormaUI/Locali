namespace Contoso.Billing.Web;

using System.Text;

using Contoso.Billing.Web.Properties;

using Microsoft.Extensions.Localization;

/// <summary>An invoice as its customer reads it.</summary>
/// <param name="localizer">The page's texts.</param>
public sealed class InvoicePage(IStringLocalizer<InvoicePage> localizer)
{
    /// <summary>The invoice as text, in the current culture.</summary>
    /// <param name="number">The invoice's number.</param>
    /// <param name="lines">How many lines the invoice bills.</param>
    /// <param name="total">What the invoice comes to.</param>
    /// <param name="isPaid">Whether the customer has paid it.</param>
    public string Render(string number, int lines, decimal total, bool isPaid)
    {
        var page = new StringBuilder();
        page.AppendLine(Resources.CompanyName);
        page.AppendLine(localizer["Invoice {0}", number]);
        page.AppendLine(localizer["[$ [Count] plural; one: One line; other: # lines; $]", lines]);
        page.AppendLine(localizer["Total: {0:N2}", total]);
        page.AppendLine(isPaid ? localizer["Paid"] : localizer["Payment due"]);
        page.AppendLine(localizer["Questions? Write to {Address}.", Resources.SupportAddress]);

        return page.ToString();
    }
}
