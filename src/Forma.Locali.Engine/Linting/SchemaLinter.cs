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

        // Metadata that does not parse is reported once, rather than by each rule reading its fields.
        foreach (var checker in _checkers)
        {
            if (context.Metadata is not null || !checker.ReadsMetadata)
            {
                checker.Check(context);
            }
        }

        return [.. diagnostics, .. context.Reported];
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
