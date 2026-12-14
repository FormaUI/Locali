namespace Forma.Locali.Rules.Files;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;

/// <summary>Checks that the culture the file declares is the one its own name gives it.</summary>
public sealed class CultureMatchesChecker : ILocalizationFileRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.CultureMismatch;

    /// <inheritdoc />
    public bool ReadsMetadata
        => true;

    /// <inheritdoc />
    public void Check(LocalizationFileContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.ExpectedCulture is not { } expected
            || context.Field(LocalizationSchema.CultureField) is not { } written
            || string.Equals(written, expected, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        context.Report(Code, $"The file declares '{LocalizationSchema.CultureField}: {written}' but is named for '{expected}'.");
    }
}
