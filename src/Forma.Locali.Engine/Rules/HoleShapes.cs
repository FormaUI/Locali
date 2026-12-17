namespace Forma.Locali.Rules;

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using Forma.Framework.Localization;
using Forma.Framework.Localization.Parser;

/// <summary>Finds text shaped like a hole that names nothing a value can be read by.</summary>
internal static partial class HoleShapes
{
    /// <summary>Every run written as a hole whose name the runtime cannot read, or as an ICU MessageFormat expression.</summary>
    /// <param name="format">The format to read.</param>
    public static List<SuspectHole> Suspect(string format)
    {
        var suspect = new List<SuspectHole>();

        foreach (var run in BraceRuns(format))
        {
            var inner = format[(run.Open + 1)..run.Close];

            if (run.IcuExpression is { } expression)
            {
                suspect.Add(expression);
            }
            else if (Unreadable(inner))
            {
                suspect.Add(new(inner, null));
            }
        }

        return suspect;
    }

    /// <summary>The indices a composite key's placeholders fill, as Forma's adapter for Microsoft's localizer reads a key writing a composite placeholder and no hole or expression of Forma's; empty for any other key.</summary>
    /// <param name="key">The key to read.</param>
    public static HashSet<int> CompositeIndices(string key)
    {
        var indices = new HashSet<int>();

        if (key.Contains(LocaleExpressionParser.OpeningDelimiter, StringComparison.Ordinal) || HoleNames.Distinct(key).Count > 0)
        {
            return indices;
        }

        foreach (var run in BraceRuns(key))
        {
            if (run.IcuExpression is null && CompositeIndex(key[(run.Open + 1)..run.Close]) is { } index)
            {
                indices.Add(index);
            }
        }

        return indices;
    }

    /// <summary>The index a run written as a composite placeholder fills, <c>0</c> of <c>{0:N2}</c>, or null where it's no composite placeholder.</summary>
    /// <param name="inner">What the run's braces enclose.</param>
    public static int? CompositeIndex(string inner)
    {
        var end = 0;
        while (end < inner.Length && char.IsAsciiDigit(inner[end]))
        {
            end++;
        }

        return end > 0 && (end == inner.Length || inner[end] is ',' or ':') && int.TryParse(inner.AsSpan(0, end), NumberStyles.None, CultureInfo.InvariantCulture, out var index) ? index : null;
    }

    /// <summary>The format with each ICU MessageFormat expression it writes taken out, so a category's text is read as no hole.</summary>
    /// <param name="format">The format to read.</param>
    public static string WithoutIcuExpressions(string format)
    {
        var kept = new StringBuilder(format.Length);
        var copied = 0;

        foreach (var run in BraceRuns(format).Where(run => run.IcuExpression is not null))
        {
            kept.Append(format, copied, run.Open - copied);
            copied = run.Close + 1;
        }

        return kept.Append(format, copied, format.Length - copied).ToString();
    }

    /// <summary>What a suspect run would be written as in Forma's own form, as a clause ending a diagnostic's sentence, or empty where Forma has no form for it or the argument is no name Forma reads.</summary>
    /// <param name="expression">The ICU expression the run is written as.</param>
    public static string FormaForm(IcuExpression expression)
        => !LocaleName.IsValid(expression.Argument) ? string.Empty : expression.Kind switch
        {
            "plural" => $"; write it as '[$ [{expression.Argument}] plural; …; $]'",
            "select" => $"; write a choice by gender as '[$ [{expression.Argument}] gender; …; $]'",
            _ => string.Empty,
        };

    // The runs the runtime reads at each brace: a doubled brace is text, an ICU expression runs to the brace closing the one it
    // opens with, and any other run to its first closing brace.
    private static IEnumerable<BraceRun> BraceRuns(string format)
    {
        for (var index = 0; index < format.Length; index++)
        {
            if (format[index] != '{')
            {
                continue;
            }

            if (index + 1 < format.Length && format[index + 1] == '{')
            {
                // A doubled brace is the written way to keep one as text.
                index++;

                continue;
            }

            if (IcuExpressionAt(format, index) is { } expression)
            {
                yield return new(index, expression.Close, expression.Hole);
                index = expression.Close;

                continue;
            }

            var close = format.IndexOf('}', index + 1, StringComparison.Ordinal);
            if (close < 0)
            {
                yield break;
            }

            yield return new(index, close, null);
            index = close;
        }
    }

    // A run the runtime reads at a brace, from the brace opening it to the one closing it, with the ICU expression it is written as.
    private readonly record struct BraceRun(int Open, int Close, SuspectHole? IcuExpression);

    // ICU's own shape: a brace opening on an argument, its kind, then a category opening its text in braces, as
    // "{Count, plural, one {…} other {…}}". No prose writes it, so a space inside it leaves it reported.
    [GeneratedRegex(@"\G\{\s*(?<argument>[^\s{},:]+)\s*,\s*(?<kind>plural|selectordinal|select)\s*,\s*(?:offset:\s*\d+\s+)?(?:=\d+|[^\s{}]+)\s*\{", RegexOptions.CultureInvariant)]
    private static partial Regex IcuPrefix();

    // The expression runs to the brace closing the one it opens with, counting the braces its categories nest.
    private static (SuspectHole Hole, int Close)? IcuExpressionAt(string format, int index)
    {
        if (IcuPrefix().Match(format, index) is not { Success: true } match)
        {
            return null;
        }

        var depth = 0;
        for (var position = index; position < format.Length; position++)
        {
            depth += format[position] switch
            {
                '{' => 1,
                '}' => -1,
                _ => 0,
            };

            if (depth == 0)
            {
                var expression = new IcuExpression(match.Groups["argument"].Value, match.Groups["kind"].Value);

                return (new(format[(index + 1)..position], expression), position);
            }
        }

        return null;
    }

    // Text a reader could have meant as prose is left alone; neither part of a hole carries a space.
    private static bool Intended(string part)
        => part.Length != 0 && !part.Any(char.IsWhiteSpace);

    // The runtime splits on the first colon, then on a comma inside what precedes it.
    private static bool Unreadable(string inner)
    {
        var colon = inner.AsSpan().IndexOf(':');
        var head = colon < 0 ? inner : inner[..colon];
        var comma = head.AsSpan().IndexOf(',');
        var name = comma < 0 ? head : head[..comma];

        if (!Intended(name))
        {
            return false;
        }

        if (!LocaleName.IsValid(name))
        {
            return true;
        }

        // A name the runtime reads still leaves the hole unread when the alignment is not a number.
        var alignment = comma < 0 ? null : head[(comma + 1)..];

        return alignment is not null
            && Intended(alignment)
            && !int.TryParse(alignment, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _);
    }
}

/// <summary>A run written as a hole whose name the runtime cannot read.</summary>
/// <param name="Text">What its braces enclose.</param>
/// <param name="Expression">The ICU MessageFormat expression it is written as, or null where it is written as a hole.</param>
internal sealed record SuspectHole(string Text, IcuExpression? Expression);

/// <summary>An ICU MessageFormat expression, which the runtime reads as text.</summary>
/// <param name="Argument">The argument it selects by.</param>
/// <param name="Kind">Its kind: <c>plural</c>, <c>select</c> or <c>selectordinal</c>.</param>
internal sealed record IcuExpression(string Argument, string Kind);
