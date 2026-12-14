namespace Forma.Locali.Reporting;

using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

/// <summary>Writes every diagnostic, then how many there were.</summary>
/// <param name="writer">Where the lines go.</param>
/// <param name="verbose">Whether each inconclusive finding and each unchecked lookup is listed, rather than counted.</param>
public sealed class ConsoleDiagnosticReporter(TextWriter writer, bool verbose = false) : IDiagnosticReporter
{
    private readonly TextWriter _writer = writer ?? throw new ArgumentNullException(nameof(writer));

    /// <inheritdoc />
    public async ValueTask ReportAsync(LintingResult result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);

        foreach (var diagnostic in result.Diagnostics)
        {
            await WriteAsync(diagnostic.ToString(), cancellationToken).ConfigureAwait(false);
        }

        // An inconclusive finding and an unchecked lookup are no diagnostic, so each is listed only when asked for, in the same navigable shape.
        var inconclusiveFindings = result.InconclusiveFindings;
        if (verbose)
        {
            foreach (var finding in inconclusiveFindings)
            {
                await WriteAsync($"{finding.Path}({finding.Line},{finding.Column}): inconclusive {finding.Code.Id}: {finding.Message}", cancellationToken).ConfigureAwait(false);
            }

            foreach (var lookup in result.Coverage.UncheckedLookups)
            {
                await WriteAsync($"{lookup.Path}({lookup.Line},{lookup.Column}): unchecked lookup: {lookup.Explanation}", cancellationToken).ConfigureAwait(false);
            }
        }

        var summary = result.Diagnostics.Count == 0
            ? $"Linted {result.FileCount} file(s); no diagnostics."
            : $"Linted {result.FileCount} file(s); {result.Diagnostics.Count} diagnostic(s).";

        await WriteAsync(summary, cancellationToken).ConfigureAwait(false);

        // A lookup the run could not check is no diagnostic, so the summary counts them and says where each is listed.
        if (result.Coverage is { Unchecked: > 0 } coverage)
        {
            var where = verbose ? "each is listed above with why" : "pass --verbose or --report to list each and why";
            await WriteAsync($"{coverage.Unchecked} of {coverage.Lookups} lookup(s) went unchecked; {where}.", cancellationToken).ConfigureAwait(false);
        }

        if (result.ReferencesReadFromBuiltAssembly.Count > 0)
        {
            await WriteAsync($"{result.ReferencesReadFromBuiltAssembly.Count} referenced project(s) were read from the assembly their build wrote, their reference assembly missing; pass --report to list each.", cancellationToken).ConfigureAwait(false);
        }

        if (result.ReferencesCompiledFromSource.Count > 0)
        {
            await WriteAsync($"{result.ReferencesCompiledFromSource.Count} referenced project(s) were compiled from source, no assembly of their build on disk; pass --report to list each.", cancellationToken).ConfigureAwait(false);
        }

        // A project on another version of the runtime is no diagnostic, so the summary says so once for each version.
        foreach (var version in result.RuntimeCompatibility.Where(compatibility => compatibility.Analysis == RuntimeAnalysis.Partial).GroupBy(compatibility => compatibility.Version))
        {
            await WriteAsync(DescribeVersion(version.Key, version.Count(), version.First().LocaliRelease), cancellationToken).ConfigureAwait(false);
        }

        var unverified = result.RuntimeCompatibility.Count(compatibility => compatibility is { Status: RuntimeCompatibilityStatus.Unverified, Analysis: RuntimeAnalysis.Full });
        if (unverified > 0)
        {
            await WriteAsync($"{unverified} project(s) compile against a build of Forma's localization runtime Locali cannot hold to the {LocalizationRuntime.Version} it targets; pass --report to list each.", cancellationToken).ConfigureAwait(false);
        }

        if (inconclusiveFindings.Count > 0)
        {
            var where = verbose ? "each is listed above" : "pass --verbose or --report to list each";
            await WriteAsync($"{inconclusiveFindings.Count} finding(s) were inconclusive, since they rest on what Locali's runtime does not define in a project on another version; {where}.", cancellationToken).ConfigureAwait(false);
        }

        if (result.Suppressed.Count == 0)
        {
            return;
        }

        await _writer.WriteLineAsync(ReadOnlyMemory<char>.Empty, cancellationToken).ConfigureAwait(false);
        await WriteAsync($"{result.SuppressedCount} diagnostic(s) not shown:", cancellationToken).ConfigureAwait(false);

        foreach (var family in result.Suppressed.GroupBy(Family))
        {
            var codes = string.Join(", ", family.Select(rule => $"{rule.Code.Id} ({rule.Count})"));

            await WriteAsync($"  - {codes}", cancellationToken).ConfigureAwait(false);
        }

        // Raising the severity only ever reveals a warning; an ignored diagnostic needs the linting configuration read instead.
        var hint = result.IgnoredCount == 0
            ? "Pass --severity warning to read them."
            : result.IgnoredCount == result.SuppressedCount
                ? "The linting configuration accounts for all of them."
                : "Pass --severity warning to read the rest; the linting configuration accounts for the others.";

        await WriteAsync(hint, cancellationToken).ConfigureAwait(false);
    }

    // The linting configuration reports under 100, a file rule in the 100s, and a callsite rule in the
    // 200s, so the range gives the brief its lines.
    private static string Family(SuppressedRule rule)
        => rule.Code.Id[..^2];

    private static string DescribeVersion(string? version, int projects, string? release)
    {
        const string Consequence = "so a finding resting on what Locali's runtime does not define there is inconclusive";

        if (version is null)
        {
            return $"{projects} project(s) take a build of Forma's localization runtime whose version cannot be read, {Consequence}.";
        }

        var remedy = release is null ? string.Empty : $"; Locali {release} targets {version}";

        return $"{projects} project(s) take {version} of Forma's localization runtime while Locali targets {LocalizationRuntime.Version}, {Consequence}{remedy}.";
    }

    private ValueTask WriteAsync(string line, CancellationToken cancellationToken)
        => new(_writer.WriteLineAsync(line.AsMemory(), cancellationToken));
}
