namespace Forma.Locali.Tests.Sources;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

using Microsoft.Extensions.Options;

public sealed class ProjectLinterTests
{
    [Fact]
    public void Should_report_a_refused_config_once_and_still_run_the_rules_that_do_not_read_it()
    {
        // Arrange — two configs for one assembly refuse every lookup, and the one beneath the root is misplaced besides.
        using var directory = new TempDirectory();
        var first = directory.Write(".locale.json", "{}");
        var second = directory.Write(Path.Combine("Pages", ".locale.json"), "{}");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string>
        {
            [Path.GetFullPath(first)] = "Scratch/.locale.json",
            [Path.GetFullPath(second)] = "Scratch/Pages/.locale.json",
            [Path.GetFullPath(file)] = "Scratch/Components/.locales/he.json",
        };
        var projectPath = Path.Combine(directory.Root, "Scratch.csproj");
        var project = new LoadedProject(projectPath, CompilationTestFactory.Unreferenced("namespace Scratch.Components; public sealed class Widget;"), false, false, EmbeddedResourceNames: resourceNames);

        // Act
        var diagnostics = new ProjectLinter(ProjectLinterTestFactory.Checkers()).Lint(project, [first, second, file], [], [], RunLocalizations.Resolve(_ => [LocaleFormatTestFactory.Json.RuntimeFormat], [project], _ => [first, second, file], [], []), restsOnUnrecognized: false, formats: null, projectFiles: [], projects: [project]);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.MalformedLocaleConfig, LintingCodes.MalformedLocaleConfig], diagnostics.Codes()),
            () => Assert.Single(diagnostics, diagnostic => diagnostic.Path == projectPath),
            () => Assert.Single(diagnostics, diagnostic => diagnostic.Path == second));
    }

    [Fact]
    public void Should_count_what_a_rule_reading_the_files_finds_as_resting_on_what_they_hold_where_told_so()
    {
        // Arrange — the config sits beneath the project's root, which a rule reading the files reports.
        using var directory = new TempDirectory();
        var config = directory.Write(Path.Combine("Components", ".locale.json"), "{}");
        var project = new LoadedProject(
            Path.Combine(directory.Root, "Scratch.csproj"),
            CompilationTestFactory.Unreferenced("namespace Scratch.Components; public sealed class Widget;"),
            false,
            false,
            EmbeddedResourceNames: new Dictionary<string, string> { [Path.GetFullPath(config)] = "Scratch/Components/.locale.json" });

        // Act
        var diagnostics = new ProjectLinter(ProjectLinterTestFactory.Checkers()).Lint(project, [config], [], [], RunLocalizations.Resolve(_ => [LocaleFormatTestFactory.Json.RuntimeFormat], [project], _ => [config], [], []), restsOnUnrecognized: true, formats: null, projectFiles: [], projects: [project]);

        // Assert
        Assert.True(Assert.Single(diagnostics).IsUnrecognized);
    }

    [Fact]
    public void Should_count_what_the_version_rule_finds_as_its_own_wherever_the_files_stand()
    {
        // Arrange — the version a project takes is read off its reference, not its files.
        var project = new LoadedProject("Scratch.csproj", null, false, false) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, "0.0.1") };
        var checker = new RuntimeVersionChecker(LocaliReleases.ReadShipped(), Options.Create(new LinterOptions { StrictRuntime = true }));

        // Act
        var diagnostics = new ProjectLinter([checker]).Lint(project, [], [], [], RunLocalizations.Resolve(_ => [LocaleFormatTestFactory.Json.RuntimeFormat], [project], _ => [], [], []), restsOnUnrecognized: true, formats: null, projectFiles: [], projects: [project]);

        // Assert
        Assert.False(Assert.Single(diagnostics).IsUnrecognized);
    }
}
