namespace Forma.Locali.Linting;

using Forma.Framework.Localization.Files;
using Forma.Framework.Localization.Parser;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Rules;

/// <summary>Reports what a file's format finds wrong with it, then runs the rules over the file, those reading the metadata only where it parses.</summary>
/// <param name="checkers">The rules to run over a file.</param>
public sealed class SchemaLinter(IEnumerable<ILocalizationFileRuleChecker> checkers) : ISchemaLinter
{
    private readonly IEnumerable<ILocalizationFileRuleChecker> _checkers = checkers ?? throw new ArgumentNullException(nameof(checkers));

    /// <inheritdoc />
    public IReadOnlyList<LintingDiagnostic> Lint(LocalizationDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var context = Establish(document);

        // A file of a schema major this build does not define may follow rules another version defines, so whatever rests on the schema rests on that.
        var isOfAnotherSchema = context?.Metadata is not null && context.DeclaresAnotherSchemaMajor;
        var unrecognized = UnrecognizedPositions(document);

        LintingDiagnostic Settle(LintingDiagnostic diagnostic)
        {
            return isOfAnotherSchema || unrecognized.Contains((diagnostic.Line, diagnostic.Column))
                ? diagnostic with { IsUnrecognized = true }
                : diagnostic;
        }

        string? Field(string name)
        {
            return context?.Metadata is not null ? context.Field(name) : null;
        }

        // What stops parsing is wrong whatever version reads the file; anything else may rest on what the file's schema defines.
        var found = FormatFindings.Diagnose(document, Field)
            .Select(reported => reported.Finding.Kind == LocaleFileFindingKind.Unreadable ? reported.Diagnostic : Settle(reported.Diagnostic))
            .ToList();

        // The rules read a file its format read to the end and whose metadata entry it carries.
        if (!document.Inspection.IsComplete || context is null)
        {
            return found;
        }

        if (context.Marker.PropertyIndex != 0)
        {
            // The runtime is order-agnostic about presence alone, so a marker sitting elsewhere still loads.
            found.Add(Settle(document.Diagnose(
                context.Marker.NamePosition,
                LintingCodes.MarkerNotFirst,
                $"'{LocalizationSchema.Marker}' is entry {context.Marker.PropertyIndex + 1}; it has to be the first.")));
        }

        // Metadata that does not parse is reported once, by its format, rather than by each rule reading its fields.
        foreach (var checker in _checkers)
        {
            if (context.Metadata is not null || !checker.ReadsMetadata)
            {
                var start = context.Reported.Count;
                checker.Check(context);
                found.AddRange(context.Reported.Skip(start).Select(diagnostic => checker.HoldsAcrossVersions ? diagnostic : Settle(diagnostic)));
            }
        }

        return found;
    }

    // Where a rule finds something at a key shaped like a reserved entry the runtime does not define, or beneath one, what it finds rests on what that entry means.
    private static HashSet<(int Line, int Column)> UnrecognizedPositions(LocalizationDocument document)
    {
        static bool IsUnrecognized(string sections, string name)
        {
            return ReservedNames.IsUndefined(name) || (sections.Length > 0 && sections.Split('.').Any(ReservedNames.IsUndefined));
        }

        var positions = new HashSet<(int Line, int Column)>();
        foreach (var section in document.Sections.Where(section => IsUnrecognized(section.Section, section.Name)))
        {
            positions.Add((section.NamePosition.Line, section.NamePosition.Column));
        }

        foreach (var entry in document.Entries.Where(entry => IsUnrecognized(entry.Section, entry.Name)))
        {
            positions.Add((entry.NamePosition.Line, entry.NamePosition.Column));
            positions.Add((entry.ValuePosition.Line, entry.ValuePosition.Column));
        }

        return positions;
    }

    // Of two markers at the top level the runtime reads the last, so that is the one checked; one that isn't text, or doesn't parse, declares no fields.
    private static LocalizationFileContext? Establish(LocalizationDocument document)
    {
        var index = IndexOfMarker(document);
        if (index < 0)
        {
            return null;
        }

        var marker = document.Entries[index];
        if (marker.Value is { } value && LocaleFieldParser.Parse(value) is { IsValid: true } parsed)
        {
            return new LocalizationFileContext(document, marker, parsed, value);
        }

        return new LocalizationFileContext(document, marker, null, null);
    }

    private static int IndexOfMarker(LocalizationDocument document)
    {
        for (var index = document.Entries.Count - 1; index >= 0; index--)
        {
            if (document.Entries[index].IsTopLevel && string.Equals(document.Entries[index].Name, LocalizationSchema.Marker, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
