namespace Forma.Locali.Rules.Files;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>Checks that the shared section precedes every entry and section.</summary>
public sealed class ReservedEntryOrderChecker : ILocalizationFileRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.ReservedEntryOutOfOrder;

    /// <inheritdoc />
    public bool ReadsMetadata
        => false;

    /// <inheritdoc />
    public void Check(LocalizationFileContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var sawTopLevelItem = false;
        var sawUndefinedReservedName = false;

        // The top-level items in order, a section's entries standing for the section once.
        foreach (var (name, position) in GetTopLevelItems(context.Document))
        {
            if (name == LocalizationSchema.SharedKey)
            {
                var message = $"'{LocalizationSchema.SharedKey}' has to come before every entry and section, directly after '{LocalizationSchema.Marker}'.";
                if (sawTopLevelItem)
                {
                    context.Report(Code, position, message);
                }

                // A reserved entry the runtime does not define may be one another version defines to come first.
                else if (sawUndefinedReservedName)
                {
                    context.ReportUnrecognized(Code, position, message);
                }
            }
            else if (ReservedNames.IsUndefined(name))
            {
                sawUndefinedReservedName = true;
            }
            else if (name != LocalizationSchema.Marker)
            {
                sawTopLevelItem = true;
            }
        }
    }

    private static IEnumerable<(string Name, LocaleFilePosition Position)> GetTopLevelItems(LocalizationDocument document)
    {
        var lastSection = default(string);
        foreach (var entry in document.Entries)
        {
            if (entry.IsTopLevel)
            {
                lastSection = null;
                yield return (entry.Name, entry.NamePosition);
            }
            else
            {
                var section = entry.Section.Split('.')[0];
                if (section != lastSection)
                {
                    lastSection = section;
                    yield return (section, entry.NamePosition);
                }
            }
        }
    }
}
