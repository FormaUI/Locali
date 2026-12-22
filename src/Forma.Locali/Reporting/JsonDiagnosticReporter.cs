namespace Forma.Locali.Reporting;

using System.Text.Json;
using System.Text.Json.Serialization;

using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

/// <summary>Writes the diagnostics as JSON, creating the directory when it does not exist.</summary>
/// <param name="path">The file the report is written to.</param>
public sealed class JsonDiagnosticReporter(string path) : IDiagnosticReporter
{
    private static readonly JsonSerializerOptions ReportOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly string _path = !string.IsNullOrWhiteSpace(path)
        ? path
        : throw new ArgumentException("A report needs somewhere to go.", nameof(path));

    /// <inheritdoc />
    public async ValueTask ReportAsync(LintingResult result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);

        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var report = new LintReport(
            result.FileCount,
            result.Diagnostics.Count,
            result.SuppressedCount,
            result.IgnoredCount,
            result.InconclusiveFindings.Count,
            [.. result.Diagnostics.Select(LintReportEntry.From)],
            result.Obsolete,
            result.Coverage,
            result.ReferencesReadFromBuiltAssembly,
            result.ReferencesCompiledFromSource,
            result.ProjectsWithUnreadCode,
            result.LoadingBuildErrors,
            LocalizationRuntime.Version,
            LocalizationRuntime.Packages.ToDictionary(package => package.Id, package => LocalizationRuntime.TargetVersionOf(package.Id)),
            [
                .. result.RuntimeCompatibility.Select(compatibility => RuntimeCompatibilityEntry.From(
                    compatibility,
                    result.Inconclusive.Where(finding => finding.Reason == InconclusiveReason.UndefinedByRuntime && finding.Project == compatibility.Project).Select(finding => finding.Diagnostic))),
            ],
            [
                .. result.Formats.GroupBy(report => report.Project, StringComparer.OrdinalIgnoreCase).Select(project => ProjectFormatsEntry.From(
                    project.Key,
                    project,
                    result.Inconclusive.Where(finding => finding.Reason == InconclusiveReason.UnreadFiles && finding.Project.Equals(project.Key, StringComparison.OrdinalIgnoreCase)).Select(finding => finding.Diagnostic))),
            ]);

        var stream = File.Create(_path);
        await using (stream.ConfigureAwait(false))
        {
            await JsonSerializer.SerializeAsync(stream, report, ReportOptions, cancellationToken).ConfigureAwait(false);
        }
    }
}
