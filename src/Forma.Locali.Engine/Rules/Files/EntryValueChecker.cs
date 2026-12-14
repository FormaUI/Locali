namespace Forma.Locali.Rules.Files;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>Checks that every entry is given text or null, the only values the runtime loads.</summary>
public sealed class EntryValueChecker : ILocalizationFileRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.InvalidEntryValue;

    /// <inheritdoc />
    public bool ReadsMetadata
        => false;

    /// <inheritdoc />
    public void Check(LocalizationFileContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var entry in context.Document.Entries)
        {
            if (!entry.IsText && !IsReportedElsewhere(entry))
            {
                context.Report(Code, entry.ValueOffset, $"'{entry.Name}' is given a value that is neither text nor null, so the file does not load.");
            }
        }
    }

    // The metadata entry, a shared entry and a key shaped like a reserved entry each have a rule of their own.
    private static bool IsReportedElsewhere(LocalizationEntry entry)
        => (entry.IsTopLevel && entry.Name == LocalizationSchema.Marker)
            || entry.Name == LocalizationSchema.SharedKey
            || (ReservedNames.IsShaped(entry.Name) && !ReservedNames.IsDefined(entry.Name));
}
