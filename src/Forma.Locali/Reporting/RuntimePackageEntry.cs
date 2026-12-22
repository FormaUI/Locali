namespace Forma.Locali.Reporting;

using System.Text.Json;

using Forma.Locali.Diagnostics;

/// <summary>A package of the runtime Locali bundles that one project compiles against, as the JSON report carries it.</summary>
/// <param name="Package">The package's id.</param>
/// <param name="Source">How the project reaches it: <c>package</c>, <c>project</c> or <c>assembly</c>.</param>
/// <param name="Version">The version the project resolves, or null where none can be read.</param>
/// <param name="Status">How it stands to the version Locali targets: <c>matched</c>, <c>mismatched</c> or <c>unverified</c>.</param>
public sealed record RuntimePackageEntry(string Package, string Source, string? Version, string Status)
{
    /// <summary>Reads an entry off what the run found for a package.</summary>
    /// <param name="compatibility">What the run found.</param>
    public static RuntimePackageEntry From(RuntimePackageCompatibility compatibility)
    {
        ArgumentNullException.ThrowIfNull(compatibility);

        return new RuntimePackageEntry(
            compatibility.Package,
            JsonNamingPolicy.CamelCase.ConvertName(compatibility.Source.ToString()),
            compatibility.Version,
            JsonNamingPolicy.CamelCase.ConvertName(compatibility.Status.ToString()));
    }
}
