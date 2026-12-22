namespace Forma.Locali.Reporting;

using System.Text.Json;

using Forma.Locali.Diagnostics;

/// <summary>The runtime's localization core one project compiles against, and the other packages of the runtime Locali bundles it compiles against, as the JSON report carries them.</summary>
/// <param name="Project">The project, by path.</param>
/// <param name="Source">How the project reaches the core: <c>package</c>, <c>project</c> or <c>assembly</c>.</param>
/// <param name="Version">The version of the core the project resolves, or null where none can be read.</param>
/// <param name="Status">How the packages stand to the versions Locali targets: <c>mismatched</c> where any is at another version, <c>unverified</c> where any can't be held to one, <c>matched</c> otherwise.</param>
/// <param name="Analysis">How far the run analysed the project: <c>full</c> where it takes each package at the version Locali targets, <c>partial</c> otherwise.</param>
/// <param name="LocaliRelease">The latest release of Locali that targets each version the project takes, where it takes another and a release Locali records targets them, or null.</param>
/// <param name="Packages">Each package of the runtime Locali bundles that the project compiles against, the core first.</param>
/// <param name="Inconclusive">Each finding the run holds inconclusive in the project, since it rests on what the runtime Locali targets does not define.</param>
public sealed record RuntimeCompatibilityEntry(
    string Project,
    string Source,
    string? Version,
    string Status,
    string Analysis,
    string? LocaliRelease,
    IReadOnlyList<RuntimePackageEntry> Packages,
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
            [.. compatibility.Packages.Select(RuntimePackageEntry.From)],
            [.. inconclusiveFindings.Select(LintReportEntry.From)]);
    }
}
