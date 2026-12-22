namespace Forma.Locali.Projects;

/// <summary>A release of Locali, the Forma release it targets, and the version each package of Forma's localization runtime Locali bundles has in that release.</summary>
/// <param name="Locali">The version of Locali's release.</param>
/// <param name="Forma">The version of the Forma release it targets.</param>
/// <param name="Packages">The version of each package Locali bundles in the Forma release, by package id.</param>
public sealed record LocaliRelease(string Locali, string Forma, IReadOnlyDictionary<string, string> Packages)
{
    /// <summary>Whether the release targets a version of a package: the one it lists for the package, or the version of its Forma release, which a build of that release's source stamps on every package.</summary>
    /// <param name="package">The package's id.</param>
    /// <param name="version">The version, build metadata after a <c>+</c> ignored.</param>
    public bool Targets(string package, string version)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(version);

        return LocalizationRuntime.ReadVersion(version) is { } read
            && ((Packages.TryGetValue(package, out var listed) && string.Equals(listed, read, StringComparison.OrdinalIgnoreCase))
                || string.Equals(Forma, read, StringComparison.OrdinalIgnoreCase));
    }
}
