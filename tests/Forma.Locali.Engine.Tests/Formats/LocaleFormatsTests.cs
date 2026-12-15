namespace Forma.Locali.Tests.Formats;

using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

public sealed class LocaleFormatsTests
{
    private static readonly LocaleFormatIdentity Json = new("Forma.Framework.Localization.Json.JsonLocaleFileFormat", "Forma.Framework.Localization.Json");
    private static readonly LocaleFormatIdentity CustomJson = new("Vendor.Formats.CustomJsonFormat", "Vendor.Formats");

    [Fact]
    public void Should_read_a_project_resolving_no_format_through_the_built_in_format()
    {
        // Arrange — a library referencing only the core is read by its host's runtime, as the tool reads it.
        using var directory = new TempDirectory();

        // Act
        var formats = Choose(directory, CompilationTestFactory.Building("Contoso.Widgets"));

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.True(format.IsBuiltIn),
            () => Assert.Equal(ProjectFormatStatus.Available, format.Status),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_read_formas_json_through_the_tools_own_copy()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using());

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.Equal(Json, format.Identity),
            () => Assert.True(format.IsBuiltIn),
            () => Assert.False(format.IsConfigured),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_tell_a_format_the_tool_carries_by_its_implementation_not_its_extension()
    {
        // Arrange — another implementation for '.json' is not Forma's, however its files are named.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Vendor.Formats.CustomJsonFormat" } } }""");

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using(CustomJsonBackend()));

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Equal(CustomJson, format.Identity),
            () => Assert.False(format.IsBuiltIn),
            () => Assert.Null(format.Format),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, format.Status));
    }

    [Fact]
    public void Should_report_a_project_resolving_two_formats_for_one_extension()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using(CustomJsonBackend()));

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.AmbiguousLocaleFormat], formats.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, format.Status),
            () => Assert.Null(format.Format),
            () => Assert.Equal([Json, CustomJson], format.Candidates));
    }

    [Fact]
    public void Should_name_every_format_a_project_resolves_for_an_extension_where_it_cannot_choose()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using(CustomJsonBackend()));

        // Assert
        var diagnostic = Assert.Single(formats.Diagnostics);
        Assert.Multiple(
            () => Assert.Contains($"'{CustomJson}'", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains($"'{Json}'", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains("'.json'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_read_a_project_through_the_format_its_configuration_chooses()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Forma.Framework.Localization.Json.JsonLocaleFileFormat" } } }""");

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using(CustomJsonBackend()));

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.True(format.IsConfigured),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_choose_between_two_assemblies_declaring_one_type_name_by_the_assembly_a_choice_names()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".loc": "Vendor.Formats.LocFormat, Vendor.Loc.Two" } } }""");
        var compilation = LocaleBackendTestFactory.Using(
            LocaleBackendTestFactory.Declaring("Vendor.Loc.One", "Vendor.Formats.LocFormat", ".loc"),
            LocaleBackendTestFactory.Declaring("Vendor.Loc.Two", "Vendor.Formats.LocFormat", ".loc"));

        // Act
        var formats = Choose(directory, compilation);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(new LocaleFormatIdentity("Vendor.Formats.LocFormat", "Vendor.Loc.Two"), formats.Reading("he.loc").SingleOrDefault()?.Identity),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_report_a_choice_naming_a_type_two_assemblies_declare_without_its_assembly()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".loc": "Vendor.Formats.LocFormat" } } }""");
        var compilation = LocaleBackendTestFactory.Using(
            LocaleBackendTestFactory.Declaring("Vendor.Loc.One", "Vendor.Formats.LocFormat", ".loc"),
            LocaleBackendTestFactory.Declaring("Vendor.Loc.Two", "Vendor.Formats.LocFormat", ".loc"));

        // Act
        var formats = Choose(directory, compilation);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnresolvedFormatSelection, LintingCodes.AmbiguousLocaleFormat], formats.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, formats.Reading("he.loc").SingleOrDefault()?.Status));
    }

    [Fact]
    public void Should_report_a_choice_naming_no_format_the_project_resolves_at_the_choice()
    {
        // Arrange
        using var directory = new TempDirectory();
        var config = directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Vendor.Formats.YamlFormat" } } }""");

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using());

        // Assert
        var diagnostic = Assert.Single(formats.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.UnresolvedFormatSelection, diagnostic.Code),
            () => Assert.Equal(Path.GetFullPath(config), Path.GetFullPath(diagnostic.Path)),
            () => Assert.Contains($"'{Json}'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_read_the_one_format_a_project_resolves_where_a_choice_names_another()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Vendor.Formats.YamlFormat" } } }""");

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using());

        // Assert
        Assert.Same(LocaleFormatTestFactory.Json, formats.Reading("he.json").SingleOrDefault()?.Format);
    }

    [Fact]
    public void Should_ask_a_choice_only_of_an_extension_the_project_resolves()
    {
        // Arrange — a line choosing for an extension no project resolves chooses nothing, which the configuration reports.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".yaml": "Vendor.Formats.YamlFormat" } } }""");
        var configuration = new LintingConfiguration(directory.Root);

        // Act
        var formats = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(Project(directory, LocaleBackendTestFactory.Using()));

        // Assert
        Assert.Multiple(
            () => Assert.Empty(formats.Diagnostics),
            () => Assert.Null(formats.Reading("he.yaml").SingleOrDefault()),
            () => Assert.Equal([LintingCodes.StaleConfigurationEntry], configuration.GetDiagnostics().Codes()));
    }

    [Fact]
    public void Should_read_each_extension_through_the_format_resolved_for_it()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using(LocaleBackendTestFactory.Declaring("Vendor.Yaml", "Vendor.Yaml.YamlFormat", ".yaml")));

        // Assert
        Assert.Multiple(
            () => Assert.True(formats.Reading("he.json").SingleOrDefault()?.IsBuiltIn),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, formats.Reading("he.YAML").SingleOrDefault()?.Status),
            () => Assert.Null(formats.Reading("he.po").SingleOrDefault()),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_find_every_format_whose_extension_ends_a_file_name()
    {
        // Arrange — each format reads a file whose name ends with its extension, so the two extensions are no conflict.
        using var directory = new TempDirectory();

        // Act
        var formats = Choose(directory, LocaleBackendTestFactory.Using(LocaleBackendTestFactory.Declaring("Vendor.Loc", "Vendor.Loc.LocJsonFormat", ".loc.json")));

        // Assert
        Assert.Multiple(
            () => Assert.Equal([".json", ".loc.json"], formats.Reading("he.loc.json").Select(format => format.Extension)),
            () => Assert.Equal([".json"], formats.Reading("he.json").Select(format => format.Extension)),
            () => Assert.False(formats.IsEveryFormatRead),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_leave_a_choice_naming_a_format_unseen_in_a_project_loaded_without_its_restore_output_unreported()
    {
        // Arrange — the choice may name the format of a package the run didn't restore.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Vendor.Formats.PackageJsonFormat" } } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, LocaleBackendTestFactory.Using()) with { IsRestored = false };

        // Act
        var formats = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(formats.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, formats.Reading("he.json").SingleOrDefault()?.Status),
            () => Assert.Empty(configuration.GetDiagnostics()));
    }

    [Fact]
    public void Should_count_a_choice_written_for_a_project_loaded_without_its_restore_output_as_applied()
    {
        // Arrange — the project's packages may resolve the extension the line chooses for.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".yaml": "Vendor.Yaml.YamlFormat" } } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, CompilationTestFactory.Building("Contoso.App")) with { IsRestored = false };

        // Act
        _ = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Empty(configuration.GetDiagnostics());
    }

    [Fact]
    public void Should_leave_the_files_of_a_choice_unseen_in_a_project_resolving_no_format_unread()
    {
        // Arrange — the project's packages may resolve the format the line chooses, in place of the tool's.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Vendor.Formats.PackageJsonFormat" } } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, CompilationTestFactory.Building("Contoso.App")) with { IsRestored = false };

        // Act
        var formats = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(formats.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, formats.Reading("he.json").SingleOrDefault()?.Status),
            () => Assert.Empty(configuration.GetDiagnostics()));
    }

    [Fact]
    public void Should_leave_the_files_of_a_choice_unseen_in_a_project_missing_a_reference_unread()
    {
        // Arrange — the reference the compilation lacks may declare the format the line chooses.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Contoso.Backend.BackendFormat" } } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, LocaleBackendTestFactory.Using()) with { IsEveryReferenceRead = false };

        // Act
        var formats = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(formats.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, formats.Reading("he.json").SingleOrDefault()?.Status),
            () => Assert.Empty(configuration.GetDiagnostics()));
    }

    [Fact]
    public void Should_leave_the_files_of_a_choice_unseen_in_a_project_that_would_not_load_unread()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Vendor.Formats.PackageJsonFormat" } } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = new LoadedProject(Path.Combine(directory.Root, "App", "App.csproj"), null, false, false);

        // Act
        var formats = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Equal(ProjectFormatStatus.Ambiguous, formats.Reading("he.json").SingleOrDefault()?.Status);
    }

    [Fact]
    public void Should_read_the_files_of_a_choice_of_the_tools_format_in_a_project_resolving_no_format()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": { ".json": "Forma.Framework.Localization.Json.JsonLocaleFileFormat" } } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, CompilationTestFactory.Building("Contoso.App")) with { IsRestored = false };

        // Act
        var formats = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.True(formats.Reading("he.json").SingleOrDefault()?.IsBuiltIn);
    }

    private static MetadataReference CustomJsonBackend()
        => LocaleBackendTestFactory.Declaring("Vendor.Formats", "Vendor.Formats.CustomJsonFormat", ".json");

    private static LoadedProject Project(TempDirectory directory, Compilation compilation)
        => new(Path.Combine(directory.Root, "App", "App.csproj"), compilation, false, false);

    private static ProjectFormats Choose(TempDirectory directory, Compilation compilation)
        => new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(Project(directory, compilation));
}
