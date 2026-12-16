namespace Forma.Locali.Linting;

using System.Text;

using Forma.Framework.Localization.Files;
using Forma.Locali.Cli;
using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Formats;

/// <summary>Inspects a file and runs the schema rules over it, or holds a <c>.locale.json</c> among the files to the runtime's own rule.</summary>
/// <param name="schema">Runs the rules over the inspected file.</param>
/// <param name="localeFormat">Inspects the file through the runtime's own parser.</param>
public sealed class LocalizationFileLinter(ISchemaLinter schema, ILocaleFormat localeFormat) : ILocalizationFileLinter
{
    private static readonly byte[] MarkerUtf8 = Encoding.UTF8.GetBytes(LocalizationSchema.Marker);

    private readonly ISchemaLinter _schema = schema ?? throw new ArgumentNullException(nameof(schema));
    private readonly ILocaleFormat _localeFormat = localeFormat ?? throw new ArgumentNullException(nameof(localeFormat));

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<LintingDiagnostic>> LintAsync(string filePath, CancellationToken cancellationToken = default)
        => LintAsync(filePath, _localeFormat, cancellationToken);

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<LintingDiagnostic>> LintAsync(string filePath, ILocaleFormat format, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(filePath);
        ArgumentNullException.ThrowIfNull(format);

        byte[] content;
        try
        {
            content = await File.ReadAllBytesAsync(filePath, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException exception)
        {
            return [Unreadable(filePath, exception.Message)];
        }
        catch (UnauthorizedAccessException exception)
        {
            return [Unreadable(filePath, exception.Message)];
        }

        if (Path.GetFileName(filePath).Equals(LocaleConfig.FileName, StringComparison.OrdinalIgnoreCase))
        {
            return LintConfig(filePath, content);
        }

        var extension = format.RuntimeFormat.Extension;
        var projectPath = LintingTargetResolver.ProjectOf(filePath);
        var localesDir = projectPath is null ? LocaleConfig.DefaultLocalesDir : RuntimeConfigFile.ReadLocalesDir(projectPath);
        var fileName = LocalizationFileName.ReadInProject(filePath, projectPath, extension, localesDir);

        // Without the marker, a file claims to be a locale file by sitting in a folder of locale files, or by a file name ending in a culture.
        var isNamedAsLocaleFile = fileName is { IsInLocalesDir: true } || LocalizationFileName.Read(Path.GetFileName(filePath), extension, LocaleConfig.DefaultLocalesDir) is not null;

        LocalizationDocument document;
        try
        {
            document = format.Inspect(filePath, content, fileName?.Culture);
        }
        catch (LocaleBackendException exception)
        {
            // A file claiming to be no locale file is none the runtime reads, whatever the format does inspecting it.
            return (isNamedAsLocaleFile || HasMarker(content)) && exception.Format.Diagnose(filePath, exception.Problem) is { } diagnostic ? [diagnostic] : [];
        }

        // A file whose members the format read carries the marker at its top level; one it read none of, anywhere in its text.
        var carriesMarker = document.Inspection is { IsComplete: true, Members.Count: > 0 }
            ? document.Entries.Any(static entry => entry.IsTopLevel && entry.Name == LocalizationSchema.Marker)
            : HasMarker(content);

        return carriesMarker || isNamedAsLocaleFile ? _schema.Lint(document) : [];
    }

    // The runtime refuses a config file it cannot read and passes over a key it does not know; both are reported here.
    private static IReadOnlyList<LintingDiagnostic> LintConfig(string filePath, byte[] content)
    {
        if (!RuntimeConfigFile.TryRead(filePath, content, out var config, out var error))
        {
            return [new LintingDiagnostic(filePath, 1, 1, LintingCodes.MalformedLocaleConfig.DefaultSeverity, LintingCodes.MalformedLocaleConfig, $"The file is not readable JSON: {error}.")];
        }

        return
        [
            .. config!.MalformedValues.Select(malformedValue => config.Diagnose(malformedValue.Offset, LintingCodes.MalformedLocaleConfig, malformedValue.Reason) with
            {
                IsUnrecognized = malformedValue.IsUnrecognized,
            }),
        ];
    }

    private static bool HasMarker(byte[] content)
        => content.AsSpan().IndexOf(MarkerUtf8) >= 0;

    private static LintingDiagnostic Unreadable(string filePath, string message)
        => new(filePath, 1, 1, LintingCodes.InvalidJson.DefaultSeverity, LintingCodes.InvalidJson, message);
}
