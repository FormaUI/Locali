namespace Forma.Locali.Reporting;

using System.Text.Json;

using Forma.Locali.Diagnostics;

/// <summary>The runtime's localization core one project compiles against, as the JSON report carries it.</summary>
/// <param name="Project">The project, by path.</param>
/// <param name="Source">How the project reaches the core: <c>package</c>, <c>project</c> or <c>assembly</c>.</param>
/// <param name="Version">The version the project resolves, or null where none can be read.</param>
/// <param name="Status">How the core stands to the one Locali targets: <c>matched</c>, <c>mismatched</c> or <c>unverified</c>.</param>
public sealed record RuntimeCompatibilityEntry(string Project, string Source, string? Version, string Status)
{
    /// <summary>Reads an entry off what the run found for a project.</summary>
    /// <param name="compatibility">What the run found.</param>
    public static RuntimeCompatibilityEntry From(RuntimeCompatibility compatibility)
    {
        ArgumentNullException.ThrowIfNull(compatibility);

        return new RuntimeCompatibilityEntry(
            compatibility.Project,
            JsonNamingPolicy.CamelCase.ConvertName(compatibility.Source.ToString()),
            compatibility.Version,
            JsonNamingPolicy.CamelCase.ConvertName(compatibility.Status.ToString()));
    }
}
