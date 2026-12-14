namespace Forma.Locali.Tests.Projects;

using Forma.Locali.Projects;

public sealed class LocalizationRuntimeTests
{
    [Fact]
    public void Should_target_the_version_of_the_core_it_compiles_against()
    {
        // Act
        var isTargeted = LocalizationRuntime.IsTargeted(LocalizationRuntime.Version);

        // Assert
        Assert.True(isTargeted);
    }

    [Fact]
    public void Should_target_its_version_whatever_build_metadata_follows_it()
    {
        // Act
        var isTargeted = LocalizationRuntime.IsTargeted($"{LocalizationRuntime.Version}+0123abcd");

        // Assert
        Assert.True(isTargeted);
    }

    [Fact]
    public void Should_not_target_another_version()
    {
        // Act
        var isTargeted = LocalizationRuntime.IsTargeted($"{LocalizationRuntime.Version}.1");

        // Assert
        Assert.False(isTargeted);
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
}
