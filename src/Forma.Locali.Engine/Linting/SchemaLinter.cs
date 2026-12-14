namespace Forma.Locali.Linting;

using Forma.Framework.Localization.Files;
using Forma.Framework.Localization.Parser;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Rules;

/// <summary>Finds a file's metadata, then runs the rules over the file, those reading the metadata only where it parses.</summary>
/// <param name="checkers">The rules to run over a file.</param>
public sealed class SchemaLinter(IEnumerable<ILocalizationFileRuleChecker> checkers) : ISchemaLinter
{
    private readonly IEnumerable<ILocalizationFileRuleChecker> _checkers = checkers ?? throw new ArgumentNullException(nameof(checkers));

    /// <inheritdoc />
    public IReadOnlyList<LintingDiagnostic> Lint(LocalizationDocument document, string? expectedCulture)
    {
        ArgumentNullException.ThrowIfNull(document);

        var diagnostics = new List<LintingDiagnostic>();

        // A file carrying no metadata entry is reported for that alone, since its name is all that makes it a locale file.
        var context = Establish(document, expectedCulture, diagnostics);
        if (context is null)
        {
            return diagnostics;
        }

        // A file of a schema major this build does not define may follow rules another version defines, so whatever rests on the schema rests on that.
        var isOfAnotherSchema = context.Metadata is not null && context.DeclaresAnotherSchemaMajor;
        var unrecognized = UnrecognizedPositions(document);

        LintingDiagnostic Settle(LintingDiagnostic diagnostic)
        {
            return isOfAnotherSchema || unrecognized.Contains((diagnostic.Line, diagnostic.Column))
                ? diagnostic with { IsUnrecognized = true }
                : diagnostic;
        }

        var found = diagnostics.ConvertAll(Settle);

        // Metadata that does not parse is reported once, rather than by each rule reading its fields.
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
            positions.Add(document.Map.Locate(section.NameOffset));
        }

        foreach (var entry in document.Entries.Where(entry => IsUnrecognized(entry.Section, entry.Name)))
        {
            positions.Add(document.Map.Locate(entry.NameOffset));
            positions.Add(document.Map.Locate(entry.ValueOffset));
        }

        return positions;
    }

    private static LocalizationFileContext? Establish(
        LocalizationDocument document,
        string? expectedCulture,
        List<LintingDiagnostic> diagnostics)
    {
        var index = IndexOfMarker(document);
        if (index < 0)
        {
            diagnostics.Add(document.Diagnose(
                0,
                LintingCodes.MissingMarker,
                $"The file carries no '{LocalizationSchema.Marker}' entry, so it cannot be read as a localization file."));

            return null;
        }

        var marker = document.Entries[index];
        if (marker.PropertyIndex != 0)
        {
            // The runtime is order-agnostic about presence alone, so a marker sitting elsewhere still loads.
            diagnostics.Add(document.Diagnose(
                marker.NameOffset,
                LintingCodes.MarkerNotFirst,
                $"'{LocalizationSchema.Marker}' is entry {marker.PropertyIndex + 1}; it has to be the first."));
        }

        if (marker.Value is not { } value)
        {
            diagnostics.Add(document.Diagnose(
                marker.ValueOffset,
                LintingCodes.MalformedMetadata,
                $"'{LocalizationSchema.Marker}' carries no text."));

            return new LocalizationFileContext(document, marker, null, null, expectedCulture);
        }

        var parsed = LocaleFieldParser.Parse(value);
        if (!parsed.IsValid)
        {
            diagnostics.Add(document.Diagnose(
                marker.ValueOffset,
                LintingCodes.MalformedMetadata,
                $"'{LocalizationSchema.Marker}' is malformed; expected '{Expected(expectedCulture)}'."));

            return new LocalizationFileContext(document, marker, null, null, expectedCulture);
        }

        return new LocalizationFileContext(document, marker, parsed, value, expectedCulture);
    }

    // Of two markers at the top level the runtime reads the last, so that is the one checked.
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

    private static string Expected(string? culture)
        => $"{LocalizationSchema.SchemaVersionField}: {LocalizationSchema.CurrentVersion}; {LocalizationSchema.CultureField}: {culture ?? "<culture>"};";
}
