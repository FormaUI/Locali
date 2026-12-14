namespace Forma.Locali.Tests.Diagnostics;

using Forma.Locali.Projects;

public sealed class RuntimeCompatibilityTests
{
    private const string Project = "Contoso.App.csproj";

    [Fact]
    public void Should_match_a_package_of_the_version_Locali_targets()
    {
        // Arrange
        var project = Loaded(new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, LocalizationRuntime.Version));

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(new RuntimeCompatibility(Project, LocalizationRuntimeSource.Package, LocalizationRuntime.Version, RuntimeCompatibilityStatus.Matched), compatibility);
    }

    [Fact]
    public void Should_mismatch_a_package_of_another_version()
    {
        // Arrange
        var project = Loaded(new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "0.0.1"));

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(RuntimeCompatibilityStatus.Mismatched, compatibility?.Status);
    }

    [Theory]
    [InlineData(LocalizationRuntimeSource.Project)]
    [InlineData(LocalizationRuntimeSource.Assembly)]
    public void Should_leave_a_core_taken_from_its_source_or_as_an_assembly_unverified_whatever_its_version(LocalizationRuntimeSource source)
    {
        // Arrange
        var project = Loaded(new LocalizationRuntimeReference(source, LocalizationRuntime.Version));

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(RuntimeCompatibilityStatus.Unverified, compatibility?.Status);
    }

    [Fact]
    public void Should_leave_a_package_whose_version_cannot_be_read_unverified()
    {
        // Arrange
        var project = Loaded(new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, null));

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(RuntimeCompatibilityStatus.Unverified, compatibility?.Status);
    }

    [Theory]
    [InlineData(LocalizationRuntimeSource.Package)]
    [InlineData(LocalizationRuntimeSource.Project)]
    [InlineData(LocalizationRuntimeSource.Assembly)]
    public void Should_analyse_a_project_on_the_version_Locali_targets_fully_however_it_takes_the_core(LocalizationRuntimeSource source)
    {
        // Arrange
        var project = Loaded(new LocalizationRuntimeReference(source, LocalizationRuntime.Version));

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(RuntimeAnalysis.Full, compatibility?.Analysis);
    }

    [Theory]
    [InlineData(LocalizationRuntimeSource.Package, "0.0.1")]
    [InlineData(LocalizationRuntimeSource.Project, "0.0.1")]
    [InlineData(LocalizationRuntimeSource.Package, null)]
    [InlineData(LocalizationRuntimeSource.Assembly, null)]
    public void Should_analyse_a_project_on_another_version_or_one_that_cannot_be_read_partially(LocalizationRuntimeSource source, string? version)
    {
        // Arrange
        var project = Loaded(new LocalizationRuntimeReference(source, version));

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(RuntimeAnalysis.Partial, compatibility?.Analysis);
    }

    [Fact]
    public void Should_say_nothing_of_a_project_compiling_against_no_core()
    {
        // Arrange
        var project = Loaded(null);

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Null(compatibility);
    }

    private static LoadedProject Loaded(LocalizationRuntimeReference? runtime)
        => new(Project, null, false, false) { LocalizationRuntime = runtime };
}
