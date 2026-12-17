namespace Forma.Locali.Tests.Rules.Projects;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

public sealed class CompiledLocaleFileCheckerTests
{
    private const string LocaleFile = """
        <?xml version="1.0" encoding="utf-8"?>
        <root>
          <data name="$localization" xml:space="preserve"><value>SchemaVersion: 1.0.0; Culture: he;</value></data>
          <data name="Payment due" xml:space="preserve"><value>מועד התשלום</value></data>
        </root>
        """;

    private const string DesignerFile = """
        <?xml version="1.0" encoding="utf-8"?>
        <root>
          <data name="SupportAddress" xml:space="preserve"><value>support@contoso.com</value></data>
        </root>
        """;

    [Fact]
    public void Should_report_a_file_carrying_the_formats_marker_its_build_compiles_at_the_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Strings", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file);

        // Act
        var diagnostic = Assert.Single(Check(project));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.CompiledLocaleFile, diagnostic.Code),
            () => Assert.Equal(file, diagnostic.Path),
            () => Assert.Contains("'Contoso.Widgets.csproj' compiles it into a binary resource no format reads", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_leave_alone_a_compiled_file_carrying_no_marker()
    {
        // Arrange — a designer's resources, which the build compiles for the class it generates.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Properties", "Resources.resx"), DesignerFile);
        var project = Compiling(directory, file);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_file_the_build_embeds_as_written()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file) with { CompiledResources = new HashSet<string>() };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_compiled_file_of_an_extension_no_format_the_run_knows_gives()
    {
        // Arrange — no build of the run gives the RESX format, so the run can't tell the file's marker.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Strings", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file) with { LocaleFileFormats = [] };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_compiled_file_another_project_of_the_run_embeds_as_written()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Widgets", "Strings", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file, "Widgets");
        var other = new LoadedProject(Path.Combine(directory.Root, "Contoso.Host.csproj"), null, false, false, EmbeddedResourceNames: new Dictionary<string, string> { [file] = "Contoso.Host.Strings.InvoicePage.he.resx" })
        {
            CopiedFiles = new HashSet<string>(),
            CompiledResources = new HashSet<string>(),
        };

        // Act
        var diagnostics = Check(project, [project, other]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_compiled_file_another_project_of_the_run_compiles_too()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Widgets", "Strings", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file, "Widgets");
        var other = new LoadedProject(Path.Combine(directory.Root, "Contoso.Host.csproj"), null, false, false, EmbeddedResourceNames: new Dictionary<string, string> { [file] = "Contoso.Host.Strings.InvoicePage.he.resources" })
        {
            CopiedFiles = new HashSet<string>(),
            CompiledResources = new HashSet<string> { file },
        };

        // Act
        var diagnostics = Check(project, [project, other]);

        // Assert
        Assert.Single(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_compiled_file_the_project_copies_beside_its_output()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Strings", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file) with { CopiedFiles = new HashSet<string> { file } };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_compiled_file_of_a_test_project()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Strings", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file) with { IsTestProject = true };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_project_compiling_against_no_runtime()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Strings", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file) with { LocalizationRuntime = null };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_compiled_file_of_a_locale_pack()
    {
        // Arrange — a pack compiles against no runtime, and its files are read for the assembly it localizes.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Strings", "InvoicePage.he.resx"), LocaleFile);
        var project = Compiling(directory, file) with { LocalizationRuntime = null, IsLocalePack = true };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Single(diagnostics);
    }

    // A project whose build gives the RESX format, with the marker and the assembly the format's item writes, and compiles the file.
    private static LoadedProject Compiling(TempDirectory directory, string file, string folder = "")
        => new(Path.Combine(directory.Root, folder, "Contoso.Widgets.csproj"), CompilationTestFactory.Building("Contoso.Widgets"), false, false, EmbeddedResourceNames: new Dictionary<string, string> { [file] = "Contoso.Widgets.Strings.InvoicePage.he.resources" })
        {
            CopiedFiles = new HashSet<string>(),
            CompiledResources = new HashSet<string> { file },
            LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "1.0.0-preview.32"),
            LocaleFileFormats =
            [
                new(".resx", "Contoso.Localization.Resx.ResxLocaleFileFormat", IsOwn: false)
                {
                    Marker = "name\\s*=\\s*[\"']\\$localization[\"']",
                    AssemblyFileName = "Contoso.Localization.Resx.dll",
                },
            ],
        };

    private static IReadOnlyList<LintingDiagnostic> Check(LoadedProject project, IReadOnlyList<LoadedProject>? projects = null)
        => ProjectLinterTestFactory.Check(new CompiledLocaleFileChecker(), project, [], projects: projects);
}
