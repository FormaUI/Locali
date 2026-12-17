namespace Forma.Locali.Tests.Rules.Projects;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.VisualBasic;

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

    [Fact]
    public void Should_leave_a_pack_alone_where_the_applications_code_names_packs_in_its_options()
    {
        // Arrange — the runtime reads each pack the options name beside the recorded ones, which may be this one.
        var options = "public static class Startup { public static Forma.Framework.Localization.LocalizationOptions Options() => new() { LocalePacks = [] }; }";
        var application = Project("Contoso.App.csproj", Application(PackagedPack(), options));

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_pack_where_the_applications_code_only_reads_the_packs_its_options_name()
    {
        // Arrange — reading the option names no pack, as the runtime's own reading of it doesn't.
        var reading = "public static class Startup { public static int Count(Forma.Framework.Localization.LocalizationOptions options) => options.LocalePacks.Count; }";
        var application = Project("Contoso.App.csproj", Application(PackagedPack(), reading));

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Equal([LintingCodes.UnrecordedLocalePack], diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_a_pack_alone_where_the_applications_Visual_Basic_code_names_packs_in_its_options_in_another_case()
    {
        // Arrange — Visual Basic binds a name in any case.
        var source = """
            Module Program
                Sub Main()
                End Sub

                Function Options() As Forma.Framework.Localization.LocalizationOptions
                    Return New Forma.Framework.Localization.LocalizationOptions With {.localePacks = System.Array.Empty(Of System.Reflection.Assembly)()}
                End Function
            End Module
            """;
        var compilation = VisualBasicCompilation.Create(
            "Contoso.App",
            [VisualBasicSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
            [.. CompilationTestFactory.ReferencedVisualBasic().References, Metadata(PackagedPack())],
            new VisualBasicCompilationOptions(OutputKind.ConsoleApplication));
        var application = Project("Contoso.App.vbproj", compilation);

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_pack_alone_where_a_package_the_application_references_names_packs_in_its_options()
    {
        // Arrange — the package's code, which no project of the run builds, writes the option.
        var registration = CompilationTestFactory.Referencing("Contoso.Widgets", [], "public static class Registration { public static Forma.Framework.Localization.LocalizationOptions Options() => new() { LocalePacks = [] }; }");
        var application = Project("Contoso.App.csproj", Application([PackagedPack()], [CompilationTestFactory.ImageOf(registration)]));

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_pack_where_a_package_the_application_references_only_reads_the_packs_its_options_name()
    {
        // Arrange
        var reading = CompilationTestFactory.Referencing("Contoso.Widgets", [], "public static class Reader { public static int Count(Forma.Framework.Localization.LocalizationOptions options) => options.LocalePacks.Count; }");
        var application = Project("Contoso.App.csproj", Application([PackagedPack()], [CompilationTestFactory.ImageOf(reading)]));

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Equal([LintingCodes.UnrecordedLocalePack], diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_a_pack_alone_where_the_application_references_a_reference_assembly_of_code_using_the_options()
    {
        // Arrange — a reference assembly keeps no member's body, so the code that may write the option can't be read.
        var reference = CompilationTestFactory.Referencing(
            "Contoso.Widgets",
            [],
            "[assembly: System.Runtime.CompilerServices.ReferenceAssembly]",
            "public static class Registration { public static Forma.Framework.Localization.LocalizationOptions Options() => new(); }");
        var application = Project("Contoso.App.csproj", Application([PackagedPack(), reference]));

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_pack_alone_where_the_applications_compilation_lacks_an_assembly_it_references()
    {
        // Arrange — the code of an assembly missing from the compilation may write the option.
        var application = Project("Contoso.App.csproj", Application(PackagedPack())) with { IsEveryReferenceRead = false };

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_pack_an_assembly_the_application_references_records_alone()
    {
        // Arrange — the runtime reads the packs a marked assembly loaded beside the application records, and the application's code
        // those any assembly records.
        var widgets = CompilationTestFactory.Referencing("Contoso.Widgets", [Metadata(PackagedPack())], Record);
        var marked = """[assembly: Forma.Framework.Localization.LocaleApplication("Contoso.App")]""";
        var application = Project("Contoso.App.csproj", Application([PackagedPack()], [CompilationTestFactory.ImageOf(widgets)], marked));

        // Act
        var diagnostics = Check(application);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_pack_alone_where_the_application_references_a_project_whose_code_goes_unread()
    {
        // Arrange — the F# library's code may name packs in the options, which the run can't see.
        var pricing = new LoadedProject("Contoso.Pricing.fsproj", null, false, false) { ReferenceCompilation = CompilationTestFactory.Referencing("Contoso.Pricing", []) };
        var application = Project("Contoso.App.csproj", Application([CompilationTestFactory.Building("Contoso.Pricing"), PackagedPack()]));

        // Act
        var diagnostics = Check(application, pricing);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_pack_where_a_project_whose_code_goes_unread_does_not_reference_the_options()
    {
        // Arrange — the F# library references no assembly declaring the options, so its code can't name packs.
        var pricing = new LoadedProject("Contoso.Pricing.fsproj", null, false, false) { ReferenceCompilation = CompilationTestFactory.Building("Contoso.Pricing") };
        var application = Project("Contoso.App.csproj", Application([CompilationTestFactory.Building("Contoso.Pricing"), PackagedPack()]));

        // Act
        var diagnostics = Check(application, pricing);

        // Assert
        Assert.Equal([LintingCodes.UnrecordedLocalePack], diagnostics.Codes());
    }

    private static IReadOnlyList<LintingDiagnostic> Check(LoadedProject project, params LoadedProject[] others)
        => ProjectLinterTestFactory.Check(new UnrecordedLocalePackChecker(), project, [], projects: [project, .. others]);

    // An application referencing the assembly the compilation given builds, with the sources given beside its entry point.
    private static Compilation Application(Compilation referenced, params string[] sources)
        => Application([referenced], sources);

    // An application referencing the assemblies the compilations given build, with the sources given beside its entry point.
    private static Compilation Application(IEnumerable<Compilation> referenced, params string[] sources)
        => Application(referenced, [], sources);

    // An application referencing the assemblies the compilations given build and the references given, with the sources given
    // beside its entry point.
    private static Compilation Application(IEnumerable<Compilation> referenced, IEnumerable<MetadataReference> references, params string[] sources)
    {
        var compilation = CompilationTestFactory.Referencing("Contoso.App", [.. referenced.Select(Metadata), .. references], [Main, .. sources]);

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
