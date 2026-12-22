namespace Forma.Locali.Tests.Projects;

using Forma.Locali.Projects;

public sealed class LocaliReleaseTests
{
    private const string Json = "formaui-net.Framework.Localization.Json";

    private static readonly LocaliRelease Release = new("1.0.0-rc.2", "1.0.0-rc.2", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [Json] = "1.0.0-rc.1" });

    [Fact]
    public void Should_target_the_version_it_lists_for_a_package()
    {
        // Act
        var targets = Release.Targets(Json, "1.0.0-rc.1");

        // Assert
        Assert.True(targets);
    }

    [Fact]
    public void Should_target_the_version_of_its_Forma_release_which_that_releases_source_stamps_on_a_package()
    {
        // Act
        var targets = Release.Targets(Json, "1.0.0-rc.2");

        // Assert
        Assert.True(targets);
    }

    [Fact]
    public void Should_target_a_version_whatever_build_metadata_follows_it()
    {
        // Act
        var targets = Release.Targets(Json, "1.0.0-rc.1+0123abcd");

        // Assert
        Assert.True(targets);
    }

    [Fact]
    public void Should_target_a_package_whatever_case_its_id_is_written_in()
    {
        // Act
        var targets = Release.Targets(Json.ToUpperInvariant(), "1.0.0-rc.1");

        // Assert
        Assert.True(targets);
    }

    [Theory]
    [InlineData("1.0.0-rc.3")]
    [InlineData("1.0.0-rc.1.1")]
    [InlineData("")]
    public void Should_not_target_another_version(string version)
    {
        // Act
        var targets = Release.Targets(Json, version);

        // Assert
        Assert.False(targets);
    }

    [Fact]
    public void Should_target_only_its_Forma_releases_version_of_a_package_it_lists_no_version_for()
    {
        // Act
        var targets = (Release.Targets("formaui-net.Framework.Culture", "1.0.0-rc.2"), Release.Targets("formaui-net.Framework.Culture", "1.0.0-rc.1"));

        // Assert
        Assert.Equal((true, false), targets);
    }
}
