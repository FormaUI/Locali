namespace Forma.Locali.Tests.Rules.Projects;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

public sealed class LoadingBuildErrorCheckerTests
{
    private const string Project = "Contoso.App.csproj";

    private const string Error = "Assembly strong name \"C:\\packages\\contoso.widgets.dll\" is either a path which could not be found or it is a full assembly name which is badly formed.";

    [Fact]
    public void Should_report_a_project_whose_loading_build_reported_an_error_at_the_project_naming_it()
    {
        // Arrange
        var project = new LoadedProject(Project, null, false, false) { BuildError = Error };

        // Act
        var diagnostic = Assert.Single(Check(project));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.LoadingBuildError, diagnostic.Code),
            () => Assert.Equal(Project, diagnostic.Path),
            () => Assert.Contains($"reported '{Error}'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_leave_alone_a_project_whose_loading_build_reported_no_error()
    {
        // Arrange
        var project = new LoadedProject(Project, null, false, false);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_project_loaded_without_its_restore_output_to_the_rule_reporting_that()
    {
        // Arrange
        var project = new LoadedProject(Project, null, false, false) { BuildError = Error, IsRestored = false };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    private static IReadOnlyList<LintingDiagnostic> Check(LoadedProject project)
        => ProjectLinterTestFactory.Check(new LoadingBuildErrorChecker(), project, []);
}
