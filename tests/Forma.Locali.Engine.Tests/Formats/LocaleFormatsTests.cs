namespace Forma.Locali.Tests.Formats;

using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

public sealed class LocaleFormatsTests
{
    private const string JsonType = "Forma.Framework.Localization.Json.JsonLocaleFileFormat";
    private static readonly LocaleFormatIdentity Json = new(JsonType, "Forma.Framework.Localization.Json");
    private static readonly LocaleFormatIdentity CustomJson = new("Vendor.Formats.CustomJsonFormat", "Vendor.Formats");
    private static readonly LocaleFormatIdentity Yaml = new("Vendor.Yaml.YamlFormat", "Vendor.Yaml");

    [Fact]
    public void Should_read_a_project_compiling_against_no_runtime_through_the_built_in_format()
    {
        // Arrange — a library referencing nothing of Forma's is read as a file no project owns is.
        var project = Project(CompilationTestFactory.Building("Contoso.Widgets"));

        // Act
        var formats = Resolve(project);

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.True(formats.IsKnown),
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.True(format.IsBuiltIn),
            () => Assert.Equal(ProjectFormatStatus.Available, format.Status),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_read_a_project_on_a_runtime_reading_json_alone_through_the_built_in_format()
    {
        // Arrange
        var project = Project(CompilationTestFactory.Building("Contoso.App")) with { LocalizationRuntime = Runtime("1.0.0-preview.31") };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, Assert.Single(formats.Formats).Format),
            () => Assert.True(formats.IsLocaleFile("he.json")));
    }

    [Fact]
    public void Should_take_no_file_for_a_locale_file_of_a_project_on_a_later_runtime_whose_build_gives_no_format()
    {
        // Arrange — the runtime reads only the formats the build records, and a build without Forma's targets records none.
        var project = Project(CompilationTestFactory.Building("Contoso.App")) with { LocalizationRuntime = Runtime("1.0.0-preview.32") };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.True(formats.IsKnown),
            () => Assert.Empty(formats.Formats),
            () => Assert.False(formats.MayBeLocaleFile("he.json")));
    }

    [Fact]
    public void Should_leave_a_project_whose_build_gives_no_format_and_whose_runtime_version_can_not_be_read_unseen()
    {
        // Arrange
        var project = Project(CompilationTestFactory.Building("Contoso.App")) with { LocalizationRuntime = Runtime(null) };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.False(formats.IsKnown),
            () => Assert.NotNull(formats.Problem),
            () => Assert.False(formats.IsLocaleFile("he.json")),
            () => Assert.True(formats.MayBeLocaleFile("he.po")));
    }

    [Fact]
    public void Should_leave_a_project_loaded_without_its_restore_output_unseen()
    {
        // Arrange
        var project = Project(LocaleBackendTestFactory.Using()) with { IsRestored = false };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.False(formats.IsKnown),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_leave_a_project_loaded_without_its_restore_output_unseen_whatever_its_build_answers()
    {
        // Arrange — a build without its restore output answers with the formats its project references bring, never those of its packages.
        var project = Project(LocaleBackendTestFactory.Using()) with
        {
            IsRestored = false,
            LocaleFileFormats = [new(".json", JsonType, IsOwn: false)],
            HasLocaleFileFormatsTarget = true,
        };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.False(formats.IsKnown),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_leave_a_project_whose_build_has_the_formats_target_and_gave_no_answer_unseen()
    {
        // Arrange — the target didn't succeed, as where a target before it failed, so the build said nothing of its formats.
        var project = Project(CompilationTestFactory.Building("Contoso.App")) with
        {
            LocalizationRuntime = Runtime("1.0.0-preview.32"),
            HasLocaleFileFormatsTarget = true,
        };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.False(formats.IsKnown),
            () => Assert.False(formats.IsLocaleFile("he.json")),
            () => Assert.True(formats.MayBeLocaleFile("he.json")));
    }

    [Fact]
    public void Should_name_the_error_of_a_build_whose_formats_target_gave_no_answer()
    {
        // Arrange — the build failed, so the target never said the formats.
        var project = Project(CompilationTestFactory.Building("Contoso.App")) with
        {
            LocalizationRuntime = Runtime("1.0.0-preview.32"),
            HasLocaleFileFormatsTarget = true,
            BuildError = "The format's assembly is missing.",
        };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Contains("couldn't say its formats: The format's assembly is missing", formats.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_leave_a_project_that_would_not_load_unseen()
    {
        // Arrange
        var project = new LoadedProject(Path.Combine(Path.GetTempPath(), "App", "App.csproj"), null, false, false);

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.False(formats.IsKnown);
    }

    [Fact]
    public void Should_read_a_project_the_run_builds_without_compiling_through_the_formats_its_references_declare()
    {
        // Arrange — an F# project is built for its formats, and its references are read for the attribute declaring each.
        var project = new LoadedProject(Path.Combine(Path.GetTempPath(), "App", "App.fsproj"), null, false, false)
        {
            ReferenceCompilation = LocaleBackendTestFactory.Using(YamlBackend()),
            LocaleFileFormats = [new(".yaml", Yaml.TypeName, IsOwn: false)],
        };

        // Act
        var formats = Resolve(project);

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.True(formats.IsKnown),
            () => Assert.Equal(Yaml, format.Identity),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, format.Status));
    }

    [Fact]
    public void Should_read_a_project_the_run_builds_without_compiling_on_a_runtime_reading_json_alone_through_the_built_in_format()
    {
        // Arrange
        var project = new LoadedProject(Path.Combine(Path.GetTempPath(), "App", "App.fsproj"), null, false, false)
        {
            ReferenceCompilation = LocaleBackendTestFactory.Using(),
            LocalizationRuntime = Runtime("1.0.0-preview.31"),
        };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.True(formats.IsKnown),
            () => Assert.Same(LocaleFormatTestFactory.Json, Assert.Single(formats.Formats).Format));
    }

    [Fact]
    public void Should_find_the_own_format_of_a_project_the_run_builds_without_compiling_in_the_assembly_its_build_writes()
    {
        // Arrange — the build writes the format's declaration into the project's own assembly, which the run doesn't compile.
        var project = new LoadedProject(Path.Combine(Path.GetTempPath(), "Backend", "Contoso.Backend.fsproj"), null, false, false)
        {
            ReferenceCompilation = LocaleBackendTestFactory.Using().WithAssemblyName("Contoso.Backend"),
            LocaleFileFormats = [new(".loc", "Contoso.Backend.LineFormat", IsOwn: true)],
        };

        // Act
        var format = Assert.Single(Resolve(project).Formats);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(new LocaleFormatIdentity("Contoso.Backend.LineFormat", "Contoso.Backend"), format.Identity),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, format.Status));
    }

    [Fact]
    public void Should_leave_a_project_the_run_builds_without_compiling_whose_formats_target_fails_unseen()
    {
        // Arrange
        var project = new LoadedProject(Path.Combine(Path.GetTempPath(), "App", "App.fsproj"), null, false, false)
        {
            ReferenceCompilation = LocaleBackendTestFactory.Using(),
            HasLocaleFileFormatsTarget = true,
        };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.False(formats.IsKnown);
    }

    [Fact]
    public void Should_read_formas_json_through_the_tools_own_copy_where_the_build_gives_it()
    {
        // Arrange
        var project = Project(LocaleBackendTestFactory.Using()) with { LocaleFileFormats = [new(".json", JsonType, IsOwn: false)] };

        // Act
        var formats = Resolve(project);

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Same(LocaleFormatTestFactory.Json, format.Format),
            () => Assert.Equal(Json, format.Identity),
            () => Assert.Equal(".json", format.Extension),
            () => Assert.True(format.IsBuiltIn),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_read_each_file_through_the_format_its_build_gives_for_its_extension()
    {
        // Arrange
        var project = Project(LocaleBackendTestFactory.Using(YamlBackend())) with
        {
            LocaleFileFormats = [new(".json", JsonType, IsOwn: false), new(".yaml", Yaml.TypeName, IsOwn: false)],
        };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([".json", ".yaml"], formats.Extensions),
            () => Assert.True(formats.FormatOf("he.json")!.IsBuiltIn),
            () => Assert.Equal(Yaml, formats.FormatOf("he.yaml")!.Identity),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, formats.FormatOf("he.yaml")!.Status),
            () => Assert.Null(formats.FormatOf("he.po")),
            () => Assert.Empty(formats.Diagnostics));
    }

    [Fact]
    public void Should_take_a_file_whose_extension_differs_in_case_from_its_formats_for_no_locale_file()
    {
        // Arrange — the build embeds a file whose name ends with a format's extension as written, whatever the file system matches.
        var project = Project(LocaleBackendTestFactory.Using()) with { LocaleFileFormats = [new(".json", JsonType, IsOwn: false)] };

        // Act
        var formats = Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.Null(formats.FormatOf("he.JSON")),
            () => Assert.False(formats.IsLocaleFile("he.JSON")),
            () => Assert.False(formats.MayBeLocaleFile("he.JSON")));
    }

    [Fact]
    public void Should_tell_a_format_the_tool_carries_by_its_implementation_not_its_extension()
    {
        // Arrange — another implementation for '.json' is not Forma's, however its files are named.
        var project = Project(LocaleBackendTestFactory.Using(CustomJsonBackend())) with { LocaleFileFormats = [new(".json", CustomJson.TypeName, IsOwn: false)] };

        // Act
        var format = Assert.Single(Resolve(project).Formats);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(CustomJson, format.Identity),
            () => Assert.False(format.IsBuiltIn),
            () => Assert.Null(format.Format),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, format.Status));
    }

    [Fact]
    public void Should_report_formas_json_declared_for_another_extension()
    {
        // Arrange — the runtime refuses a format whose extension isn't the one its build declares.
        var project = Project(LocaleBackendTestFactory.Using()) with { LocaleFileFormats = [new(".jsn", JsonType, IsOwn: false)] };

        // Act
        var formats = Resolve(project);

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], formats.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status),
            () => Assert.Null(format.Format),
            () => Assert.True(formats.IsLocaleFile("he.jsn")));
    }

    [Fact]
    public void Should_find_a_projects_own_format_in_its_own_assembly()
    {
        // Arrange — the project's file declares the format, and the build writes its declaration into the project's own assembly.
        var project = Project(CompilationTestFactory.Building("Contoso.Backend")) with { LocaleFileFormats = [new(".loc", "Contoso.Backend.LineFormat", IsOwn: true)] };

        // Act
        var format = Assert.Single(Resolve(project).Formats);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(new LocaleFormatIdentity("Contoso.Backend.LineFormat", "Contoso.Backend"), format.Identity),
            () => Assert.Equal(ProjectFormatStatus.NotCarried, format.Status));
    }

    [Fact]
    public void Should_leave_a_format_no_reference_declares_unavailable_with_no_diagnostic()
    {
        // Arrange — a reference the run didn't read may declare it.
        var project = Project(LocaleBackendTestFactory.Using()) with { LocaleFileFormats = [new(".po", "Vendor.Po.PoFormat", IsOwn: false)] };

        // Act
        var formats = Resolve(project);

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status),
            () => Assert.NotNull(format.Problem),
            () => Assert.Empty(formats.Diagnostics));
    }

    private static MetadataReference CustomJsonBackend()
        => LocaleBackendTestFactory.Declaring("Vendor.Formats", "Vendor.Formats.CustomJsonFormat", ".json");

    private static MetadataReference YamlBackend()
        => LocaleBackendTestFactory.Declaring("Vendor.Yaml", "Vendor.Yaml.YamlFormat", ".yaml");

    private static LocalizationRuntimeReference Runtime(string? version)
        => new(LocalizationRuntimeSource.Package, version);

    private static LoadedProject Project(Compilation compilation)
        => new(Path.Combine(Path.GetTempPath(), "App", "App.csproj"), compilation, false, false);

    private static ProjectFormats Resolve(LoadedProject project)
        => new LocaleFormats(LocaleFormatTestFactory.Json).Resolve(project);
}
