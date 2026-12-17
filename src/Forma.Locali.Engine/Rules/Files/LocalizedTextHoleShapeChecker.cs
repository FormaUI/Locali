namespace Forma.Locali.Rules.Files;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;

/// <summary>Checks that a text writes nothing shaped like a hole the runtime cannot read.</summary>
public sealed class LocalizedTextHoleShapeChecker : ILocalizationFileRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.LocalizedTextHoleShapedText;

    /// <inheritdoc />
    public bool ReadsMetadata
        => false;

    /// <inheritdoc />
    public void Check(LocalizationFileContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var entry in context.Document.Entries)
        {
            if (!entry.IsText || entry.Value is not { } text || entry.Name == LocalizationSchema.Marker)
            {
                continue;
            }

            // Forma's adapter for Microsoft's localizer fills a composite key's placeholders, in its text too, with string.Format.
            var compositeIndices = HoleShapes.CompositeIndices(entry.Name);

            foreach (var suspect in HoleShapes.Suspect(text))
            {
                if (suspect.Expression is null && HoleShapes.CompositeIndex(suspect.Text) is { } index && compositeIndices.Contains(index))
                {
                    continue;
                }

                context.Report(
                    Code,
                    entry.ValuePosition,
                    suspect.Expression is { } expression
                        ? $"The text of '{entry.Name}' writes the ICU expression '{{{expression.Argument}, {expression.Kind}, …}}', which the runtime doesn't read, so it renders as written{HoleShapes.FormaForm(expression)}."
                        : $"The text of '{entry.Name}' writes '{{{suspect.Text}}}', which is not a name a value can be read by, so it renders as written.");
            }
        }
    }
}
