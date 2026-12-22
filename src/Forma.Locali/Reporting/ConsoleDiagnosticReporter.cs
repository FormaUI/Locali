namespace Forma.Locali.Reporting;

using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

/// <summary>Writes every diagnostic and obsolete notice, then how many diagnostics there were, and counts what the run could not hold to a diagnostic.</summary>
/// <param name="writer">Where the lines go.</param>
/// <param name="verbose">Whether each item a count after the summary stands for is listed before the summary.</param>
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

        // An obsolete notice asks its host to delete a line, so each is written, though none is a diagnostic.
        foreach (var notice in result.Obsolete)
        {
            await WriteAsync($"{notice.Path}({notice.Line},{notice.Column}): obsolete: {notice.Message}", cancellationToken).ConfigureAwait(false);
        }

        var uncheckedLookups = result.Coverage.UncheckedLookups;
        // Each package a project takes at another version than Locali targets, or at one that can't be read, is said once for each version.
        var differences = result.RuntimeCompatibility
            .Where(compatibility => compatibility.Analysis == RuntimeAnalysis.Partial)
            .SelectMany(compatibility => compatibility.Packages.Where(package => !package.IsTargeted).Select(package => (Compatibility: compatibility, Package: package)))
            .GroupBy(difference => (difference.Package.Package, difference.Package.Version))
            .ToArray();
        RuntimeCompatibility[] unverified = [.. result.RuntimeCompatibility.Where(compatibility => compatibility is { Status: RuntimeCompatibilityStatus.Unverified, Analysis: RuntimeAnalysis.Full })];
        InconclusiveFinding[] inconclusive =
        [
            .. result.Inconclusive
                .DistinctBy(finding => (finding.Reason, finding.Diagnostic))
                .OrderBy(finding => finding.Reason)
                .ThenBy(finding => finding.Diagnostic.Path, StringComparer.Ordinal)
                .ThenBy(finding => finding.Diagnostic.Line)
                .ThenBy(finding => finding.Diagnostic.Column),
        ];
        FormatReport[] notices = [.. result.Formats.Where(report => report.IsNotice).DistinctBy(report => (report.Project, report.Extension))];
        UnreadFile[] unreadFiles = [.. result.Formats.SelectMany(report => report.UnreadFiles).DistinctBy(file => file.Path, StringComparer.OrdinalIgnoreCase).OrderBy(file => file.Path, StringComparer.Ordinal)];

        // What the summary counts is no diagnostic, so each item is listed only when asked for, in the order the summary counts them.
        if (verbose)
        {
            foreach (var lookup in uncheckedLookups)
            {
                await WriteAsync($"{lookup.Path}({lookup.Line},{lookup.Column}): unchecked lookup: {lookup.Explanation}", cancellationToken).ConfigureAwait(false);
            }

            foreach (var project in result.ReferencesReadFromBuiltAssembly)
            {
                await WriteAsync($"{project}: read from the assembly its build wrote, its reference assembly missing.", cancellationToken).ConfigureAwait(false);
            }

            foreach (var project in result.ReferencesCompiledFromSource)
            {
                await WriteAsync($"{project}: compiled from source, no assembly of its build on disk.", cancellationToken).ConfigureAwait(false);
            }

            foreach (var project in result.ProjectsWithUnreadCode)
            {
                await WriteAsync($"{project}: its code went unread, so none of its lookups was found or checked.", cancellationToken).ConfigureAwait(false);
            }

            foreach (var error in result.LoadingBuildErrors)
            {
                await WriteAsync($"{error.Project}: the build loading it reported '{error.Error}', so the run read it only as far as its build got.", cancellationToken).ConfigureAwait(false);
            }

            foreach (var (compatibility, package) in differences.SelectMany(difference => difference))
            {
                await WriteAsync($"{compatibility.Project}: {DescribeProjectVersion(package.Package, package.Version)}.", cancellationToken).ConfigureAwait(false);
            }

            foreach (var project in unverified)
            {
                await WriteAsync($"{project.Project}: compiles against a build of Forma's localization runtime Locali cannot hold to the release it targets, Forma's {LocalizationRuntime.Version}.", cancellationToken).ConfigureAwait(false);
            }

            foreach (var (_, finding) in inconclusive)
            {
                await WriteAsync($"{finding.Path}({finding.Line},{finding.Column}): inconclusive {finding.Code.Id}: {finding.Message}", cancellationToken).ConfigureAwait(false);
            }

            foreach (var notice in notices)
            {
                await WriteAsync(notice.Extension is { } extension ? $"{notice.Project}: reads its '{extension}' files through a format the run can't use, since {notice.Problem}." : $"{notice.Project}: reads its locale files through formats the run can't tell, since {notice.Problem}.", cancellationToken).ConfigureAwait(false);
            }

            foreach (var file in unreadFiles)
            {
                await WriteAsync($"{file.Path}: unread, since {file.Reason}.", cancellationToken).ConfigureAwait(false);
            }
        }

        var summary = result.Diagnostics.Count == 0
            ? $"Linted {result.FileCount} file(s); no diagnostics."
            : $"Linted {result.FileCount} file(s); {result.Diagnostics.Count} diagnostic(s).";

        await WriteAsync(summary, cancellationToken).ConfigureAwait(false);

        var where = verbose ? "each is listed above" : "pass --verbose or --report to list each";
        var whereWithWhy = verbose ? "each is listed above with why" : "pass --verbose or --report to list each and why";

        if (result.Coverage is { Unchecked: > 0 } coverage)
        {
            await WriteAsync($"{coverage.Unchecked} of {coverage.Lookups} lookup(s) went unchecked; {whereWithWhy}.", cancellationToken).ConfigureAwait(false);
        }

        if (result.ReferencesReadFromBuiltAssembly.Count > 0)
        {
            await WriteAsync($"{result.ReferencesReadFromBuiltAssembly.Count} referenced project(s) were read from the assembly their build wrote, their reference assembly missing; {where}.", cancellationToken).ConfigureAwait(false);
        }

        if (result.ReferencesCompiledFromSource.Count > 0)
        {
            await WriteAsync($"{result.ReferencesCompiledFromSource.Count} referenced project(s) were compiled from source, no assembly of their build on disk; {where}.", cancellationToken).ConfigureAwait(false);
        }

        if (result.ProjectsWithUnreadCode.Count > 0)
        {
            await WriteAsync($"The code of {result.ProjectsWithUnreadCode.Count} project(s) went unread, so none of their lookups was found or checked; {where}.", cancellationToken).ConfigureAwait(false);
        }

        if (result.LoadingBuildErrors.Count > 0)
        {
            await WriteAsync($"The build loading {result.LoadingBuildErrors.Count} project(s) reported an error or left out a reference, so the run read each only as far as its build got; {whereWithWhy}.", cancellationToken).ConfigureAwait(false);
        }

        foreach (var difference in differences)
        {
            var release = difference.Select(project => project.Compatibility.LocaliRelease).Distinct().ToArray() is [{ } shared] ? shared : null;

            await WriteAsync(DescribeVersion(difference.Key.Package, difference.Key.Version, difference.Count(), release), cancellationToken).ConfigureAwait(false);
        }

        if (unverified.Length > 0)
        {
            await WriteAsync($"{unverified.Length} project(s) compile against a build of Forma's localization runtime Locali cannot hold to the release it targets, Forma's {LocalizationRuntime.Version}; {where}.", cancellationToken).ConfigureAwait(false);
        }

        if (CountInconclusive(result, InconclusiveReason.UndefinedByRuntime) is > 0 and var undefinedCount)
        {
            await WriteAsync($"{undefinedCount} finding(s) were inconclusive, since they rest on what Locali's runtime does not define in a project on another version; {where}.", cancellationToken).ConfigureAwait(false);
        }

        if (CountInconclusive(result, InconclusiveReason.UnreadFiles) is > 0 and var unreadCount)
        {
            await WriteAsync($"{unreadCount} finding(s) were inconclusive, since a locale file the run left unread may supply what they find missing; {where}.", cancellationToken).ConfigureAwait(false);
        }

        // A format the run can't use with no diagnostic saying so is a notice, and so is each file a format leaves unread, whatever says so.
        if (notices.Length > 0)
        {
            await WriteAsync($"{notices.DistinctBy(notice => notice.Project, StringComparer.OrdinalIgnoreCase).Count()} project(s) read locale files through formats the run can't use or tell, which no diagnostic reports; {whereWithWhy}.", cancellationToken).ConfigureAwait(false);
        }

        if (unreadFiles.Length > 0)
        {
            await WriteAsync($"{unreadFiles.Length} locale file(s) went unread; {whereWithWhy}.", cancellationToken).ConfigureAwait(false);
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

    // A finding is counted once for each reason, however many projects hold it inconclusive.
    private static int CountInconclusive(LintingResult result, InconclusiveReason reason)
        => result.Inconclusive.Where(finding => finding.Reason == reason).Select(finding => finding.Diagnostic).Distinct().Count();

    // The linting configuration reports under 100, a file rule in the 100s, and a callsite rule in the
    // 200s, so the range gives the brief its lines.
    private static string Family(SuppressedRule rule)
        => rule.Code.Id[..^2];

    private static string DescribeProjectVersion(string package, string? version)
        => version is null
            ? $"takes a build of {package} whose version cannot be read"
            : $"takes {version} of {package} while Locali targets {LocalizationRuntime.TargetVersionOf(package)} of it";

    private static string DescribeVersion(string package, string? version, int projects, string? release)
    {
        const string Consequence = "so a finding resting on what Locali's runtime does not define there is inconclusive";

        if (version is null)
        {
            return $"{projects} project(s) take a build of {package} whose version cannot be read, {Consequence}.";
        }

        var remedy = release is null ? string.Empty : $"; Locali {release} targets the versions they take";

        return $"{projects} project(s) take {version} of {package} while Locali targets {LocalizationRuntime.TargetVersionOf(package)} of it, {Consequence}{remedy}.";
    }

    private ValueTask WriteAsync(string line, CancellationToken cancellationToken)
        => new(_writer.WriteLineAsync(line.AsMemory(), cancellationToken));
}
