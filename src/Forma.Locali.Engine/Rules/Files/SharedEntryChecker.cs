namespace Forma.Locali.Rules.Files;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;

/// <summary>Checks that every shared entry is an object holding entries alone, which is the only shape the runtime loads.</summary>
public sealed class SharedEntryChecker : ILocalizationFileRuleChecker
{
    private const string NestedSharedSuffix = "." + LocalizationSchema.SharedKey;

    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.MalformedShared;

    /// <inheritdoc />
    public bool ReadsMetadata
        => false;

    /// <inheritdoc />
    public void Check(LocalizationFileContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var entry in context.Document.Entries)
        {
            // An entry is a leaf, so a shared entry that reaches here was given something other than an object.
            if (entry.Name == LocalizationSchema.SharedKey)
            {
                context.Report(Code, entry.NameOffset, $"'{LocalizationSchema.SharedKey}' is given a value that is not an object, so the file does not load; a shared section holds entries alone.");
            }
        }

        foreach (var section in context.Document.Sections)
        {
            if (IsShared(section.Section))
            {
                context.Report(Code, section.NameOffset, $"'{LocalizationSchema.SharedKey}' nests '{section.Name}', so the file does not load; a shared section holds entries alone.");
            }
        }
    }

    // A section sits directly inside a shared one where the last of the sections above it is shared.
    private static bool IsShared(string section)
        => section == LocalizationSchema.SharedKey || section.EndsWith(NestedSharedSuffix, StringComparison.Ordinal);
}
