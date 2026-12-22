namespace Forma.Locali.Tests.Support.Projects;

using System.Text;
using System.Text.Json;

using Forma.Locali.Projects;

/// <summary>Builds records of Locali's releases, read as the engine reads the one it carries.</summary>
public static class LocaliReleasesTestFactory
{
    /// <summary>Reads a record written as JSON.</summary>
    /// <param name="record">The record.</param>
    public static LocaliReleases Read(string record)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(record));

        return LocaliReleases.Read(stream);
    }

    /// <summary>A record listing the releases given, oldest first.</summary>
    /// <param name="releases">The releases.</param>
    public static LocaliReleases Of(params LocaliRelease[] releases)
        => Read(JsonSerializer.Serialize(new { releases = releases.Select(release => new { locali = release.Locali, forma = release.Forma, packages = release.Packages }) }));

    /// <summary>A release targeting a Forma release in which every package Locali bundles is at the Forma release's version, except those given.</summary>
    /// <param name="locali">The version of Locali's release.</param>
    /// <param name="forma">The version of the Forma release it targets.</param>
    /// <param name="packages">The packages at another version than the Forma release's, by package id.</param>
    public static LocaliRelease Release(string locali, string forma, IReadOnlyDictionary<string, string>? packages = null)
        => new(
            locali,
            forma,
            LocalizationRuntime.Packages.ToDictionary(package => package.Id, package => packages?.GetValueOrDefault(package.Id) ?? forma, StringComparer.OrdinalIgnoreCase));
}
