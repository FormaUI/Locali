namespace Forma.Locali.Reporting;

using System.Text.Json;

using Forma.Locali.Diagnostics;

/// <summary>The runtime's localization core one project compiles against, as the JSON report carries it.</summary>
/// <param name="Project">The project, by path.</param>
/// <param name="Source">How the project reaches the core: <c>package</c>, <c>project</c> or <c>assembly</c>.</param>
/// <param name="Version">The version the project resolves, or null where none can be read.</param>
/// <param name="Status">How the core stands to the one Locali targets: <c>matched</c>, <c>mismatched</c> or <c>unverified</c>.</param>
/// <param name="Analysis">How far the run analysed the project: <c>full</c> where it takes the version Locali targets, <c>partial</c> otherwise.</param>
/// <param name="LocaliRelease">The latest release of Locali that targets the project's version, where it is another and a release Locali records targets it, or null.</param>
/// <param name="Inconclusive">Each finding the run holds inconclusive in the project, since it rests on what the runtime Locali targets does not define.</param>
public sealed record RuntimeCompatibilityEntry(
    string Project,
    string Source,
    string? Version,
    string Status,
    string Analysis,
    string? LocaliRelease,
    IReadOnlyList<LintReportEntry> Inconclusive)
{
    /// <summary>Reads an entry off what the run found for a project.</summary>
    /// <param name="compatibility">What the run found.</param>
    /// <param name="inconclusiveFindings">Each finding the run holds inconclusive in the project.</param>
    public static RuntimeCompatibilityEntry From(RuntimeCompatibility compatibility, IEnumerable<LintingDiagnostic> inconclusiveFindings)
    {
        ArgumentNullException.ThrowIfNull(compatibility);
        ArgumentNullException.ThrowIfNull(inconclusiveFindings);

        return new RuntimeCompatibilityEntry(
            compatibility.Project,
            JsonNamingPolicy.CamelCase.ConvertName(compatibility.Source.ToString()),
            compatibility.Version,
            JsonNamingPolicy.CamelCase.ConvertName(compatibility.Status.ToString()),
            JsonNamingPolicy.CamelCase.ConvertName(compatibility.Analysis.ToString()),
            compatibility.LocaliRelease,
            [.. inconclusiveFindings.Select(LintReportEntry.From)]);
    }
}
