namespace Forma.Locali.Rules.Files;

using Forma.Framework.Localization.Files;
using Forma.Framework.Localization.Language;
using Forma.Framework.Localization.Parser.Syntax;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>Checks that a text fills only the holes its key names.</summary>
public sealed class LocalizedTextHolesChecker : ILocalizationFileRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.UnknownLocalizedTextHole;

    /// <inheritdoc />
    public bool ReadsMetadata
        => false;

    /// <inheritdoc />
    public void Check(LocalizationFileContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var entry in context.Document.Entries)
        {
            // The metadata entry declares what the file is, and a null value is the key left as written.
            if (!entry.IsText || entry.Value is not { } text || entry.Name == LocalizationSchema.Marker)
            {
                continue;
            }

            Compare(context, entry, text);
        }
    }

    private void Compare(LocalizationFileContext context, LocalizationEntry entry, string text)
    {
        // An ICU expression is reported whole as one the runtime doesn't read, so its categories fill no hole of their own.
        var readText = HoleShapes.WithoutIcuExpressions(text);
        var filled = HoleNames.Filled(readText);

        if (filled.Count == 0)
        {
            return;
        }

        var named = HoleNames.Filled(entry.Name);
        var counted = Arguments(readText, LocaleExpressionEvaluator.PluralKeyword);
        var gendered = Arguments(readText, LocaleExpressionEvaluator.GenderKeyword);

        foreach (var hole in filled)
        {
            if (named.Contains(hole, StringComparer.Ordinal))
            {
                continue;
            }

            // A plural expression counting a name the lookup doesn't give can't be evaluated, so the runtime shows the key's
            // own text in place of the whole text; a gender expression reading one is given no gender, so it renders `other`.
            var message = counted.Contains(hole, StringComparer.Ordinal)
                ? $"The text of '{entry.Name}' counts '{hole}', which the key does not name, so the runtime shows the key's own text in its place."
                : gendered.Contains(hole, StringComparer.Ordinal)
                    ? $"The text of '{entry.Name}' reads the gender of '{hole}', which the key does not name, so the expression renders its 'other' field."
                    : $"The text of '{entry.Name}' fills '{hole}', which the key does not name, so it renders as written.";

            context.Report(Code, entry.ValuePosition, message);
        }
    }

    // The names the format's expressions of a keyword read as their arguments.
    private static List<string> Arguments(string format, LocaleKeyword keyword)
    {
        var names = new List<string>();

        foreach (var expression in HoleNames.Expressions(format))
        {
            if (!expression.NameSpan.IsEmpty && LocaleExpressions.Names(expression, format, keyword))
            {
                names.Add(expression.NameSpan.Slice(format).ToString());
            }
        }

        return names;
    }
}
