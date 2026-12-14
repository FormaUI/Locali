namespace Forma.Locali.Projects;

using System.Text.Json;

/// <summary>The releases of Locali a record lists, each with the version of the runtime's localization core it was built against.</summary>
public sealed class LocaliReleases
{
    /// <summary>The name the engine's assembly carries the record of earlier releases under.</summary>
    public const string ResourceName = "forma-targets.json";

    private readonly IReadOnlyList<(string Locali, string Forma)> _releases;

    private LocaliReleases(IReadOnlyList<(string Locali, string Forma)> releases)
    {
        _releases = releases;
    }

    /// <summary>The releases the engine's assembly records.</summary>
    public static LocaliReleases ReadShipped()
    {
        using var record = typeof(LocaliReleases).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The engine carries no '{ResourceName}', so it cannot say which release of Locali targets which runtime.");

        return Read(record);
    }

    /// <summary>Reads the releases a record lists, oldest first, as <c>{ "releases": [{ "locali": "…", "forma": "…" }] }</c>.</summary>
    /// <param name="record">The record, as JSON.</param>
    public static LocaliReleases Read(Stream record)
    {
        ArgumentNullException.ThrowIfNull(record);

        using var document = JsonDocument.Parse(record);
        if (!document.RootElement.TryGetProperty("releases", out var releases) || releases.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException($"'{ResourceName}' lists no 'releases'.");
        }

        return new([.. releases.EnumerateArray().Select((release, index) => (ReadVersion(release, "locali", index), ReadVersion(release, "forma", index)))]);
    }

    /// <summary>The latest release that targets a version of the core, or null where none listed does.</summary>
    /// <param name="version">The version of the core.</param>
    public string? FindTargeting(string version)
    {
        ArgumentNullException.ThrowIfNull(version);

        var read = LocalizationRuntime.ReadVersion(version);

        return _releases
            .Where(release => string.Equals(release.Forma, read, StringComparison.OrdinalIgnoreCase))
            .Select(release => release.Locali)
            .LastOrDefault();
    }

    private static string ReadVersion(JsonElement release, string name, int index)
        => release.ValueKind == JsonValueKind.Object
            && release.TryGetProperty(name, out var value)
            && LocalizationRuntime.ReadVersion(value.ValueKind == JsonValueKind.String ? value.GetString() : null) is { } version
                ? version
                : throw new InvalidDataException($"Release {index} of '{ResourceName}' names no '{name}' version.");
}
