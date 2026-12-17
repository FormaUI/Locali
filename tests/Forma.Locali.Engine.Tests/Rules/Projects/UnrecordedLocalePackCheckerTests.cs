namespace Forma.Locali.Tests.Rules.Projects;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

using Microsoft.CodeAnalysis;

public sealed class UnrecordedLocalePackCheckerTests
{
    private const string PackName = "Contoso.App.Locales.Hebrew";
    private const string Record = $"""[assembly: Forma.Framework.Localization.LocalePack("{PackName}")]""";
    private const string Main = "public static class Program { public static void Main() { } }";

    [Fact]
    public void Should_report_a_pack_of_the_run_the_application_references_and_its_build_does_not_record()
    {
        // Arrange — the pack's project declares IsLocalePack, and the run built it without the metadata a pack's build writes.
        var pack = PackProject(CompilationTestFactory.Building(PackName));
        var application = Project("Contoso.App.csproj", Application(pack.Compilation!));

        // Act
        var diagnostic = Assert.Single(Check(application, pack));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.UnrecordedLocalePack, diagnostic.Code),
            () => Assert.Equal(application.Path, diagnostic.Path),
            () => Assert.Contains($"'Contoso.App.csproj' references the locale pack '{PackName}', which its build doesn't record", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_report_a_packaged_pack_the_application_references_and_its_build_does_not_record()
    {
        // Arrange — no project of the run builds the pack, whose assembly carries the cultures a pack's build writes.
        var application = Project("Contoso.App.csproj", Application(PackagedPack()));

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Equal([LintingCodes.UnrecordedLocalePack], diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_a_pack_the_applications_build_records_alone()
    {
        // Arrange
        var pack = PackProject(CompilationTestFactory.Building(PackName));
        var application = Project("Contoso.App.csproj", Application(pack.Compilation!, Record));

        // Act
        var diagnostics = Check(application, pack);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_library_referencing_a_pack_alone()
    {
        // Arrange — a library's build records no pack, which the application hosting it records.
        var library = Project("Contoso.Widgets.csproj", CompilationTestFactory.Referencing("Contoso.Widgets", [Metadata(PackagedPack())]));

        // Act
        var diagnostics = Check(library);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_test_project_referencing_a_pack_alone()
    {
        // Arrange — a test runner hosts the project, so no build of it starts an application.
        var tests = Project("Contoso.App.Tests.csproj", Application(PackagedPack())) with { IsTestProject = true };

        // Act
        var diagnostics = Check(tests);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_an_application_referencing_an_assembly_carrying_no_pack_cultures_alone()
    {
        // Arrange — the run builds no pack, and the referenced assembly carries no culture a pack's build writes.
        var application = Project("Contoso.App.csproj", Application(CompilationTestFactory.Building("Contoso.Widgets")));

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Empty(diagnostics);
    }

    private static IReadOnlyList<LintingDiagnostic> Check(LoadedProject project, params LoadedProject[] others)
        => ProjectLinterTestFactory.Check(new UnrecordedLocalePackChecker(), project, [], projects: [project, .. others]);

    // An application referencing the assembly the compilation given builds, with the sources given beside its entry point.
    private static Compilation Application(Compilation referenced, params string[] sources)
    {
        var compilation = CompilationTestFactory.Referencing("Contoso.App", [Metadata(referenced)], [Main, .. sources]);

        return compilation.WithOptions(compilation.Options.WithOutputKind(OutputKind.ConsoleApplication));
    }

    // The assembly of a pack's package, carrying the culture its build writes and no type.
    private static Compilation PackagedPack()
        => CompilationTestFactory.Referencing(PackName, [], """[assembly: System.Reflection.AssemblyMetadata("LocalePackCulture", "he")]""");

    private static MetadataReference Metadata(Compilation compilation)
        => CompilationTestFactory.MetadataOf(compilation);

    private static LoadedProject PackProject(Compilation compilation)
        => new($"{PackName}.csproj", compilation, false, false, IsLocalePack: true);

    private static LoadedProject Project(string path, Compilation compilation)
        => new(path, compilation, false, false);
}
