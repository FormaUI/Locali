namespace Forma.Locali.Tests.Projects;

using Forma.Locali.Projects;

public sealed class LocalizationRuntimeTests
{
    [Fact]
    public void Should_target_the_last_release_of_the_record_the_engine_carries()
    {
        // Act
        var target = LocalizationRuntime.Target;

        // Assert
        Assert.Equal(LocaliReleases.ReadShipped().Last.Locali, target.Locali);
    }

    [Fact]
    public void Should_target_each_package_at_the_version_the_release_it_targets_lists()
    {
        // Act
        var isTargeted = LocalizationRuntime.Packages.All(package => LocalizationRuntime.IsTargeted(package.Id, LocalizationRuntime.Target.Packages[package.Id]));

        // Assert
        Assert.True(isTargeted);
    }

    [Fact]
    public void Should_target_the_version_the_source_it_compiles_stamps_on_each_package()
    {
        // Act
        var isTargeted = LocalizationRuntime.Packages.All(package => LocalizationRuntime.IsTargeted(package.Id, LocalizationRuntime.SourceVersion));

        // Assert
        Assert.True(isTargeted);
    }

    [Fact]
    public void Should_not_target_another_version_of_a_package()
    {
        // Act
        var isTargeted = LocalizationRuntime.IsTargeted(LocalizationRuntime.PackageId, $"{LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId)}.1");

        // Assert
        Assert.False(isTargeted);
    }

    [Fact]
    public void Should_name_the_version_it_targets_of_a_package_the_release_lists()
    {
        // Act
        var version = LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId);

        // Assert
        Assert.Equal(LocalizationRuntime.Target.Packages[LocalizationRuntime.PackageId], version);
    }

    [Fact]
    public void Should_name_its_Forma_releases_version_for_a_package_the_release_lists_none_of()
    {
        // Act
        var version = LocalizationRuntime.TargetVersionOf("formaui-net.Framework.Unlisted");

        // Assert
        Assert.Equal(LocalizationRuntime.Version, version);
    }

    [Theory]
    [InlineData("1.0.0-preview.30+6b383d17", "1.0.0-preview.30")]
    [InlineData(" 1.0.0 ", "1.0.0")]
    [InlineData("", null)]
    [InlineData("+6b383d17", null)]
    [InlineData(null, null)]
    public void Should_read_a_version_without_its_build_metadata(string? version, string? expected)
    {
        // Act
        var read = LocalizationRuntime.ReadVersion(version);

        // Assert
        Assert.Equal(expected, read);
    }

    [Theory]
    [InlineData("1.0.0-preview.31", true)]
    [InlineData("1.0.0-preview.9", true)]
    [InlineData("0.9.0", true)]
    [InlineData("1.0.0-preview.32", false)]
    [InlineData("1.0.0-preview.32+6b383d17", false)]
    [InlineData("1.0.0-rc.1", false)]
    [InlineData("1.0.0", false)]
    [InlineData("2.0.0-preview.1", false)]
    public void Should_tell_a_runtime_reading_json_alone_by_its_version(string version, bool expected)
    {
        // Act
        var readsJsonAlone = LocalizationRuntime.ReadsJsonAlone(version);

        // Assert
        Assert.Equal(expected, readsJsonAlone);
    }

    [Theory]
    [InlineData("preview")]
    [InlineData("1.0")]
    [InlineData("1.0.x-preview.31")]
    [InlineData(null)]
    public void Should_leave_whether_a_runtime_reads_json_alone_open_where_its_version_can_not_be_read(string? version)
    {
        // Act
        var readsJsonAlone = LocalizationRuntime.ReadsJsonAlone(version);

        // Assert
        Assert.Null(readsJsonAlone);
    }
}
