namespace Forma.Locali.Tests.Formats;

using Forma.Framework.Localization.Json;
using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

public sealed class LocaleFormatsTests
{
    private static readonly LocaleFormatIdentity Json = new("Forma.Framework.Localization.Json.JsonLocaleFileFormat", "Forma.Framework.Localization.Json");
    private static readonly LocaleFormatIdentity CustomJson = new("Vendor.Formats.CustomJsonFormat", "Vendor.Formats");
    private static readonly LocaleFormatIdentity Yaml = new("Vendor.Yaml.YamlFormat", "Vendor.Yaml");

    [Fact]
    public void Should_read_a_project_resolving_no_format_through_the_built_in_format()
    {
        // Arrange — a library referencing only the core is read by its host's runtime, as the tool reads it.
        using var directory = new TempDirectory();

        // Act
        var format = Choose(directory, CompilationTestFactory.Building("Contoso.Widgets"));

        // Assert
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.True(format.IsBuiltIn),
            () => Assert.Equal(ProjectFormatStatus.Available, format.Status),
            () => Assert.Empty(format.Candidates),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_read_formas_json_through_the_tools_own_copy()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using());

        // Assert
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.Equal(Json, format.Identity),
            () => Assert.Equal([".json"], format.Extensions),
            () => Assert.True(format.IsBuiltIn),
            () => Assert.False(format.IsConfigured),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_tell_a_format_the_tool_carries_by_its_implementation_not_its_extension()
    {
        // Arrange — another implementation for '.json' is not Forma's, however its files are named.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Formats.CustomJsonFormat" } }""");

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(CustomJsonBackend()));

