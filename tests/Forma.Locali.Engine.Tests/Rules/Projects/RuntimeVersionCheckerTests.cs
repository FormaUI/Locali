namespace Forma.Locali.Tests.Rules.Projects;

using System.Text;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

using Microsoft.Extensions.Options;

public sealed class RuntimeVersionCheckerTests
{
    private const string Project = "Contoso.App.csproj";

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
            () => Assert.Contains($"'0.0.1' of Forma's localization runtime while Locali reads files and lookups as '{LocalizationRuntime.Version}' does", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_name_the_latest_release_of_Locali_that_targets_the_projects_version()
    {
        // Arrange — two releases target the project's version, and the later one is named.
        var project = Loaded(LocalizationRuntimeSource.Package, "0.0.1");
        var releases = Releases("""
            {
              "releases": [
                { "locali": "1.0.0-preview.40", "forma": "0.0.1" },
                { "locali": "1.0.0-preview.41", "forma": "0.0.1" },
                { "locali": "1.0.0-preview.42", "forma": "0.0.2" }
              ]
            }
            """);

        // Act
        var diagnostic = Assert.Single(Check(project, releases));

        // Assert
        Assert.EndsWith("Locali '1.0.0-preview.41' targets '0.0.1'.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_name_the_runtime_Locali_targets_where_no_release_targets_the_projects_version()
    {
        // Arrange
        var project = Loaded(LocalizationRuntimeSource.Package, "0.0.1");

        // Act
        var diagnostic = Assert.Single(Check(project, Releases("""{ "releases": [] }""")));

        // Assert
        Assert.EndsWith($"take the release of Locali that targets '0.0.1', or the runtime's '{LocalizationRuntime.Version}'.", diagnostic.Message, StringComparison.Ordinal);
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

    private static LocaliReleases Releases(string record)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(record));

        return LocaliReleases.Read(stream);
    }

    private static IReadOnlyList<LintingDiagnostic> Check(LoadedProject project, LocaliReleases? releases = null, bool strictRuntime = true)
        => ProjectLinterTestFactory.Check(
            new RuntimeVersionChecker(releases ?? Releases("""{ "releases": [] }"""), Options.Create(new LinterOptions { StrictRuntime = strictRuntime })),
            project,
            []);
}
