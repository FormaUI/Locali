namespace Forma.Locali.Tests.Projects;

using Forma.Locali.Projects;

public sealed class SharedFrameworksTests
{
    [Fact]
    public void Should_find_an_assembly_of_a_shared_framework_installed_beside_the_runtime()
    {
        // Arrange — the SDK Locali runs on installs ASP.NET Core's shared framework beside .NET's own.
        var version = Environment.Version.ToString(3);

        // Act
        var path = SharedFrameworks.FindAssembly("Microsoft.AspNetCore.App", version, "Microsoft.Extensions.Caching.Memory.dll");

        // Assert
        Assert.Multiple(
            () => Assert.True(File.Exists(path), path),
            () => Assert.Contains($"{Path.DirectorySeparatorChar}Microsoft.AspNetCore.App{Path.DirectorySeparatorChar}", path, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_find_an_assembly_of_a_shared_framework_in_a_patch_the_reference_rolls_forward_to()
    {
        // Arrange
        var version = new Version(Environment.Version.Major, Environment.Version.Minor, 0).ToString(3);

        // Act
        var path = SharedFrameworks.FindAssembly("Microsoft.AspNetCore.App", version, "Microsoft.Extensions.Caching.Memory.dll");

        // Assert
        Assert.NotNull(path);
    }

    [Fact]
    public void Should_find_no_assembly_of_a_shared_framework_in_a_major_version_none_installed_has()
    {
        // Arrange
        var version = $"{Environment.Version.Major + 1}.0.0";

        // Act
        var path = SharedFrameworks.FindAssembly("Microsoft.AspNetCore.App", version, "Microsoft.Extensions.Caching.Memory.dll");

        // Assert
        Assert.Null(path);
    }

    [Fact]
    public void Should_find_no_assembly_of_a_shared_framework_none_installed_is()
    {
        // Arrange
        var version = Environment.Version.ToString(3);

        // Act
        var path = SharedFrameworks.FindAssembly("Contoso.App", version, "Contoso.Widgets.dll");

        // Assert
        Assert.Null(path);
    }
}
