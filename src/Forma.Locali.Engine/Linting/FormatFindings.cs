namespace Forma.Locali.Linting;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>The rule each finding of a file's format is reported under, and the words it is reported in.</summary>
/// <remarks>
/// A finding whose identifier no rule names is reported under <see cref="LintingCodes.UnknownFormatFinding"/>, in the
/// format's own words. A finding of the metadata entry's fields is left out where the entry is malformed, which is
/// reported once.
/// </remarks>
internal static class FormatFindings
{
    private const string MalformedMetadataId = "Metadata.Malformed";

    private const string ReservedShapeExplanation = "is shaped like a reserved entry the runtime does not define, so the file does not load; double the '$' to keep it as text.";

    private const string SharedExplanation = "so the file does not load; a shared section holds entries alone.";

    // A null code is a finding a rule of Locali's own reports, as LOC0111 reports a metadata entry written twice.
    private static readonly Dictionary<string, LintingCode?> Codes = new(StringComparer.Ordinal)
    {
        ["Json.Unreadable"] = LintingCodes.InvalidJson,
        ["Json.NotObject"] = LintingCodes.InvalidJson,
        ["Json.TrailingValue"] = LintingCodes.InvalidJson,
        ["Json.SharedNotObject"] = LintingCodes.MalformedShared,
        ["Json.SharedNested"] = LintingCodes.MalformedShared,
        ["Json.ValueNotText"] = LintingCodes.InvalidEntryValue,
        ["Json.ReservedShape"] = LintingCodes.ReservedShapedKey,
        ["Metadata.Missing"] = LintingCodes.MissingMarker,
        [MalformedMetadataId] = LintingCodes.MalformedMetadata,
        ["Metadata.SchemaVersionMissing"] = LintingCodes.MissingRequiredField,
        ["Metadata.SchemaVersionInvalid"] = LintingCodes.SchemaVersionMismatch,
        ["Metadata.SchemaUnsupported"] = LintingCodes.SchemaVersionMismatch,
        ["Metadata.CultureMissing"] = LintingCodes.MissingRequiredField,
        ["Metadata.CultureMismatch"] = LintingCodes.CultureMismatch,
        ["Metadata.Repeated"] = null,
    };

    private static readonly HashSet<string> MetadataFieldIds =
    [
        with(StringComparer.Ordinal),
        "Metadata.SchemaVersionMissing",
        "Metadata.SchemaVersionInvalid",
        "Metadata.SchemaUnsupported",
        "Metadata.CultureMissing",
        "Metadata.CultureMismatch",
    ];

    /// <summary>The diagnostic each finding of a file's format is reported as, in the order the format ranks them.</summary>
    /// <param name="document">The file the format inspected.</param>
    /// <param name="field">Reads a field of the metadata entry, or gives null where the entry declares none or does not parse.</param>
    public static IEnumerable<(LocaleFileFinding Finding, LintingDiagnostic Diagnostic)> Diagnose(LocalizationDocument document, Func<string, string?> field)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(field);

        var findings = document.Inspection.Findings;
        var isMetadataMalformed = findings.Any(static finding => finding.Id == MalformedMetadataId);

        foreach (var finding in findings)
        {
            if (isMetadataMalformed && MetadataFieldIds.Contains(finding.Id))
            {
                continue;
            }

            if (!Codes.TryGetValue(finding.Id, out var code))
            {
                yield return (finding, Unknown(document, finding));

                continue;
            }

            if (code is null)
            {
                continue;
            }

            var diagnostic = document.Diagnose(finding.Span.Start, code, Describe(document, finding, field) ?? finding.Message);

            yield return (finding, finding.Kind is LocaleFileFindingKind.Unrecognized or LocaleFileFindingKind.Unsupported ? diagnostic with { IsUnrecognized = true } : diagnostic);
        }
    }

    private static LintingDiagnostic Unknown(LocalizationDocument document, LocaleFileFinding finding)
    {
        var diagnostic = finding.RefusesFile
            ? document.Diagnose(finding.Span.Start, LintingCodes.UnknownFormatFinding, $"The runtime refuses the file: {finding.Message}", LintingSeverity.Error)
            : document.Diagnose(finding.Span.Start, LintingCodes.UnknownFormatFinding, finding.Message, LintingSeverity.Warning);

        return finding.Kind is LocaleFileFindingKind.Unrecognized or LocaleFileFindingKind.Unsupported ? diagnostic with { IsUnrecognized = true } : diagnostic;
    }

    // Null where the finding is about nothing Locali can name, so the format's own words stand.
    private static string? Describe(LocalizationDocument document, LocaleFileFinding finding, Func<string, string?> field)
        => finding.Id switch
        {
            "Metadata.Missing" => document.FindMember(finding.Span) is { Name: LocalizationSchema.Marker }
                ? $"'{LocalizationSchema.Marker}' is given a value that is not text, so the file cannot be read as a localization file."
                : $"The file carries no '{LocalizationSchema.Marker}' entry, so it cannot be read as a localization file.",
            MalformedMetadataId => $"'{LocalizationSchema.Marker}' is malformed; expected '{LocalizationSchema.SchemaVersionField}: {LocalizationSchema.CurrentVersion}; {LocalizationSchema.CultureField}: {document.Culture ?? "<culture>"};'.",
            "Metadata.SchemaVersionMissing" => $"'{LocalizationSchema.Marker}' does not declare '{LocalizationSchema.SchemaVersionField}'.",
            "Metadata.CultureMissing" => $"'{LocalizationSchema.Marker}' does not declare '{LocalizationSchema.CultureField}'.",
            "Metadata.SchemaVersionInvalid" or "Metadata.SchemaUnsupported" => field(LocalizationSchema.SchemaVersionField) is { } version
                ? $"The file declares schema {version}; this build defines {LocalizationSchema.CurrentVersion}."
                : null,
            "Metadata.CultureMismatch" => field(LocalizationSchema.CultureField) is { } culture && document.Culture is { } expected
                ? $"The file declares '{LocalizationSchema.CultureField}: {culture}' but is named for '{expected}'."
                : null,
            "Json.SharedNotObject" => $"'{LocalizationSchema.SharedKey}' is given a value that is not an object, {SharedExplanation}",
            "Json.SharedNested" => document.FindMember(finding.Span) is { } shared
                ? $"'{LocalizationSchema.SharedKey}' nests '{NestedName(shared)}', {SharedExplanation}"
                : null,
            "Json.ValueNotText" => document.FindMember(finding.Span) is { } member
                ? $"'{member.Name}' is given a value that is neither text nor null, so the file does not load."
                : null,
            "Json.ReservedShape" => document.FindMember(finding.Span) is { } member
                ? member.Kind == LocaleFileValueKind.Section ? $"Section '{member.Name}' {ReservedShapeExplanation}" : $"The key '{member.Name}' {ReservedShapeExplanation}"
                : null,
            _ => null,
        };

    // A shared section names the first section it nests, or the shared section it nests where it nests no other.
    private static string NestedName(LocaleFileMember shared)
        => shared.Name != LocalizationSchema.SharedKey
            ? shared.Name
            : shared.Members.FirstOrDefault(static member => member.Kind == LocaleFileValueKind.Section && member.Name != LocalizationSchema.SharedKey)?.Name
                ?? LocalizationSchema.SharedKey;
}
