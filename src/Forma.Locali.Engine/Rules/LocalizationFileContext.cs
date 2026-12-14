namespace Forma.Locali.Rules;

using Forma.Framework.Localization.Files;
using Forma.Framework.Localization.Parser.Syntax;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>What a file rule reads, and what it reports through.</summary>
/// <param name="document">The file being checked.</param>
/// <param name="marker">The metadata entry, already found.</param>
/// <param name="metadata">The metadata fields, already parsed, or null where the entry does not parse.</param>
/// <param name="metadataText">The metadata entry's text, which the parsed spans point into, or null where the entry does not parse.</param>
public sealed class LocalizationFileContext(
    LocalizationDocument document,
    LocalizationEntry marker,
    LocaleFieldResult? metadata,
    string? metadataText)
{
    private readonly List<LintingDiagnostic> _reported = [];

    /// <summary>The file being checked.</summary>
    public LocalizationDocument Document { get; } = document ?? throw new ArgumentNullException(nameof(document));

    /// <summary>The metadata entry every rule reports against.</summary>
    public LocalizationEntry Marker { get; } = marker;

    /// <summary>The metadata fields, parsed once for every rule, or null where the entry does not parse.</summary>
    public LocaleFieldResult? Metadata { get; } = metadata;

    /// <summary>The metadata entry's text, which the parsed spans point into, or null where the entry does not parse.</summary>
    public string? MetadataText { get; } = metadata is not null && metadataText is null ? throw new ArgumentNullException(nameof(metadataText)) : metadataText;

    /// <summary>Everything the rules reported.</summary>
    public IReadOnlyList<LintingDiagnostic> Reported
        => _reported;

    /// <summary>Whether the metadata declares a schema version, three numbers, of a major this build does not define.</summary>
    /// <exception cref="InvalidOperationException">The metadata entry does not parse.</exception>
    public bool DeclaresAnotherSchemaMajor
        => ReadSchemaVersion() is { } schema && schema.Major != LocalizationSchema.SupportedMajor;

    /// <summary>The schema version the metadata declares, or null where it declares none or one that is not three numbers.</summary>
    /// <exception cref="InvalidOperationException">The metadata entry does not parse.</exception>
    public Version? ReadSchemaVersion()
        => Field(LocalizationSchema.SchemaVersionField) is { } written && Version.TryParse(written, out var schema) && schema.Build >= 0 && schema.Revision < 0
            ? schema
            : null;

    /// <summary>The value a metadata field carries, or null when it declares none.</summary>
    /// <param name="name">The field to read.</param>
    /// <exception cref="InvalidOperationException">The metadata entry does not parse.</exception>
    public string? Field(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        var (metadata, text) = ReadMetadata();

        foreach (var field in metadata.Fields)
        {
            if (field.NameSpan.Slice(text).SequenceEqual(name))
            {
                return field.ValueSpan.Slice(text).ToString();
            }
        }

        return null;
    }

    /// <summary>The name of every field the metadata declares, in the order it declares them.</summary>
    /// <exception cref="InvalidOperationException">The metadata entry does not parse.</exception>
    public IReadOnlyList<string> FieldNames()
    {
        var (metadata, text) = ReadMetadata();

        return [.. metadata.Fields.Select(field => field.NameSpan.Slice(text).ToString())];
    }

    /// <summary>Reports against the metadata entry.</summary>
    /// <param name="code">The rule reporting.</param>
    /// <param name="message">What is wrong, in a sentence.</param>
    public void Report(LintingCode code, string message)
        => Report(code, Marker.ValuePosition, message);

    /// <summary>Reports against a place in the file.</summary>
    /// <param name="code">The rule reporting.</param>
    /// <param name="position">Where in the file the diagnostic belongs.</param>
    /// <param name="message">What is wrong, in a sentence.</param>
    public void Report(LintingCode code, LocaleFilePosition position, string message)
    {
        ArgumentNullException.ThrowIfNull(code);

        _reported.Add(Document.Diagnose(position, code, message, code.DefaultSeverity));
    }

    /// <summary>Reports against a place in the file, overriding the rule's usual severity.</summary>
    /// <param name="code">The rule reporting.</param>
    /// <param name="position">Where in the file the diagnostic belongs.</param>
    /// <param name="message">What is wrong, in a sentence.</param>
    /// <param name="severity">How much this particular finding matters.</param>
    public void Report(LintingCode code, LocaleFilePosition position, string message, LintingSeverity severity)
    {
        ArgumentNullException.ThrowIfNull(code);

        _reported.Add(Document.Diagnose(position, code, message, severity));
    }

    /// <summary>Reports, against a place in the file, a construct the runtime Locali targets does not define, which a runtime of another version may.</summary>
    /// <param name="code">The rule reporting.</param>
    /// <param name="position">Where in the file the construct sits.</param>
    /// <param name="message">What is wrong, in a sentence.</param>
    public void ReportUnrecognized(LintingCode code, LocaleFilePosition position, string message)
    {
        ArgumentNullException.ThrowIfNull(code);

        ReportUnrecognized(code, position, message, code.DefaultSeverity);
    }

    /// <summary>Reports, against a place in the file, a construct the runtime Locali targets does not define, overriding the rule's usual severity.</summary>
    /// <param name="code">The rule reporting.</param>
    /// <param name="position">Where in the file the construct sits.</param>
    /// <param name="message">What is wrong, in a sentence.</param>
    /// <param name="severity">How much this particular finding matters.</param>
    public void ReportUnrecognized(LintingCode code, LocaleFilePosition position, string message, LintingSeverity severity)
    {
        ArgumentNullException.ThrowIfNull(code);

        _reported.Add(Document.Diagnose(position, code, message, severity) with { IsUnrecognized = true });
    }

    private (LocaleFieldResult Metadata, string Text) ReadMetadata()
        => Metadata is { } metadata && MetadataText is { } text
            ? (metadata, text)
            : throw new InvalidOperationException("The metadata entry does not parse, so only a rule that does not read its fields runs on the file.");
}
