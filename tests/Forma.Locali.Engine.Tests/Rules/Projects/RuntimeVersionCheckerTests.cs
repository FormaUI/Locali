namespace Forma.Locali.Tests.Rules.Projects;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

using Microsoft.Extensions.Options;

public sealed class RuntimeVersionCheckerTests
{
    private const string Project = "Contoso.App.csproj";

    private const string Json = "formaui-net.Framework.Localization.Json";

    [Fact]
    public void Should_leave_alone_a_package_of_another_version_where_the_run_does_not_require_the_match()
    {
        // Arrange
        var project = Loaded(LocalizationRuntimeSource.Package, "0.0.1");

        // Act
        var diagnostics = Check(project, strictRuntime: false);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_project_taking_a_package_of_another_version_at_the_project()
    {
        // Arrange
        var project = Loaded(LocalizationRuntimeSource.Package, "0.0.1");

        // Act
        var diagnostic = Assert.Single(Check(project));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.RuntimeVersionMismatch, diagnostic.Code),
            () => Assert.Equal(Project, diagnostic.Path),
            () => Assert.Contains($"takes '0.0.1' of '{LocalizationRuntime.PackageId}' while Locali reads files and lookups as '{LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId)}' of it does", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_report_a_package_beside_the_core_at_another_version_where_the_core_is_the_one_Locali_targets()
    {
        // Arrange
        var project = Loaded(LocalizationRuntimeSource.Package, LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId)) with
        {
            LocalizationPackages = new Dictionary<string, LocalizationRuntimeReference> { [Json] = new(LocalizationRuntimeSource.Package, "0.0.2") },
        };

        // Act
        var diagnostic = Assert.Single(Check(project));

        // Assert
        Assert.StartsWith($"The project takes '0.0.2' of '{Json}' while Locali reads files and lookups as '{LocalizationRuntime.TargetVersionOf(Json)}' of it does", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_report_each_package_the_project_takes_at_another_version()
    {
        // Arrange
        var project = Loaded(LocalizationRuntimeSource.Package, "0.0.1") with
        {
            LocalizationPackages = new Dictionary<string, LocalizationRuntimeReference> { [Json] = new(LocalizationRuntimeSource.Package, "0.0.2") },
        };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Equal(2, diagnostics.Count(diagnostic => diagnostic.Code == LintingCodes.RuntimeVersionMismatch));
    }

    [Fact]
    public void Should_name_the_latest_release_of_Locali_that_targets_the_projects_versions()
    {
        // Arrange — two releases target the project's version, and the later one is named.
        var project = Loaded(LocalizationRuntimeSource.Package, "0.0.1");
        var releases = LocaliReleasesTestFactory.Of(
            LocaliReleasesTestFactory.Release("1.0.0-preview.40", "0.0.1"),
            LocaliReleasesTestFactory.Release("1.0.0-preview.41", "0.0.1"),
            LocaliReleasesTestFactory.Release("1.0.0-preview.42", "0.0.2"));

        // Act
        var diagnostic = Assert.Single(Check(project, releases));

        // Assert
        Assert.EndsWith("Locali '1.0.0-preview.41' targets the versions the project takes.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_name_the_version_Locali_targets_where_no_release_targets_the_projects_versions()
    {
        // Arrange
        var project = Loaded(LocalizationRuntimeSource.Package, "0.0.1");

        // Act
        var diagnostic = Assert.Single(Check(project, Unrelated));

        // Assert
        Assert.EndsWith($"take the release of Locali that targets the versions the project takes, or move the project to '{LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId)}'.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_name_no_release_where_a_package_beside_the_core_has_a_version_that_cannot_be_read()
    {
        // Arrange — a release targets the core's version, but nothing says it targets the JSON format the project takes.
        var project = Loaded(LocalizationRuntimeSource.Package, "0.0.1") with
        {
            LocalizationPackages = new Dictionary<string, LocalizationRuntimeReference> { [Json] = new(LocalizationRuntimeSource.Package, null) },
        };
        var releases = LocaliReleasesTestFactory.Of(LocaliReleasesTestFactory.Release("1.0.0-preview.40", "0.0.1"));

        // Act
        var diagnostic = Assert.Single(Check(project, releases));

        // Assert
        Assert.EndsWith($"take the release of Locali that targets the versions the project takes, or move the project to '{LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId)}'.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_leave_alone_a_package_of_the_version_Locali_targets()
    {
        // Arrange
        var project = Loaded(LocalizationRuntimeSource.Package, LocalizationRuntime.Version);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData(LocalizationRuntimeSource.Project)]
    [InlineData(LocalizationRuntimeSource.Assembly)]
    public void Should_leave_alone_a_core_taken_from_its_source_or_as_an_assembly_at_another_version(LocalizationRuntimeSource source)
    {
        // Arrange — no version ties such a core to a release, so the report lists it instead.
        var project = Loaded(source, "0.0.1");

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_package_whose_version_cannot_be_read()
    {
        // Arrange
        var project = Loaded(LocalizationRuntimeSource.Package, null);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_project_compiling_against_no_core()
    {
        // Arrange
        var project = new LoadedProject(Project, null, false, false);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    private static LoadedProject Loaded(LocalizationRuntimeSource source, string? version)
        => new(Project, null, false, false) { LocalizationRuntime = new(source, version) };

    // A record whose one release targets neither the project's version nor the one Locali targets.
    private static LocaliReleases Unrelated
        => LocaliReleasesTestFactory.Of(LocaliReleasesTestFactory.Release("1.0.0-preview.40", "0.0.2"));

    private static IReadOnlyList<LintingDiagnostic> Check(LoadedProject project, LocaliReleases? releases = null, bool strictRuntime = true)
        => ProjectLinterTestFactory.Check(
            new RuntimeVersionChecker(releases ?? Unrelated, Options.Create(new LinterOptions { StrictRuntime = strictRuntime })),
            project,
            []);
}
