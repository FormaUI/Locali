namespace Forma.Locali.Tests.Projects;

using Forma.Locali.Projects;

public sealed class LocaliReleasesTests
{
    private const string Json = "formaui-net.Framework.Localization.Json";

    private static readonly LocaliReleases Record = LocaliReleasesTestFactory.Of(
        LocaliReleasesTestFactory.Release("1.0.0-rc.1", "1.0.0-rc.1"),
        LocaliReleasesTestFactory.Release("1.0.0-rc.2", "1.0.0-rc.2", new Dictionary<string, string> { [LocalizationRuntime.PackageId] = "1.0.0-rc.1", [Json] = "1.0.0-rc.1" }),
        LocaliReleasesTestFactory.Release("1.0.0-rc.3", "1.0.0-rc.3", new Dictionary<string, string> { [LocalizationRuntime.PackageId] = "1.0.0-rc.1" }));

    [Fact]
    public void Should_find_the_latest_release_targeting_each_version()
    {
        // Act — the first two list the core and the JSON format at rc.1.
        var release = Record.FindTargeting(new Dictionary<string, string> { [LocalizationRuntime.PackageId] = "1.0.0-rc.1", [Json] = "1.0.0-rc.1" });

        // Assert
        Assert.Equal("1.0.0-rc.2", release);
    }

    [Fact]
    public void Should_find_a_release_whatever_build_metadata_a_version_carries()
    {
        // Act
        var release = Record.FindTargeting(new Dictionary<string, string> { [Json] = "1.0.0-rc.3+6b383d17" });

        // Assert
        Assert.Equal("1.0.0-rc.3", release);
    }

    [Fact]
    public void Should_find_no_release_where_none_targets_every_version()
    {
        // Act — the core is at rc.1 in every release, and the JSON format at rc.4 in none.
        var release = Record.FindTargeting(new Dictionary<string, string> { [LocalizationRuntime.PackageId] = "1.0.0-rc.1", [Json] = "1.0.0-rc.4" });

        // Assert
        Assert.Null(release);
    }

    [Fact]
    public void Should_take_the_last_release_for_the_one_the_build_targets()
    {
        // Act
        var last = Record.Last;

        // Assert
        Assert.Equal("1.0.0-rc.3", last.Locali);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "releases": {} }""")]
    [InlineData("""{ "releases": [] }""")]
    public void Should_refuse_a_record_listing_no_releases(string record)
    {
        // Act & Assert
        Assert.Throws<InvalidDataException>(() => LocaliReleasesTestFactory.Read(record));
    }

    [Theory]
    [InlineData("""{ "releases": [{ "locali": "1.0.0", "packages": { "p": "1.0.0" } }] }""")]
    [InlineData("""{ "releases": [{ "forma": "1.0.0", "packages": { "p": "1.0.0" } }] }""")]
    [InlineData("""{ "releases": [{ "locali": 1, "forma": "1.0.0", "packages": { "p": "1.0.0" } }] }""")]
    [InlineData("""{ "releases": [{ "locali": "", "forma": "1.0.0", "packages": { "p": "1.0.0" } }] }""")]
    [InlineData("""{ "releases": ["1.0.0"] }""")]
    public void Should_refuse_a_release_naming_no_version(string record)
    {
        // Act & Assert
        Assert.Throws<InvalidDataException>(() => LocaliReleasesTestFactory.Read(record));
    }

    [Theory]
    [InlineData("""{ "releases": [{ "locali": "1.0.0", "forma": "1.0.0" }] }""")]
    [InlineData("""{ "releases": [{ "locali": "1.0.0", "forma": "1.0.0", "packages": {} }] }""")]
    [InlineData("""{ "releases": [{ "locali": "1.0.0", "forma": "1.0.0", "packages": ["p"] }] }""")]
    [InlineData("""{ "releases": [{ "locali": "1.0.0", "forma": "1.0.0", "packages": { "p": "" } }] }""")]
    public void Should_refuse_a_release_listing_no_version_of_its_packages(string record)
    {
        // Act & Assert
        Assert.Throws<InvalidDataException>(() => LocaliReleasesTestFactory.Read(record));
    }

    [Fact]
    public void Should_list_each_package_Locali_bundles_in_the_release_the_record_it_carries_ends_with()
    {
        // Act
        var last = LocaliReleases.ReadShipped().Last;

        // Assert
        Assert.Equal(
            LocalizationRuntime.Packages.Select(package => package.Id).Order(StringComparer.Ordinal),
            last.Packages.Keys.Order(StringComparer.Ordinal));
    }
}
