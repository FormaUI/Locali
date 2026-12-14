namespace Forma.Locali.Rules.Sources;

using Forma.Framework.Localization.Parser.Syntax;
using Forma.Locali.Diagnostics;

/// <summary>Checks that every expression a key carries follows the grammar.</summary>
public sealed class MalformedExpressionChecker : ICallsiteRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.MalformedSourceExpression;

    /// <inheritdoc />
    public void Check(CallsiteContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        foreach (var diagnostic in context.Expression.Diagnostics)
        {
            var message = $"The key's expression is malformed: {diagnostic.Kind}.";
            if (diagnostic.Kind is LocaleDiagnosticKind.UnknownKeyword or LocaleDiagnosticKind.UnknownFieldName)
            {
                context.ReportUnrecognized(Code, message);
            }
            else
            {
                context.Report(Code, message);
            }
        }
    }
}
