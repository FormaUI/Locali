namespace Forma.Locali.Rules.Files;

using Forma.Locali.Diagnostics;

/// <summary>Checks that no key or section is shaped like a reserved entry the runtime does not define, allowing for the doubled dollar sign that escapes the shape.</summary>
public sealed class ReservedKeyShapeChecker : ILocalizationFileRuleChecker
{
    private const string Explanation = "is shaped like a reserved entry the runtime does not define, so the file does not load; double the '$' to keep it as text.";

    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.ReservedShapedKey;

    /// <inheritdoc />
    public bool ReadsMetadata
        => false;

    /// <inheritdoc />
    public void Check(LocalizationFileContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var section in context.Document.Sections)
        {
            if (ReservedNames.IsUndefined(section.Name))
            {
                context.ReportUnrecognized(Code, section.NameOffset, $"Section '{section.Name}' {Explanation}");
            }
        }

        foreach (var entry in context.Document.Entries)
        {
            if (ReservedNames.IsUndefined(entry.Name))
            {
                context.ReportUnrecognized(Code, entry.NameOffset, $"The key '{entry.Name}' {Explanation}");
            }
        }
    }
}
