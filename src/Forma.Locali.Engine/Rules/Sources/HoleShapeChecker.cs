namespace Forma.Locali.Rules.Sources;

using Forma.Locali.Diagnostics;
using Forma.Locali.Sources;

/// <summary>Checks that a key writes nothing shaped like a hole the runtime cannot read.</summary>
public sealed class HoleShapeChecker : ICallsiteRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.HoleShapedText;

    /// <inheritdoc />
    public void Check(CallsiteContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var suspect in HoleShapes.Suspect(context.Lookup.Key.Text))
        {
            context.Report(
                Code,
                suspect.Expression is { } expression
                    ? $"The key writes the ICU expression '{{{expression.Argument}, {expression.Kind}, …}}', which the runtime doesn't read, so it renders as written{HoleShapes.FormaForm(expression)}."
                    : $"The key writes '{{{suspect.Text}}}', which is not a name a value can be read by, so it renders as written; double the braces to keep it as text.");
        }
    }
}
