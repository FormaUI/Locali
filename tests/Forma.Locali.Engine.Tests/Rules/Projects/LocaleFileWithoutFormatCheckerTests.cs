namespace Forma.Locali.Tests.Rules.Projects;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

public sealed class LocaleFileWithoutFormatCheckerTests
{
    private const string YamlFile = "$localization: \"SchemaVersion: 1.0.0; Culture: fr;\"\nProductCard:\n  Buy: Acheter\n";

    private static readonly ProjectFormats NoFormats = new([], IsKnown: true);

    [Fact]
    public void Should_report_a_json_file_carrying_the_metadata_entry_in_a_project_whose_build_gives_no_json_format()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostic = Assert.Single(Check(Project(directory), NoFormats, file));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.LocaleFileWithoutFormat, diagnostic.Code),
            () => Assert.Equal(file, diagnostic.Path),
            () => Assert.Contains("'Contoso.Widgets.csproj' gives no format for '.json' files", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_report_a_json_file_beside_the_code_outside_every_folder_of_locale_files()
    {
        // Arrange — the build takes a marked file of a format anywhere outside a dot folder.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Components", "Widget.he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Equal([LintingCodes.LocaleFileWithoutFormat], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_json_file_in_the_folder_of_locale_files_its_config_names()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locale.json", """{ "localesDir": ".strings" }""");
        var file = directory.Write(Path.Combine(".strings", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Equal([LintingCodes.LocaleFileWithoutFormat], diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_a_json_file_without_the_metadata_entry_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Unmarked);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_project_whose_build_gives_a_json_format_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var formats = new ProjectFormats([new ProjectFormat(new LocaleFormatIdentity("Forma.Framework.Localization.Json.JsonLocaleFileFormat", "Forma.Framework.Localization.Json"), ".json", null, ProjectFormatStatus.Unavailable, IsBuiltIn: true)], IsKnown: true);

        // Act
        var diagnostics = Check(Project(directory), formats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_project_whose_formats_the_run_can_not_tell_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), new ProjectFormats([], IsKnown: false), file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_project_on_a_runtime_that_reads_json_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = Project(directory) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "1.0.0-preview.31") };

        // Act
        var diagnostics = Check(project, NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_project_compiling_against_no_runtime_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory) with { LocalizationRuntime = null }, NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_the_project_embeds_by_name_alone()
    {
        // Arrange — an embedded file reaches an application, which may read it through a JSON format of its own.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = Project(directory) with { EmbeddedResourceNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [file] = "Contoso.Widgets/.locales/he.json" } };

        // Act
        var diagnostics = Check(project, NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_the_project_copies_beside_its_output_alone()
    {
        // Arrange — a copied file lands beside the application, whose host's folder may read it through a JSON format.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = Project(directory) with { CopiedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { file } };

        // Act
        var diagnostics = Check(project, NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_project_whose_items_the_run_did_not_read_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory) with { CopiedFiles = null }, NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_in_a_dot_folder_other_than_the_folder_of_locale_files_alone()
    {
        // Arrange — the build's globs take no file beneath a dot folder but the folder of locale files.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".sandbox", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_beneath_node_modules_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("node_modules", "strings", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_whose_extension_is_written_in_another_case_alone()
    {
        // Arrange — the build matches a format's extension as written, so no JSON format would take the file either.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.JSON"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_test_project_alone()
    {
        // Arrange — a test project's JSON files are as likely read by its tests as by a runtime.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory) with { IsTestProject = true }, NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_json_file_in_a_folder_of_locale_files_beneath_a_dot_folder()
    {
        // Arrange — the build's glob for the folder of locale files takes it at any depth, a dot folder's included.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".design", ".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Equal([LintingCodes.LocaleFileWithoutFormat], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_json_file_in_a_folder_of_locale_files_its_config_names_in_two_parts()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locale.json", """{ "localesDir": ".text/strings" }""");
        var file = directory.Write(Path.Combine(".text", "strings", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Equal([LintingCodes.LocaleFileWithoutFormat], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_locale_packs_file_in_its_locales_folder_whatever_a_config_names()
    {
        // Arrange — a pack's build reads no config, and takes its files from .locales.
        using var directory = new TempDirectory();
        directory.Write(".locale.json", """{ "localesDir": ".strings" }""");
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory) with { IsLocalePack = true }, NoFormats, file);

        // Assert
        Assert.Equal([LintingCodes.LocaleFileWithoutFormat], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_json_file_of_a_project_whose_runtime_version_can_not_be_read()
    {
        // Arrange — the build answered with its formats, which only a runtime recording them does.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = Project(directory) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null) };

        // Act
        var diagnostics = Check(project, NoFormats, file);

        // Assert
        Assert.Equal([LintingCodes.LocaleFileWithoutFormat], diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_a_file_beneath_the_build_output_the_project_names_alone()
    {
        // Arrange — the project writes its output to build, which the SDK leaves out of every default item.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("build", "Debug", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = Project(directory) with { DefaultItemExcludes = ["build\\/**", "obj\\/**"] };

        // Act
        var diagnostics = Check(project, NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_project_whose_excludes_name_an_item_alone()
    {
        // Arrange — an item named in a property isn't expanded there, so the files it leaves out can't be told.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = Project(directory) with { DefaultItemExcludes = ["bin\\/**", "@(Generated)"] };

        // Act
        var diagnostics = Check(project, NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_project_whose_locale_config_will_not_read_alone()
    {
        // Arrange — the folder of locale files the build reads can't be told.
        using var directory = new TempDirectory();
        directory.Write(".locale.json", "{ not json");
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory), NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_another_project_of_the_run_embeds_alone()
    {
        // Arrange — an outer project reading JSON takes the file with its own globs.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Widgets", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = Project(directory, "Widgets");
        var outer = Project(directory) with { EmbeddedResourceNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [file] = "Contoso.Widgets/Widgets/.locales/he.json" } };

        // Act
        var diagnostics = Check(project, NoFormats, file, [project, outer]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_beneath_another_project_whose_items_the_run_did_not_read_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Widgets", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = Project(directory, "Widgets");
        var outer = new LoadedProject(Path.Combine(directory.Root, "Contoso.Outer.csproj"), null, false, false);

        // Act
        var diagnostics = Check(project, NoFormats, file, [project, outer]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_beneath_a_project_the_run_did_not_load_alone()
    {
        // Arrange — a project file above the project's own may take the file with its globs.
        using var directory = new TempDirectory();
        directory.Write("Contoso.Outer.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Widgets", ".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var diagnostics = Check(Project(directory, "Widgets"), NoFormats, file);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_file_of_a_format_another_build_of_the_run_gives_where_the_project_gives_none()
    {
        // Arrange — the catalog's build gives the YAML format; the pack's gives none, so its YAML file ships nowhere.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Pack", "Contoso.Catalog", "fr.yaml"), YamlFile);
        var pack = Project(directory, "Pack");

        // Act
        var diagnostic = Assert.Single(Check(pack, NoFormats, file, [pack, YamlCatalog(directory)]));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.LocaleFileWithoutFormat, diagnostic.Code),
            () => Assert.Equal(file, diagnostic.Path),
            () => Assert.Contains("gives no format for '.yaml' files", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains("the format 'Contoso.Localization.Yaml.YamlLocaleFileFormat', from Contoso.Localization.Yaml, reads it", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_leave_a_file_of_a_format_the_project_gives_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Pack", "Contoso.Catalog", "fr.yaml"), YamlFile);
        var pack = Project(directory, "Pack");
        var formats = new ProjectFormats([new ProjectFormat(new LocaleFormatIdentity("Contoso.Localization.Yaml.YamlLocaleFileFormat", "Contoso.Localization.Yaml"), ".yaml", null, ProjectFormatStatus.Unavailable, IsBuiltIn: false)], IsKnown: true);

        // Act
        var diagnostics = Check(pack, formats, file, [pack, YamlCatalog(directory)]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_of_a_format_no_build_of_the_run_gives_alone()
    {
        // Arrange — nothing in the run says what a YAML file's metadata entry looks like.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Pack", "Contoso.Catalog", "fr.yaml"), YamlFile);
        var pack = Project(directory, "Pack");

        // Act
        var diagnostics = Check(pack, NoFormats, file, [pack]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_the_formats_marker_finds_no_metadata_entry_in_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Pack", "Contoso.Catalog", "fr.yaml"), "ProductCard:\n  Buy: Acheter\n");
        var pack = Project(directory, "Pack");

        // Act
        var diagnostics = Check(pack, NoFormats, file, [pack, YamlCatalog(directory)]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_file_of_a_format_whose_item_names_no_assembly_alone()
    {
        // Arrange — a build that names no assembly for its format, as Forma's up to 1.0.0-preview.31 name none.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Pack", "Contoso.Catalog", "fr.yaml"), YamlFile);
        var pack = Project(directory, "Pack");
        var catalog = YamlCatalog(directory);
        var unnamed = catalog with { LocaleFileFormats = [catalog.LocaleFileFormats![0] with { AssemblyFileName = null }] };

        // Act
        var diagnostics = Check(pack, NoFormats, file, [pack, unnamed]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_name_the_same_format_whatever_order_the_run_loaded_its_projects_in()
    {
        // Arrange — two builds give a .yaml format with the same marker, each implemented by a type of its own.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Pack", "Contoso.Catalog", "fr.yaml"), YamlFile);
        var pack = Project(directory, "Pack");
        var catalog = YamlCatalog(directory);
        var other = Project(directory, "Billing") with
        {
            LocaleFileFormats = [catalog.LocaleFileFormats![0] with { ImplementationType = "Fabrikam.Localization.Yaml.YamlFormat", AssemblyFileName = "Fabrikam.Localization.Yaml.dll" }],
        };

        // Act
        var catalogFirst = Assert.Single(Check(pack, NoFormats, file, [pack, catalog, other]));
        var otherFirst = Assert.Single(Check(pack, NoFormats, file, [pack, other, catalog]));

        // Assert
        Assert.Multiple(
            () => Assert.Contains("the format 'Fabrikam.Localization.Yaml.YamlFormat'", catalogFirst.Message, StringComparison.Ordinal),
            () => Assert.Equal(catalogFirst.Message, otherFirst.Message));
    }

    // A library whose build gives the YAML format, with the marker and the assembly the format's item writes.
    private static LoadedProject YamlCatalog(TempDirectory directory)
        => Project(directory, "Catalog") with
        {
            LocaleFileFormats =
            [
                new(".yaml", "Contoso.Localization.Yaml.YamlLocaleFileFormat", IsOwn: false)
                {
                    Marker = "(?m)^['\"]?\\$localization['\"]?[ \\t]*:",
                    AssemblyFileName = "Contoso.Localization.Yaml.dll",
                },
            ],
        };

    private static IReadOnlyList<LintingDiagnostic> Check(LoadedProject project, ProjectFormats formats, string file, IReadOnlyList<LoadedProject>? projects = null)
        => ProjectLinterTestFactory.Check(new LocaleFileWithoutFormatChecker(), project, [], formats: formats, projectFiles: [file], projects: projects);

    // A project as the SDK builds it, with its output in bin and obj, taking the runtime that reads the formats its build records.
    private static LoadedProject Project(TempDirectory directory, string folder = "")
        => new(Path.Combine(directory.Root, folder, "Contoso.Widgets.csproj"), CompilationTestFactory.Building("Contoso.Widgets"), false, false, EmbeddedResourceNames: new Dictionary<string, string>())
        {
            CopiedFiles = new HashSet<string>(),
            DefaultItemExcludes = ["bin\\/**", "obj\\/**", "**/*.user", "**/*.*proj", "**/*.sln", "**/*.vssscc", "**/.DS_Store"],
            DefaultExcludesInProjectFolder = ["**/.*/**"],
            LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "1.0.0-preview.32"),
        };
}
