namespace Forma.Locali.Tests.Diagnostics;

using Forma.Locali.Projects;

public sealed class RuntimeCompatibilityTests
{
    private const string Project = "Contoso.App.csproj";

    private const string Culture = "formaui-net.Framework.Culture";

    private const string Json = "formaui-net.Framework.Localization.Json";

    [Fact]
    public void Should_match_a_package_of_the_version_Locali_targets()
    {
        // Arrange
        var project = Loaded(new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, LocalizationRuntime.Version));

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(
            (Project, LocalizationRuntimeSource.Package, LocalizationRuntime.Version, RuntimeCompatibilityStatus.Matched),
            (compatibility?.Project, compatibility?.Source, compatibility?.Version, compatibility?.Status));
    }

    [Fact]
    public void Should_mismatch_a_project_taking_a_package_beside_the_core_at_another_version()
    {
        // Arrange — the core is the version Locali targets.
        var project = Loaded(Targeted, new() { [Json] = new(LocalizationRuntimeSource.Package, "0.0.1") });

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal((RuntimeCompatibilityStatus.Mismatched, RuntimeAnalysis.Partial), (compatibility?.Status, compatibility?.Analysis));
    }

    [Fact]
    public void Should_match_a_project_taking_each_package_at_the_version_Locali_targets()
    {
        // Arrange
        var project = Loaded(Targeted, new() { [Json] = new(LocalizationRuntimeSource.Package, LocalizationRuntime.TargetVersionOf(Json)) });

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal((RuntimeCompatibilityStatus.Matched, RuntimeAnalysis.Full), (compatibility?.Status, compatibility?.Analysis));
    }

    [Fact]
    public void Should_leave_a_project_taking_a_package_beside_the_core_from_its_source_unverified()
    {
        // Arrange
        var project = Loaded(Targeted, new() { [Culture] = new(LocalizationRuntimeSource.Project, LocalizationRuntime.Version) });

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal((RuntimeCompatibilityStatus.Unverified, RuntimeAnalysis.Full), (compatibility?.Status, compatibility?.Analysis));
    }

    [Fact]
    public void Should_mismatch_a_project_with_one_package_at_another_version_whatever_another_cannot_be_held_to()
    {
        // Arrange
        var project = Loaded(
            new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null),
            new() { [Json] = new(LocalizationRuntimeSource.Package, "0.0.1") });

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(RuntimeCompatibilityStatus.Mismatched, compatibility?.Status);
    }

    [Fact]
    public void Should_list_each_package_the_project_compiles_against_the_core_first()
    {
        // Arrange
        var project = Loaded(Targeted, new() { [Json] = new(LocalizationRuntimeSource.Package, "0.0.1"), [Culture] = new(LocalizationRuntimeSource.Project, null) });

        // Act
        var compatibility = RuntimeCompatibility.Of(project);

        // Assert
        Assert.Equal(
            [
                new RuntimePackageCompatibility(LocalizationRuntime.PackageId, LocalizationRuntimeSource.Package, Targeted.Version, RuntimeCompatibilityStatus.Matched),
                new RuntimePackageCompatibility(Culture, LocalizationRuntimeSource.Project, null, RuntimeCompatibilityStatus.Unverified),
                new RuntimePackageCompatibility(Json, LocalizationRuntimeSource.Package, "0.0.1", RuntimeCompatibilityStatus.Mismatched),
            ],
            compatibility?.Packages);
    }

    [Fact]
    public void Should_give_the_version_the_project_takes_of_each_package()
    {
        // Arrange
        var project = Loaded(Targeted, new() { [Json] = new(LocalizationRuntimeSource.Package, "0.0.1") });

        // Act
        var versions = RuntimeCompatibility.Of(project)?.Versions;

        // Assert
        Assert.Equal(
            [(LocalizationRuntime.PackageId, Targeted.Version), (Json, "0.0.1")],
            versions?.Select(package => (package.Key, (string?)package.Value)));
    }

    [Fact]
    public void Should_give_no_versions_where_the_version_of_a_package_cannot_be_read()
    {
        // Arrange
        var project = Loaded(Targeted, new() { [Json] = new(LocalizationRuntimeSource.Package, null) });

        // Act
        var versions = RuntimeCompatibility.Of(project)?.Versions;

        // Assert
        Assert.Null(versions);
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

    private static LocalizationRuntimeReference Targeted { get; } = new(LocalizationRuntimeSource.Package, LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId));

    private static LoadedProject Loaded(LocalizationRuntimeReference? runtime, Dictionary<string, LocalizationRuntimeReference>? packages = null)
        => new(Project, null, false, false) { LocalizationRuntime = runtime, LocalizationPackages = packages ?? [] };
}
