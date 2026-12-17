namespace Forma.Locali.Rules;

using System.Globalization;
using System.Text.RegularExpressions;

using Forma.Framework.Localization;

/// <summary>Finds text shaped like a hole that names nothing a value can be read by.</summary>
internal static partial class HoleShapes
{
    /// <summary>Every run written as a hole whose name the runtime cannot read, or as an ICU MessageFormat expression.</summary>
    /// <param name="format">The format to read.</param>
    public static List<SuspectHole> Suspect(string format)
    {
        var suspect = new List<SuspectHole>();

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
                suspect.Add(expression.Hole);
                index = expression.Close;

                continue;
            }

            var relative = format.AsSpan(index + 1).IndexOf('}');

            if (relative < 0)
            {
                break;
            }

            var close = index + 1 + relative;
            var inner = format[(index + 1)..close];

            if (Unreadable(inner))
            {
                suspect.Add(new(inner, null));
            }

            index = close;
        }

        return suspect;
    }

    /// <summary>What a suspect run would be written as in Forma's own form, as a clause ending a diagnostic's sentence, or empty where Forma has none.</summary>
    /// <param name="expression">The ICU expression the run is written as.</param>
    public static string FormaForm(IcuExpression expression)
        => expression.Kind switch
        {
            "plural" => $"; write it as '[$ [{expression.Argument}] plural; …; $]'",
            "select" => $"; write a choice by gender as '[$ [{expression.Argument}] gender; …; $]'",
            _ => string.Empty,
        };

    // ICU's own shape: a brace opening on an argument, its kind, then a category opening its text in braces, as
    // "{Count, plural, one {…} other {…}}". No prose writes it, so a space inside it leaves it reported.
    [GeneratedRegex(@"\G\{\s*(?<argument>[^\s{},]+)\s*,\s*(?<kind>plural|selectordinal|select)\s*,\s*(?:offset:\s*\d+\s+)?(?:=\d+|[^\s{}]+)\s*\{", RegexOptions.CultureInvariant)]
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
