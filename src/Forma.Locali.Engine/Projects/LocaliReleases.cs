namespace Forma.Locali.Projects;

using System.Text.Json;

/// <summary>The releases of Locali a record lists, each with the Forma release it targets and the version of each package of Forma's localization runtime Locali bundles in it.</summary>
public sealed class LocaliReleases
{
    /// <summary>The name the engine's assembly carries the record of releases under.</summary>
    public const string ResourceName = "forma-targets.json";

    private readonly IReadOnlyList<LocaliRelease> _releases;

    private LocaliReleases(IReadOnlyList<LocaliRelease> releases)
    {
        _releases = releases;
    }

    /// <summary>The last release the record lists, the one the build carrying the record targets.</summary>
    public LocaliRelease Last
        => _releases[^1];

    /// <summary>The releases the engine's assembly records.</summary>
    public static LocaliReleases ReadShipped()
    {
        using var record = typeof(LocaliReleases).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The engine carries no '{ResourceName}', so it cannot say which release of Locali targets which runtime.");

        return Read(record);
    }

    /// <summary>Reads the releases a record lists, oldest first, as <c>{ "releases": [{ "locali": "…", "forma": "…", "packages": { "…": "…" } }] }</c>.</summary>
    /// <param name="record">The record, as JSON.</param>
    public static LocaliReleases Read(Stream record)
    {
        ArgumentNullException.ThrowIfNull(record);

        using var document = JsonDocument.Parse(record);
        if (!document.RootElement.TryGetProperty("releases", out var releases) || releases.ValueKind != JsonValueKind.Array || releases.GetArrayLength() == 0)
        {
            throw new InvalidDataException($"'{ResourceName}' lists no 'releases'.");
        }

        return new([.. releases.EnumerateArray().Select(ReadRelease)]);
    }

    /// <summary>The latest release that targets each package at the version given for it, or null where none listed does.</summary>
    /// <param name="versions">The version of each package, by package id.</param>
    public string? FindTargeting(IReadOnlyDictionary<string, string> versions)
    {
        ArgumentNullException.ThrowIfNull(versions);

        return _releases
            .Where(release => versions.All(package => release.Targets(package.Key, package.Value)))
            .Select(release => release.Locali)
            .LastOrDefault();
    }

    private static LocaliRelease ReadRelease(JsonElement release, int index)
    {
        if (release.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException($"Release {index} of '{ResourceName}' isn't an object.");
        }

        if (!release.TryGetProperty("packages", out var packages) || packages.ValueKind != JsonValueKind.Object || !packages.EnumerateObject().Any())
        {
            throw new InvalidDataException($"Release {index} of '{ResourceName}' lists no 'packages'.");
        }

        var versions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var package in packages.EnumerateObject())
        {
            versions[package.Name] = ReadVersion(package.Value)
                ?? throw new InvalidDataException($"Release {index} of '{ResourceName}' names no version of '{package.Name}'.");
        }

        return new(ReadVersion(release, "locali", index), ReadVersion(release, "forma", index), versions);
    }

    private static string ReadVersion(JsonElement release, string name, int index)
        => release.TryGetProperty(name, out var value) && ReadVersion(value) is { } version
            ? version
            : throw new InvalidDataException($"Release {index} of '{ResourceName}' names no '{name}' version.");

    private static string? ReadVersion(JsonElement value)
        => LocalizationRuntime.ReadVersion(value.ValueKind == JsonValueKind.String ? value.GetString() : null);
}
