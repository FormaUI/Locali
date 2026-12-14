namespace Forma.Locali.Tests.Projects;

using System.Text;

using Forma.Locali.Projects;

public sealed class LocaliReleasesTests
{
    private const string Record = """
        {
          "releases": [
            { "locali": "1.0.0-preview.40", "forma": "1.0.0-preview.32" },
            { "locali": "1.0.0-preview.41", "forma": "1.0.0-preview.32" },
            { "locali": "1.0.0-preview.42", "forma": "1.0.0-preview.33" }
          ]
        }
        """;

    [Fact]
    public void Should_find_the_latest_release_targeting_a_version()
    {
        // Arrange
        var releases = Read(Record);

        // Act
        var release = releases.FindTargeting("1.0.0-preview.32");

        // Assert
        Assert.Equal("1.0.0-preview.41", release);
    }

    [Fact]
    public void Should_find_a_release_whatever_build_metadata_the_version_carries()
    {
        // Arrange
        var releases = Read(Record);

        // Act
        var release = releases.FindTargeting("1.0.0-preview.33+6b383d17");

        // Assert
        Assert.Equal("1.0.0-preview.42", release);
    }

    [Fact]
    public void Should_find_no_release_where_none_targets_the_version()
    {
        // Arrange
        var releases = Read(Record);

        // Act
        var release = releases.FindTargeting("1.0.0-preview.31");

        // Assert
        Assert.Null(release);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "releases": {} }""")]
    public void Should_refuse_a_record_listing_no_releases(string record)
    {
        // Act & Assert
        Assert.Throws<InvalidDataException>(() => Read(record));
    }

    [Theory]
    [InlineData("""{ "releases": [{ "locali": "1.0.0" }] }""")]
    [InlineData("""{ "releases": [{ "forma": "1.0.0" }] }""")]
    [InlineData("""{ "releases": [{ "locali": 1, "forma": "1.0.0" }] }""")]
    [InlineData("""{ "releases": [{ "locali": "", "forma": "1.0.0" }] }""")]
    [InlineData("""{ "releases": ["1.0.0"] }""")]
    public void Should_refuse_a_release_naming_no_version(string record)
    {
        // Act & Assert
        Assert.Throws<InvalidDataException>(() => Read(record));
    }

    [Fact]
    public void Should_read_the_record_the_engine_carries()
    {
        // Act
        var releases = LocaliReleases.ReadShipped();

        // Assert
        Assert.NotNull(releases);
    }

    private static LocaliReleases Read(string record)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(record));

        return LocaliReleases.Read(stream);
    }
}