        // Assert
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
        var format = Choose(directory, LocaleBackendTestFactory.Using(CustomJsonBackend()));

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.AmbiguousLocaleFormat], format.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, format.Status),
            () => Assert.Null(format.Format),
            () => Assert.Equal([Json, CustomJson], format.Candidates));
    }

    [Fact]
    public void Should_report_a_project_resolving_two_formats_of_different_extensions()
    {
        // Arrange — the application registers one of them, and reads the files of the other through none.
        using var directory = new TempDirectory();

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(YamlBackend()));

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.AmbiguousLocaleFormat], format.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, format.Status),
            () => Assert.Null(format.Format),
            () => Assert.Equal([Json, Yaml], format.Candidates));
    }

    [Fact]
    public void Should_name_every_format_a_project_resolves_where_it_cannot_choose()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(YamlBackend()));

        // Assert
        var diagnostic = Assert.Single(format.Diagnostics);
        Assert.Multiple(
            () => Assert.Contains($"'{Yaml}'", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains($"'{Json}'", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Equal((1, 1), (diagnostic.Line, diagnostic.Column)));
    }

    [Fact]
    public void Should_count_no_file_as_a_locale_file_of_a_project_resolving_two_formats_of_different_extensions()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(YamlBackend()));

        // Assert
        Assert.Multiple(
            () => Assert.False(format.IsLocaleFile("he.json")),
            () => Assert.False(format.IsLocaleFile("he.yaml")));
    }

    [Fact]
    public void Should_count_a_file_each_format_names_as_a_locale_file_of_a_project_resolving_two()
    {
        // Arrange — whichever format the application registers, a file whose name ends with both extensions is one of its locale files.
        using var directory = new TempDirectory();

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(LocaleBackendTestFactory.Declaring("Vendor.Loc", "Vendor.Loc.LocJsonFormat", ".loc.json")));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, format.Status),
            () => Assert.True(format.IsLocaleFile("he.LOC.json")),
            () => Assert.False(format.IsLocaleFile("he.json")));
    }

    [Fact]
    public void Should_read_a_project_through_the_format_its_configuration_chooses()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Forma.Framework.Localization.Json.JsonLocaleFileFormat" } }""");

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(CustomJsonBackend()));

        // Assert
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.True(format.IsConfigured),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_count_only_the_files_of_the_chosen_formats_extension_as_locale_files()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Yaml.YamlFormat" } }""");

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(YamlBackend()));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(Yaml, format.Identity),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, format.Status),
            () => Assert.True(format.IsLocaleFile("he.YAML")),
            () => Assert.False(format.IsLocaleFile("he.json")),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_choose_between_two_assemblies_declaring_one_type_name_by_the_assembly_a_choice_names()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Formats.LocFormat, Vendor.Loc.Two" } }""");
        var compilation = LocaleBackendTestFactory.Using(
            LocaleBackendTestFactory.Declaring("Vendor.Loc.One", "Vendor.Formats.LocFormat", ".loc"),
            LocaleBackendTestFactory.Declaring("Vendor.Loc.Two", "Vendor.Formats.LocFormat", ".loc"));

        // Act
        var format = Choose(directory, compilation);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(new LocaleFormatIdentity("Vendor.Formats.LocFormat", "Vendor.Loc.Two"), format.Identity),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_report_a_choice_naming_a_type_two_assemblies_declare_without_its_assembly()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Formats.LocFormat" } }""");
        var compilation = LocaleBackendTestFactory.Using(
            LocaleBackendTestFactory.Declaring("Vendor.Loc.One", "Vendor.Formats.LocFormat", ".loc"),
            LocaleBackendTestFactory.Declaring("Vendor.Loc.Two", "Vendor.Formats.LocFormat", ".loc"));

        // Act
        var format = Choose(directory, compilation);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnresolvedFormatSelection, LintingCodes.AmbiguousLocaleFormat], format.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, format.Status));
    }

    [Fact]
    public void Should_report_a_choice_naming_no_format_the_project_resolves_at_the_choice()
    {
        // Arrange
        using var directory = new TempDirectory();
        var config = directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Yaml.YamlFormat" } }""");

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using());

        // Assert
        var diagnostic = Assert.Single(format.Diagnostics);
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
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Yaml.YamlFormat" } }""");

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using());

        // Assert
        Assert.Same(LocaleFormatTestFactory.Json, format.Format);
    }

    [Fact]
    public void Should_leave_a_choice_for_a_project_resolving_no_format_unapplied()
    {
        // Arrange — the project reads what its host registers, so a line choosing for it chooses nothing, which the configuration reports.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Yaml.YamlFormat" } }""");
        var configuration = new LintingConfiguration(directory.Root);

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(Project(directory, CompilationTestFactory.Building("Contoso.Widgets")));

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.True(format.IsBuiltIn),
            () => Assert.Equal([LintingCodes.StaleConfigurationEntry], configuration.GetDiagnostics().Codes()));
    }

    [Fact]
    public void Should_leave_a_project_whose_choice_names_a_format_unseen_without_its_restore_output_unread()
    {
        // Arrange — the choice may name the format of a package the run didn't restore.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Formats.PackageJsonFormat" } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, LocaleBackendTestFactory.Using()) with { IsRestored = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unseen, format.Status),
            () => Assert.Null(format.Format),
            () => Assert.False(format.IsLocaleFile("he.json")),
            () => Assert.Empty(configuration.GetDiagnostics()));
    }

    [Fact]
    public void Should_leave_a_project_resolving_no_format_whose_choice_is_unseen_unread()
    {
        // Arrange — the project's packages may resolve the format the line chooses, in place of the tool's.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Yaml.YamlFormat" } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, CompilationTestFactory.Building("Contoso.App")) with { IsRestored = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Unseen, format.Status),
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Empty(configuration.GetDiagnostics()));
    }

    [Fact]
    public void Should_leave_a_project_missing_a_reference_whose_choice_is_unseen_unread()
    {
        // Arrange — the reference the compilation lacks may declare the format the line chooses.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Contoso.Backend.BackendFormat" } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, LocaleBackendTestFactory.Using()) with { IsEveryReferenceRead = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unseen, format.Status),
            () => Assert.Empty(configuration.GetDiagnostics()));
    }

    [Fact]
    public void Should_leave_a_project_that_would_not_load_whose_choice_is_unseen_unread()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Formats.PackageJsonFormat" } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = new LoadedProject(Path.Combine(directory.Root, "App", "App.csproj"), null, false, false);

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Equal(ProjectFormatStatus.Unseen, format.Status);
    }

    [Fact]
    public void Should_read_a_project_it_cannot_see_whole_through_the_tools_format_where_its_choice_names_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Forma.Framework.Localization.Json.JsonLocaleFileFormat" } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, CompilationTestFactory.Building("Contoso.App")) with { IsRestored = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.True(format.IsBuiltIn),
            () => Assert.True(format.IsConfigured));
    }

    [Fact]
    public void Should_read_a_project_it_cannot_see_whole_through_the_tools_format_where_its_choice_names_it_beside_another()
    {
        // Arrange — the project's packages may resolve Forma's JSON beside the format the run sees.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Forma.Framework.Localization.Json.JsonLocaleFileFormat" } }""");
        var configuration = new LintingConfiguration(directory.Root);
        var project = Project(directory, LocaleBackendTestFactory.WithoutJson(LocaleBackendTestFactory.Using(YamlBackend()))) with { IsRestored = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, configuration).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.True(format.IsConfigured),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_read_a_project_it_cannot_see_whole_through_a_format_it_sees_where_its_choice_names_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Yaml.YamlFormat" } }""");
        var project = Project(directory, LocaleBackendTestFactory.Using(YamlBackend())) with { IsRestored = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(Yaml, format.Identity),
            () => Assert.True(format.IsConfigured),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_leave_a_project_it_cannot_see_whole_resolving_two_formats_unread_where_its_choice_names_one_it_can_not_see()
    {
        // Arrange — the missing reference may declare the format the choice names.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Po.PoFormat" } }""");
        var project = Project(directory, LocaleBackendTestFactory.Using(YamlBackend())) with { IsEveryReferenceRead = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Unseen, format.Status),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_report_a_choice_naming_a_type_two_assemblies_declare_in_a_project_it_can_not_see_whole()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Formats.LocFormat" } }""");
        var compilation = LocaleBackendTestFactory.Using(
            LocaleBackendTestFactory.Declaring("Vendor.Loc.One", "Vendor.Formats.LocFormat", ".loc"),
            LocaleBackendTestFactory.Declaring("Vendor.Loc.Two", "Vendor.Formats.LocFormat", ".loc"));
        var project = Project(directory, compilation) with { IsRestored = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Assert
        Assert.Equal([LintingCodes.UnresolvedFormatSelection, LintingCodes.AmbiguousLocaleFormat], format.Diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_a_project_missing_a_reference_choosing_nothing_unread()
    {
        // Arrange — the reference the compilation lacks may declare the format the application registers in place of Forma's JSON.
        using var directory = new TempDirectory();
        var project = Project(directory, LocaleBackendTestFactory.Using()) with { IsEveryReferenceRead = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Unseen, format.Status),
            () => Assert.False(format.IsConfigured),
            () => Assert.Null(format.Format),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_leave_a_project_resolving_no_format_loaded_without_its_restore_output_choosing_nothing_unread()
    {
        // Arrange — the project's packages may resolve a format in place of the tool's.
        using var directory = new TempDirectory();
        var project = Project(directory, CompilationTestFactory.Building("Contoso.App")) with { IsRestored = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Assert
        Assert.Equal(ProjectFormatStatus.Unseen, format.Status);
    }

    [Fact]
    public void Should_report_a_project_missing_a_reference_resolving_two_formats()
    {
        // Arrange — whatever else the missing reference declares, the project resolves the two the run sees.
        using var directory = new TempDirectory();
        var project = Project(directory, LocaleBackendTestFactory.Using(YamlBackend())) with { IsEveryReferenceRead = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.AmbiguousLocaleFormat], format.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, format.Status));
    }

    [Fact]
    public void Should_take_no_file_for_certain_in_a_project_missing_a_reference_resolving_two_formats()
    {
        // Arrange — the missing reference may declare the format the application registers, of another extension.
        using var directory = new TempDirectory();
        var project = Project(directory, LocaleBackendTestFactory.Using(CustomJsonBackend())) with { IsEveryReferenceRead = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Ambiguous, format.Status),
            () => Assert.False(format.IsLocaleFile("he.json")),
            () => Assert.True(format.MayBeLocaleFile("he.po")));
    }

    [Fact]
    public void Should_count_one_implementation_two_references_declare_for_two_extensions_as_one_format()
    {
        // Arrange
        using var directory = new TempDirectory();
        var yaml = YamlBackend();
        var compilation = LocaleBackendTestFactory.WithoutJson(LocaleBackendTestFactory.Using(
            yaml,
            LocaleBackendTestFactory.Redeclaring("Vendor.Yaml.Wrapper", yaml, "Vendor.Yaml.YamlFormat", ".yml")));

        // Act
        var format = Choose(directory, compilation);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([Yaml], format.Candidates),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, format.Status),
            () => Assert.Equal([".yaml", ".yml"], format.Extensions!.Order(StringComparer.Ordinal)),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_take_no_file_for_certain_where_one_format_is_declared_for_two_extensions_no_name_ends_with_both()
    {
        // Arrange — the format's own extension, which only loading it tells, is one of the two.
        using var directory = new TempDirectory();
        var yaml = YamlBackend();
        var compilation = LocaleBackendTestFactory.WithoutJson(LocaleBackendTestFactory.Using(
            yaml,
            LocaleBackendTestFactory.Redeclaring("Vendor.Yaml.Wrapper", yaml, "Vendor.Yaml.YamlFormat", ".yml")));

        // Act
        var format = Choose(directory, compilation);

        // Assert
        Assert.Multiple(
            () => Assert.False(format.IsLocaleFile("he.yaml")),
            () => Assert.True(format.MayBeLocaleFile("he.yml")));
    }

    [Fact]
    public void Should_choose_one_implementation_two_references_declare_for_two_extensions()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Vendor.Yaml.YamlFormat, Vendor.Yaml" } }""");
        var yaml = YamlBackend();
        var compilation = LocaleBackendTestFactory.Using(yaml, LocaleBackendTestFactory.Redeclaring("Vendor.Yaml.Wrapper", yaml, "Vendor.Yaml.YamlFormat", ".yml"));

        // Act
        var format = Choose(directory, compilation);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(Yaml, format.Identity),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_read_formas_json_through_the_tools_own_copy_whatever_extension_a_reference_declares_it_for()
    {
        // Arrange — the format's own extension is the one the runtime reads, whatever a reference declares it for.
        using var directory = new TempDirectory();
        var json = MetadataReference.CreateFromFile(typeof(JsonLocaleFileFormat).Assembly.Location);

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(LocaleBackendTestFactory.Redeclaring("Vendor.Json.Wrapper", json, "Forma.Framework.Localization.Json.JsonLocaleFileFormat", ".JSON")));

        // Assert
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.Equal([".json"], format.Extensions),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_take_a_file_any_format_names_for_one_a_project_resolving_two_may_read()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var format = Choose(directory, LocaleBackendTestFactory.Using(YamlBackend()));

        // Assert
        Assert.Multiple(
            () => Assert.True(format.MayBeLocaleFile("he.json")),
            () => Assert.True(format.MayBeLocaleFile("he.yaml")),
            () => Assert.False(format.MayBeLocaleFile("he.po")));
    }

    [Fact]
    public void Should_take_any_file_for_one_a_project_whose_format_the_run_can_not_see_may_read()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = Project(directory, LocaleBackendTestFactory.Using()) with { IsEveryReferenceRead = false };

        // Act
        var format = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Assert
        Assert.Multiple(
            () => Assert.True(format.MayBeLocaleFile("he.po")),
            () => Assert.False(format.IsLocaleFile("he.json")));
    }

    private static MetadataReference CustomJsonBackend()
        => LocaleBackendTestFactory.Declaring("Vendor.Formats", "Vendor.Formats.CustomJsonFormat", ".json");

    private static MetadataReference YamlBackend()
        => LocaleBackendTestFactory.Declaring("Vendor.Yaml", "Vendor.Yaml.YamlFormat", ".yaml");

    private static LoadedProject Project(TempDirectory directory, Compilation compilation)
        => new(Path.Combine(directory.Root, "App", "App.csproj"), compilation, false, false);

    private static ProjectFormat Choose(TempDirectory directory, Compilation compilation)
        => new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(Project(directory, compilation));
}
