namespace Forma.Locali.Tests.Linting;

using Forma.Framework.Localization.Files;
using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class LintingServiceTests
{
    // The line backend's format, as a build referencing the backend gives it.
    private static readonly LocaleFileFormatItem LineFormatItem = new(".loc", "Contoso.Backend.LineFormat", IsOwn: false);

    // The formats of a library whose build gives Forma's JSON and the line backend's format, compiling without the backend, so it reads its
    // line files through no format of its own.
    private static readonly IReadOnlyList<LocaleFileFormatItem> LibraryFormats = [new(".json", "Forma.Framework.Localization.Json.JsonLocaleFileFormat", IsOwn: false), LineFormatItem];

    [Fact]
    public async Task Should_report_nothing_for_a_file_that_follows_the_schema()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);

        // Act
        var result = await LintingServiceTestFactory.Create(file).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_report_a_file_in_a_folder_of_locale_files_that_carries_no_marker()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unmarked);

        // Act
        var result = await LintingServiceTestFactory.Create(file).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingMarker], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_ignore_a_file_in_a_culture_folder_outside_any_folder_of_locale_files_that_carries_no_marker()
    {
        // Arrange — the build embeds a file outside a folder of locale files only where it carries the marker.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("wwwroot", "i18n", "he", "strings.json"), LocalizationFileFakeData.Unmarked);

        // Act
        var result = await LintingServiceTestFactory.Create(file).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_ignore_json_that_names_no_culture_and_carries_no_marker()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write("appsettings.json", """{ "Logging": { "Level": "Debug" } }""");

        // Act
        var result = await LintingServiceTestFactory.Create(file).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_search_a_directory_recursively()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write($"Nested/Deeper/.locales/{LocalizationFileFakeData.HebrewName}", LocalizationFileFakeData.Unmarked);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingMarker], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_ignore_build_output()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write($"bin/Debug/{LocalizationFileFakeData.HebrewName}", LocalizationFileFakeData.Unmarked);
        directory.Write($"obj/{LocalizationFileFakeData.HebrewName}", LocalizationFileFakeData.Unmarked);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_report_a_file_that_is_not_readable_json()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unreadable);

        // Act
        var result = await LintingServiceTestFactory.Create(file).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.InvalidJson], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_count_every_file_it_read()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);
        directory.Write("Nested/Other.he.json", LocalizationFileFakeData.Valid);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, result.FileCount);
    }

    [Fact]
    public async Task Should_order_diagnostics_by_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write("Second.he.json", LocalizationFileFakeData.Unmarked);
        directory.Write("First.he.json", LocalizationFileFakeData.Unmarked);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([.. result.Diagnostics.Paths().Order(StringComparer.Ordinal)], result.Diagnostics.Paths());
    }

    [Fact]
    public async Task Should_leave_a_warning_out_when_the_run_reports_errors_only()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.TrailingMarker);

        // Act
        var result = await LintingServiceTestFactory.Create(file).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal(1, result.SuppressedCount));
    }

    [Fact]
    public async Task Should_report_a_warning_when_the_run_reports_warnings()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.TrailingMarker);

        // Act
        var result = await LintingServiceTestFactory.Create(file, LintingSeverity.Warning)
            .RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.MarkerNotFirst], result.Diagnostics.Codes()),
            () => Assert.Equal(0, result.SuppressedCount));
    }

    [Fact]
    public async Task Should_leave_out_but_still_count_a_diagnostic_the_runs_own_configuration_ignores()
    {
        // Arrange — two sections word one key two ways, which the linting configuration says is meant.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "ignoreDiagnostics": { "Widget.he.json": ["LOC0113"] } }""");
        directory.Write("Widget.he.json", LocalizationFileFakeData.WithSections(("A", "Today", "היום"), ("B", "Today", "עכשיו")));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.DoesNotContain(LintingCodes.InconsistentLocalization, result.Diagnostics.Codes()),
            () => Assert.Equal(1, result.SuppressedCount),
            () => Assert.Equal(1, result.IgnoredCount));
    }

    [Fact]
    public async Task Should_tell_of_a_retired_rule_its_configuration_names_without_a_diagnostic_at_any_severity()
    {
        // Arrange — the configuration still names a rule Locali has retired, alongside one it reports.
        using var directory = new TempDirectory();
        var configuration = directory.Write(".locali.json", """{ "ignoreDiagnostics": { "Widget.he.json": ["LOC0113", "LOC0117"] } }""");
        directory.Write("Widget.he.json", LocalizationFileFakeData.WithSections(("A", "Today", "היום"), ("B", "Today", "עכשיו")));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal([(configuration, "LOC0117")], result.Obsolete.Select(notice => (notice.Path, notice.Message[1..8]))));
    }

    [Fact]
    public async Task Should_report_the_runs_own_configuration_as_malformed()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", "not json");
        directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MalformedConfiguration], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_report_an_empty_glob_and_finish_the_run()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "excludeFiles": [""], "ignoreDiagnostics": { "": ["LOC0113"] }, "localeSources": { "": ["pack"] } }""");
        directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.MalformedConfiguration, LintingCodes.MalformedConfiguration, LintingCodes.MalformedConfiguration], result.Diagnostics.Codes()),
            () => Assert.Equal(1, result.FileCount));
    }

    [Fact]
    public async Task Should_report_a_stale_glob_only_at_warning_severity()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "ignoreDiagnostics": { "Nowhere.he.json": ["LOC0113"] } }""");
        directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);

        // Act
        var errorsOnly = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);
        var warnings = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning)
            .RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(errorsOnly.Diagnostics),
            () => Assert.Equal([LintingCodes.StaleConfigurationEntry], warnings.Diagnostics.Codes()));
    }

    [Fact]
    public async Task Should_report_a_configuration_file_the_run_does_not_read()
    {
        // Arrange — the root's file is the one read, so the nested one's exclusion does not apply and the file itself is reported.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "excludeFiles": ["Fixtures/*"] }""");
        var nested = directory.Write(Path.Combine("Widgets", ".locali.json"), """{ "excludeFiles": ["*.he.json"] }""");
        directory.Write(Path.Combine("Fixtures", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unmarked);
        var file = directory.Write(Path.Combine("Widgets", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unmarked);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnreadConfiguration, LintingCodes.MissingMarker], result.Diagnostics.Codes().OrderBy(code => code.Id, StringComparer.Ordinal)),
            () => Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Path == file),
            () => Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Path == nested && diagnostic.Code == LintingCodes.UnreadConfiguration));
    }

    [Fact]
    public async Task Should_exclude_a_file_the_runs_own_configuration_names()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "excludeFiles": ["*.he.json"] }""");
        directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Unmarked);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal(0, result.FileCount));
    }

    [Fact]
    public async Task Should_report_an_embedded_config_marking_two_roots_and_finish_the_run()
    {
        // Arrange — a second config file among an assembly's files is refused for the whole assembly, and the misplaced one is reported where it sits.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var first = directory.Write(".locale.json", "{}");
        var second = directory.Write(Path.Combine("Pages", ".locale.json"), "{}");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string>
        {
            [Path.GetFullPath(first)] = "Scratch/.locale.json",
            [Path.GetFullPath(second)] = "Scratch/Pages/.locale.json",
            [Path.GetFullPath(file)] = "Scratch/Components/.locales/he.json",
        };
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: resourceNames));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics, candidate => candidate.Path == project);
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.MalformedLocaleConfig, LintingCodes.MalformedLocaleConfig], result.Diagnostics.Codes()),
            () => Assert.Contains(result.Diagnostics, candidate => candidate.Path == second),
            () => Assert.Contains(Path.GetFullPath(first), diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains(Path.GetFullPath(second), diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_locale_config_the_runtime_would_refuse()
    {
        // Arrange — the runtime's own config file sits among the locale files and is held to the runtime's rule.
        using var directory = new TempDirectory();
        var config = directory.Write(".locale.json", """{ "rootDir": "/strings" }""");

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MalformedLocaleConfig, diagnostic.Code),
            () => Assert.Equal(config, diagnostic.Path),
            () => Assert.Equal(1, diagnostic.Line),
            () => Assert.Contains("not a relative folder", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_a_locale_config_the_runtime_reads_alone()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locale.json", """{ "rootNamespace": "Contoso.Widgets", "paths": ["$RootDir/$AnchorName.$Culture$Extension"] }""");

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal(1, result.FileCount));
    }

    [Fact]
    public async Task Should_report_a_locale_config_beneath_the_projects_root()
    {
        // Arrange — the runtime reads a config embedded anywhere as the assembly's, so the one place it may sit is stated at lint time.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(Path.Combine("Components", ".locale.json"), "{}");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(config)] = "Scratch/Components/.locale.json" };
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: resourceNames));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MalformedLocaleConfig, diagnostic.Code),
            () => Assert.Equal(config, diagnostic.Path),
            () => Assert.Contains("'Components'", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains("Scratch.csproj", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_locale_config_in_a_hosts_folder()
    {
        // Arrange — the host's folder is copied beside the application rather than embedded, and the runtime reads no config from it.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(Path.Combine(".locales", "Contoso.Widgets", ".locale.json"), """{ "rootNamespace": "Contoso" }""");
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: new Dictionary<string, string>()));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MalformedLocaleConfig, diagnostic.Code),
            () => Assert.Equal(config, diagnostic.Path),
            () => Assert.Contains("host", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_locale_config_inside_a_locale_pack()
    {
        // Arrange — a pack's build embeds every JSON file beneath it, and the runtime reads no config from a pack, so the file is embedded and ignored.
        using var directory = new TempDirectory();
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(Path.Combine("Packs", ".locale.json"), """{ "rootNamespace": "Contoso" }""");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(config)] = ".locale.json" };
        var loader = new StubProjectLoader(new LoadedProject(pack, CompilationTestFactory.Building("Contoso.Widgets.Locales.Hebrew"), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MalformedLocaleConfig, diagnostic.Code),
            () => Assert.Equal(config, diagnostic.Path),
            () => Assert.Contains("A locale pack carries no config", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_locale_config_at_the_projects_root_that_the_project_does_not_embed()
    {
        // Arrange — the file sits where it belongs, but a project that embeds only some folders leaves it out of the assembly.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(".locale.json", "{}");
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: new Dictionary<string, string>()));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(config, diagnostic.Path),
            () => Assert.Contains("does not embed", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains("never reads it", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_an_entry_two_embedded_files_give_different_texts()
    {
        // Arrange — the config puts a second form in force beside the default, and one folder's file is written in both, worded apart.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(".locale.json", """{ "paths": ["$RootDir/$AnchorName/$LocalesDir/$Culture$Extension", "$RootDir/$AnchorName.$Culture$Extension"] }""");
        var first = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "היום"));
        var second = directory.Write("Components.he.json", LocalizationFileFakeData.WithSection("Widget", "Today", "עכשיו"));
        var resourceNames = new Dictionary<string, string>
        {
            [Path.GetFullPath(config)] = "Scratch/.locale.json",
            [Path.GetFullPath(first)] = "Scratch/Components/.locales/he.json",
            [Path.GetFullPath(second)] = "Scratch/Components.he.json",
        };
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: resourceNames));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert — the runtime keeps the text of the file whose name sorts last, so the other is the one set aside.
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.EntryConflict, diagnostic.Code),
            () => Assert.Equal(second, diagnostic.Path),
            () => Assert.Contains("'Today' different texts for 'Scratch.Components.Widget' in 'he'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_the_project_rules_silent_over_a_project_whose_files_go_unread()
    {
        // Arrange — the two files conflict, which only reading both through the project's format could show.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(".locale.json", """{ "paths": ["$RootDir/$AnchorName/$LocalesDir/$Culture$Extension", "$RootDir/$AnchorName.$Culture$Extension"] }""");
        var first = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "היום"));
        var second = directory.Write("Components.he.json", LocalizationFileFakeData.WithSection("Widget", "Today", "עכשיו"));
        var resourceNames = new Dictionary<string, string>
        {
            [Path.GetFullPath(config)] = "Scratch/.locale.json",
            [Path.GetFullPath(first)] = "Scratch/Components/.locales/he.json",
            [Path.GetFullPath(second)] = "Scratch/Components.he.json",
        };
        var loader = new StubProjectLoader(ReadingCustomJson(project, resourceNames));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingFormatAssembly], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_leave_a_key_of_a_type_whose_files_go_unread_alone()
    {
        // Arrange — the file the run cannot read may answer the key.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.json"), LocalizationFileFakeData.Valid);
        var source = directory.Write("Page.cs", """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Page> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", source).AddReferences(LocaleBackendTestFactory.Declaring("Vendor.Formats", "Vendor.Formats.CustomJsonFormat", ".json"));
        var loader = new StubProjectLoader(new LoadedProject(project, app, false, false) { LocaleFileFormats = [new(".json", "Vendor.Formats.CustomJsonFormat", IsOwn: false)] });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingFormatAssembly], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_leave_a_key_of_a_project_reading_a_format_the_tool_does_not_carry_alone()
    {
        // Arrange — the file of the format its build gives may answer the key, and the runtime reads the JSON file through none. The backend has no runtime assembly, so it stays unread.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.json"), LocalizationFileFakeData.Valid);
        directory.Write(Path.Combine(".locales", "Page.he.yaml"), "Tomorrow: Machar");
        var source = directory.Write("Page.cs", """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Page> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", source).AddReferences(YamlBackend());
        var loader = new StubProjectLoader(new LoadedProject(project, app, false, false) { LocaleFileFormats = [new(".yaml", "Vendor.Yaml.YamlFormat", IsOwn: false)] });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingFormatAssembly], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_read_each_file_of_a_project_through_the_format_its_extension_names()
    {
        // Arrange — the runtime reads the '.json' file through Forma's JSON beside the '.yaml' format, which reads no file, so it isn't loaded.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Unreadable);
        var compilation = CompilationTestFactory.Referencing("Scratch", [YamlBackend()], "namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.InvalidJson], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_hold_a_lookup_a_file_of_a_format_the_run_can_not_load_may_answer_inconclusive()
    {
        // Arrange — the run reads the '.json' file and leaves the '.loc' file unread, since the line backend was never built.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.json"), LocalizationFileFakeData.ForCulture("he", "Today", "היום"));
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Tomorrow=Machar"));
        var backend = CompilationTestFactory.Referencing("Contoso.Backend", [], LocaleBackendTestFactory.LineBackend()).ToMetadataReference();
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)).AddReferences(backend);
        var loader = new StubProjectLoader(new LoadedProject(project, app, false, false) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, LocalizationRuntime.Version) });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.MissingFormatAssembly], result.Diagnostics.Codes()),
            () => Assert.Equal([(project, LintingCodes.MissingLocalization, InconclusiveReason.UnreadFiles)], result.Inconclusive.Select(finding => (finding.Project, finding.Diagnostic.Code, finding.Reason))));
    }

    [Fact]
    public async Task Should_read_no_file_of_a_project_on_a_later_runtime_whose_build_gives_no_format()
    {
        // Arrange — the runtime reads only the formats the build records, and a build without them records none.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Unreadable);
        var compilation = CompilationTestFactory.Building("Scratch", "namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, "1.0.0-preview.32") });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.InvalidJson);
    }

    [Fact]
    public async Task Should_leave_a_file_of_an_extension_its_project_resolves_no_format_for_unread()
    {
        // Arrange — the project's runtime reads only '.yaml' files, so a '.json' file is none of its locale files. The backend reads no file, so it isn't loaded.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Unreadable);
        var compilation = LocaleBackendTestFactory.WithoutJson(CompilationTestFactory.Referencing("Scratch", [YamlBackend()], "namespace Scratch.Components; public sealed class Widget;"));
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_leave_the_files_of_a_project_loaded_without_its_restore_output_unread()
    {
        // Arrange — the project's build couldn't say its formats without its restore output.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Unreadable);
        var compilation = CompilationTestFactory.Building("Scratch", "namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false) { IsRestored = false });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.InvalidJson);
    }

    [Fact]
    public async Task Should_read_a_file_through_the_format_its_project_loads()
    {
        // Arrange — the backend reads name=value lines from its .json files, which Forma's JSON would refuse.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Components", ".locales", "he.json"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;\nSave=Shmor");
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend(extension: ".json", declaredExtension: ".json"));
        var loader = new StubProjectLoader(new LoadedProject(project, LocaleBackendTestFactory.WithoutJson(LocaleBackendTestFactory.Using(backend)), false, false)
        {
            LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, LocalizationRuntime.Version),
        });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.InvalidJson);
    }

    [Fact]
    public async Task Should_read_a_file_of_the_extension_of_the_format_its_project_loads()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.loc"), "not a line");
        var loader = new StubProjectLoader(LineProject(project, LocaleBackendTestFactory.Using()));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Path == file);
    }

    [Fact]
    public async Task Should_report_a_file_the_format_its_project_loads_throws_inspecting()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine(".locales", "Page.he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;\nTomorrow=Machar");
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend(inspecting: ThrowsNotHere));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.UnusableLocaleFormat && diagnostic.Path == file);
    }

    [Fact]
    public async Task Should_report_a_file_the_format_its_project_loads_throws_reading()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine(".locales", "Page.he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;\nTomorrow=Machar");
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend(reading: ThrowsNotHere));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Single(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.UnusableLocaleFormat && diagnostic.Path == file);
    }

    [Fact]
    public async Task Should_leave_a_file_the_format_its_project_loads_throws_inspecting_unreported_where_the_projects_core_version_can_not_be_read()
    {
        // Arrange — the failure may be the version difference the run can't see.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;");
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend(inspecting: ThrowsNotHere));
        var loaded = LineProject(project, LocaleBackendTestFactory.Using(), backend) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null) };

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, new StubProjectLoader(loaded)).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.UnusableLocaleFormat);
    }

    [Fact]
    public async Task Should_leave_a_file_claiming_to_be_no_locale_file_the_format_its_project_loads_throws_inspecting_alone()
    {
        // Arrange — the file sits outside the folder of locale files, names no culture and carries no marker, so the runtime never reads it.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Docs", "notes.loc"), "just some notes");
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend(inspecting: ThrowsNotHere));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Theory]
    [InlineData("Contoso.Backend.NoInspection", "", "return null!;")]
    [InlineData("Contoso.Backend.NoMembers", "", "return new LocaleFileInspection(null!, [], true, LocaleFileAcceptance.Accepted, null);")]
    [InlineData("Contoso.Backend.NoRoot", "return new LocaleFile(null!);", "")]
    public async Task Should_report_a_file_the_format_its_project_loads_returns_what_can_not_be_read_for(string assemblyName, string reading, string inspecting)
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Tomorrow=Machar"));
        var backend = LocaleBackendTestFactory.Shared(assemblyName, LocaleBackendTestFactory.LineBackend(reading: reading, inspecting: inspecting));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal((LintingCodes.UnusableLocaleFormat, file), (diagnostic.Code, diagnostic.Path));
    }

    [Fact]
    public async Task Should_hold_a_lookup_a_file_the_format_throws_reading_may_answer_inconclusive()
    {
        // Arrange — the throwing file may hold the entry the other file leaves out.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        directory.Write(Path.Combine(".locales", "he", "Page.loc"), LineFile("he", "Tomorrow=Machar"));
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.HeFolder", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("he/Page.loc")));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], result.Diagnostics.Codes()),
            () => Assert.Equal([(project, LintingCodes.MissingLocalization, InconclusiveReason.UnreadFiles)], result.Inconclusive.Select(finding => (finding.Project, finding.Diagnostic.Code, finding.Reason))));
    }

    [Fact]
    public async Task Should_report_the_format_a_project_reads_its_files_through_with_the_files_it_read()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Referenced(), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = Assert.Single(result.Formats);
        Assert.Multiple(
            () => Assert.Equal((project, ".json", ProjectFormatStatus.Available, true, false), (report.Project, report.Extension, report.Status, report.IsBuiltIn, report.IsNotice)),
            () => Assert.Equal([file], report.ReadFiles),
            () => Assert.Empty(report.UnreadFiles),
            () => Assert.NotNull(report.LocaliVersion),
            () => Assert.Equal(report.LocaliVersion, report.ResolvedVersion));
    }

    [Fact]
    public async Task Should_report_the_version_of_the_format_a_project_whose_code_the_run_does_not_read_resolves()
    {
        // Arrange — the run compiles an F# project's references without its code.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.fsproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, null, false, false) { ReferenceCompilation = CompilationTestFactory.Referenced() });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = Assert.Single(result.Formats);
        Assert.Multiple(
            () => Assert.NotNull(report.ResolvedVersion),
            () => Assert.Equal(report.LocaliVersion, report.ResolvedVersion));
    }

    [Fact]
    public async Task Should_report_each_format_a_project_reads_through_with_the_files_it_read_through_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var json = directory.Write(Path.Combine(".locales", "Page.he.json"), LocalizationFileFakeData.Valid);
        var line = directory.Write(Path.Combine(".locales", "Page.fr.loc"), LineFile("fr", "Tomorrow=Demain"));
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)).AddReferences(LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend()));
        var loader = new StubProjectLoader(new LoadedProject(project, app, false, false) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, LocalizationRuntime.Version) });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [(".json", true, json), (".loc", false, line)],
            result.Formats.OrderBy(report => report.Extension, StringComparer.Ordinal).Select(report => (report.Extension, report.IsBuiltIn, Assert.Single(report.ReadFiles))));
    }
    [Fact]
    public async Task Should_report_the_files_a_format_the_run_can_not_use_leaves_unread_with_why()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine(".locales", "he.yaml"), "Tomorrow: Machar");
        var app = LocaleBackendTestFactory.WithoutJson(CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory))).AddReferences(YamlBackend());
        var loader = new StubProjectLoader(new LoadedProject(project, app, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = Assert.Single(result.Formats);
        var unread = Assert.Single(report.UnreadFiles);
        Assert.Multiple(
            () => Assert.Equal((ProjectFormatStatus.Unavailable, false, 0), (report.Status, report.IsNotice, report.ReadFiles.Count)),
            () => Assert.Equal(file, unread.Path),
            () => Assert.Contains("has no runtime assembly", unread.Reason, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_file_the_format_throws_reading_as_unread_with_why()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var hebrew = directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Tomorrow=Machar"));
        var french = directory.Write(Path.Combine(".locales", "Page.fr.loc"), LineFile("fr", "Tomorrow=Demain"));
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.French", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("Page.fr.loc")));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = Assert.Single(result.Formats);
        var unread = Assert.Single(report.UnreadFiles);
        Assert.Multiple(
            () => Assert.Equal([hebrew], report.ReadFiles),
            () => Assert.Equal(french, unread.Path),
            () => Assert.Contains("reading it throws", unread.Reason, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_hold_a_format_the_run_leaves_unread_with_no_diagnostic_saying_so_a_notice()
    {
        // Arrange — the project takes another version of the core, so its backend isn't run.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Tomorrow=Machar"));
        var loaded = LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory))) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "0.0.1") };

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, new StubProjectLoader(loaded)).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = Assert.Single(result.Formats);
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal((ProjectFormatStatus.Unavailable, true, 1), (report.Status, report.IsNotice, report.UnreadFiles.Count)),
            () => Assert.Contains("another version", report.Problem, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_a_format_the_run_can_not_use_without_a_notice_where_it_leaves_no_file_unread()
    {
        // Arrange — the project takes another version of the core and has no locale file to leave unread, so no file needs its format loaded.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loaded = LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory))) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "0.0.1") };

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, new StubProjectLoader(loaded)).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = Assert.Single(result.Formats);
        Assert.Equal((ProjectFormatStatus.NotCarried, false), (report.Status, report.IsNotice));
    }
    [Fact]
    public async Task Should_report_a_library_read_through_an_applications_format_under_the_application()
    {
        // Arrange
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.loc", LineFile("he", "Tomorrow=Machar")));
        var app = LineApplication(directory, "Contoso.App", library);
        var loader = new StubProjectLoader(libraryProject, app);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = Assert.Single(result.Formats, report => report.Project == libraryProject.Path);
        Assert.Multiple(
            () => Assert.Equal([app.Path], report.Applications),
            () => Assert.Equal((".loc", false), (report.Extension, report.IsBuiltIn)),
            () => Assert.Single(report.ReadFiles));
    }

    [Fact]
    public async Task Should_report_a_lookup_no_file_the_format_throws_reading_could_answer()
    {
        // Arrange — the throwing file is French, which no Hebrew reader of Page reads.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        directory.Write(Path.Combine(".locales", "Page.fr.loc"), LineFile("fr", "Tomorrow=Demain"));
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.French", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("Page.fr.loc")));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat, LintingCodes.MissingLocalization], result.Diagnostics.Codes().OrderBy(code => code.Id)),
            () => Assert.Empty(result.Inconclusive));
    }

    [Fact]
    public async Task Should_hold_a_type_a_file_the_format_throws_reading_may_localize_inconclusive()
    {
        // Arrange — Page has no entries in the Hebrew the assembly carries, and the throwing file may give it some.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Other.he.loc"), LineFile("he", "Today=Hayom"));
        directory.Write(Path.Combine(".locales", "Page.fr.loc"), LineFile("fr", "Tomorrow=Demain"));
        directory.Write("Other.cs", "namespace Contoso.App; public sealed class Other;");
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.French", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("Page.fr.loc")));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory), Path.Combine(directory.Root, "Other.cs")), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], result.Diagnostics.Codes()),
            () => Assert.Equal([LintingCodes.UnlocalizedType], result.Inconclusive.Select(finding => finding.Diagnostic.Code)));
    }

    [Fact]
    public async Task Should_hold_a_culture_a_file_the_format_throws_reading_may_localize_a_type_in_inconclusive()
    {
        // Arrange — the throwing file may localize Page in Spanish, which another file of the assembly carries for Other, as Hebrew is.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Tomorrow=Machar"));
        directory.Write(Path.Combine(".locales", "Page.es.loc"), LineFile("es", "Tomorrow=Manana"));
        directory.Write(Path.Combine(".locales", "Other.es.loc"), LineFile("es", "Today=Hoy"));
        directory.Write(Path.Combine(".locales", "Other.he.loc"), LineFile("he", "Today=Hayom"));
        directory.Write("Other.cs", "namespace Contoso.App; public sealed class Other;");
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.Spanish", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("Page.es.loc")));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory), Path.Combine(directory.Root, "Other.cs")), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], result.Diagnostics.Codes()),
            () => Assert.Equal([LintingCodes.MissingCultureCoverage], result.Inconclusive.Select(finding => finding.Diagnostic.Code)));
    }

    [Fact]
    public async Task Should_hold_a_lookup_a_file_the_format_throws_reading_may_answer_inconclusive_where_the_projects_core_version_can_not_be_read()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        directory.Write(Path.Combine(".locales", "he", "Page.loc"), LineFile("he", "Tomorrow=Machar"));
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.HeFolder", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("he/Page.loc")));
        var loaded = LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null) };

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, new StubProjectLoader(loaded)).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal([LintingCodes.MissingLocalization], result.Inconclusive.Select(finding => finding.Diagnostic.Code)));
    }

    [Fact]
    public async Task Should_hold_a_lookup_a_pack_file_the_format_throws_reading_may_answer_inconclusive()
    {
        // Arrange — the application reads the pack through its own format, which throws reading the pack's file.
        using var directory = new TempDirectory();
        var (pack, packProject) = LinePack(directory);
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.Packs", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("Contoso.App/Page.he.loc")));
        var loader = new StubProjectLoader(packProject, LineProject(directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />"""), Application("Contoso.App", pack, WritePage(directory), WritePackRecord(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], result.Diagnostics.Codes()),
            () => Assert.Equal([LintingCodes.MissingLocalization], result.Inconclusive.Select(finding => finding.Diagnostic.Code)));
    }

    [Fact]
    public async Task Should_report_a_library_lookup_the_application_reading_it_finds_no_entry_for()
    {
        // Arrange — the application reads the library's files through its own format, to which a .json file is no locale file.
        using var directory = new TempDirectory();
        var (library, libraryProject, source) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר")), ("Widget.he.loc", LineFile("he", "Today=Hayom")));
        var loader = new StubProjectLoader(libraryProject, LineApplication(directory, "Contoso.App", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal((LintingCodes.MissingLocalization, source), (diagnostic.Code, diagnostic.Path));
    }

    [Fact]
    public async Task Should_leave_a_library_lookup_the_application_reading_it_finds_an_entry_for_alone()
    {
        // Arrange — the library's own reading, through Forma's JSON, would find no entry.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום")), ("Widget.he.loc", LineFile("he", "Tomorrow=Machar")));
        var loader = new StubProjectLoader(libraryProject, LineApplication(directory, "Contoso.App", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_name_the_applications_a_library_finding_holds_in_where_it_holds_in_only_some()
    {
        // Arrange — one application reads the library through Forma's JSON and finds the entry, the other through its own format.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר")), ("Widget.he.loc", LineFile("he", "Today=Hayom")));
        var loader = new StubProjectLoader(libraryProject, LineApplication(directory, "Contoso.App", library), JsonApplication(directory, "Contoso.Site", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MissingLocalization, diagnostic.Code),
            () => Assert.EndsWith(" This holds for 'Contoso.App'.", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_library_finding_every_reading_holds_in_once_without_naming_applications()
    {
        // Arrange — each reading finds the library localizing Gadget alone in Spanish, so Widget has no entries there.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Gadget.es.json", LocalizationFileFakeData.ForCulture("es", "Today", "hoy")), ("Gadget.es.loc", LineFile("es", "Today=hoy")));
        var loader = new StubProjectLoader(libraryProject, LineApplication(directory, "Contoso.App", library), JsonApplication(directory, "Contoso.Site", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.UnlocalizedType, diagnostic.Code),
            () => Assert.DoesNotContain("This holds for", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_read_a_library_only_a_test_project_references_through_its_own_format()
    {
        // Arrange — a test project's format speaks for no application's runtime.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום")), ("Widget.he.loc", LineFile("he", "Tomorrow=Machar")));
        var loader = new StubProjectLoader(libraryProject with { LocaleFileFormats = null }, LineApplication(directory, "Contoso.Tests", library) with { IsTestProject = true });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingLocalization], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_leave_a_library_file_of_a_format_its_own_build_lacks_out_of_the_applications_reading()
    {
        // Arrange — the library's build gives Forma's JSON alone, and neither embeds nor copies the '.loc' file, so no application gets it.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.loc", "not a line"));
        var file = Path.Combine(directory.Root, "Widgets", ".locales", "Widget.he.loc");
        var loader = new StubProjectLoader(
            libraryProject with { EmbeddedResourceNames = new Dictionary<string, string>(), CopiedFiles = new HashSet<string>(), LocaleFileFormats = [LibraryFormats[0]] },
            LineApplication(directory, "Contoso.App", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Path == file),
            () => Assert.DoesNotContain(file, result.Formats.SelectMany(report => report.ReadFiles.Concat(report.UnreadFiles.Select(unread => unread.Path)))));
    }

    [Fact]
    public async Task Should_read_a_library_file_its_build_embeds_by_name_through_the_application_whatever_the_librarys_own_formats()
    {
        // Arrange — the library's build gives Forma's JSON alone, and embeds the '.loc' file as a resource it names, which the application
        // reads through its own format.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory);
        var file = directory.Write(Path.Combine("Widgets", "Resources", "Widget.he.loc"), "not a line");
        var embedding = libraryProject with
        {
            EmbeddedResourceNames = new Dictionary<string, string> { [file] = "Contoso.Widgets/Resources/Widget.he.loc" },
            CopiedFiles = new HashSet<string>(),
            LocaleFileFormats = [LibraryFormats[0]],
        };
        var loader = new StubProjectLoader(embedding, LineApplication(directory, "Contoso.App", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Path == file);
    }

    [Fact]
    public async Task Should_leave_a_library_file_its_build_compiles_into_a_resource_out_of_the_applications_reading()
    {
        // Arrange — the library's build names the '.loc' file as a resource and compiles it first, as the SDK compiles a RESX file, so no
        // format reads it as written.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory);
        var file = directory.Write(Path.Combine("Widgets", "Resources", "Widget.he.loc"), "not a line");
        var compiling = libraryProject with
        {
            EmbeddedResourceNames = new Dictionary<string, string> { [file] = "Contoso.Widgets.Resources.Widget.he.resources" },
            CompiledResources = new HashSet<string> { file },
            CopiedFiles = new HashSet<string>(),
            LocaleFileFormats = [LibraryFormats[0]],
        };
        var loader = new StubProjectLoader(compiling, LineApplication(directory, "Contoso.App", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Path == file),
            () => Assert.DoesNotContain(file, result.Formats.SelectMany(report => report.ReadFiles.Concat(report.UnreadFiles.Select(unread => unread.Path)))));
    }

    [Fact]
    public async Task Should_leave_a_file_of_the_applications_own_format_its_build_compiles_into_a_resource_unread()
    {
        // Arrange — the application reads '.loc' files, and its build compiles this one into a resource, as the SDK compiles a designer's
        // RESX file beside RESX locale files.
        using var directory = new TempDirectory();
        var (library, _, _) = LibraryProject(directory);
        var file = directory.Write(Path.Combine("Contoso.App", "Properties", "Resources.he.loc"), "not a line");
        var application = LineApplication(directory, "Contoso.App", library) with
        {
            EmbeddedResourceNames = new Dictionary<string, string> { [file] = "Contoso.App.Properties.Resources.he.resources" },
            CompiledResources = new HashSet<string> { file },
            CopiedFiles = new HashSet<string>(),
            LocaleFileFormats = [LineFormatItem with { IsOwn = true }],
        };
        var loader = new StubProjectLoader(application);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Path == file),
            () => Assert.DoesNotContain(file, result.Formats.SelectMany(report => report.ReadFiles.Concat(report.UnreadFiles.Select(unread => unread.Path)))));
    }

    [Fact]
    public async Task Should_list_a_library_file_its_build_copies_beside_the_application_unread_in_the_applications_reading()
    {
        // Arrange — the library's build gives Forma's JSON alone and copies the '.loc' file beside the application, where the host's folder
        // may read it as the host's own.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.loc", "not a line"));
        var file = Path.Combine(directory.Root, "Widgets", ".locales", "Widget.he.loc");
        var loader = new StubProjectLoader(
            libraryProject with { EmbeddedResourceNames = new Dictionary<string, string>(), CopiedFiles = new HashSet<string> { file }, LocaleFileFormats = [LibraryFormats[0]] },
            LineApplication(directory, "Contoso.App", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var unread = Assert.Single(result.Formats.SelectMany(report => report.UnreadFiles), unread => unread.Path == file);
        Assert.Multiple(
            () => Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Path == file),
            () => Assert.Contains("copies it beside the application", unread.Reason, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_list_a_library_file_of_a_format_its_own_build_lacks_unread_where_the_run_did_not_read_the_librarys_items()
    {
        // Arrange — the library's build gives Forma's JSON alone, and the run read none of its items, so it can't tell whether it hands the
        // '.loc' file to the application.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.loc", "not a line"));
        var file = Path.Combine(directory.Root, "Widgets", ".locales", "Widget.he.loc");
        var loader = new StubProjectLoader(libraryProject with { LocaleFileFormats = [LibraryFormats[0]] }, LineApplication(directory, "Contoso.App", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var unread = Assert.Single(result.Formats.SelectMany(report => report.UnreadFiles), unread => unread.Path == file);
        Assert.Multiple(
            () => Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Path == file),
            () => Assert.Contains("didn't read its project's items", unread.Reason, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_read_a_library_the_run_builds_without_compiling_through_the_application_referencing_it()
    {
        // Arrange — the F# library embeds a JSON file that doesn't read, which its own format would report, and the application reading
        // it reads '.loc' files alone.
        using var directory = new TempDirectory();
        var path = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.fsproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Unreadable);
        var references = LocaleBackendTestFactory.Using().WithAssemblyName("Contoso.Widgets");
        var library = new LoadedProject(path, null, false, false, EmbeddedResourceNames: new Dictionary<string, string> { [file] = "Contoso.Widgets/Widget.he.json" })
        {
            ReferenceCompilation = references,
            LocaleFileFormats = [LibraryFormats[0]],
            CopiedFiles = new HashSet<string>(),
        };
        var loader = new StubProjectLoader(library, LineApplication(directory, "Contoso.App", references));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Path == file);
    }

    [Fact]
    public async Task Should_leave_a_lookup_of_a_library_whose_build_can_not_say_its_formats_unchecked_in_the_applications_reading()
    {
        // Arrange — the library was loaded without its restore output, so the run can't tell which of its files its build embeds, and the
        // application looks up a key of the library's type that its file leaves out.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום")));
        var page = directory.Write(Path.Combine("Contoso.App", "Page.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Contoso.Widgets.Widget> L { get; } = default!;

                public void Show() => _ = L["Yesterday"];
            }
            """);
        var application = new LoadedProject(directory.Write(Path.Combine("Contoso.App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), Application("Contoso.App", library, page), false, false);
        var loader = new StubProjectLoader(libraryProject with { IsRestored = false, LocaleFileFormats = null }, application);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.DoesNotContain(LintingCodes.MissingLocalization, result.Diagnostics.Codes()),
            () => Assert.Contains(result.Coverage.UncheckedLookups, entry => entry.Path == page && entry.Reasons.SequenceEqual(["unavailableFormat"])));
    }

    [Fact]
    public async Task Should_count_a_project_whose_formats_the_run_can_not_tell_a_notice_only_where_its_own_reach_leaves_a_file_unread()
    {
        // Arrange — neither project loaded, so neither build said its formats, and only the first has a locale file to leave unread.
        using var directory = new TempDirectory();
        var first = directory.Write(Path.Combine("First", "First.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("First", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);
        var second = directory.Write(Path.Combine("Second", "Second.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(new LoadedProject(first, null, false, false), new LoadedProject(second, null, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([first], result.Formats.Where(report => report.IsNotice).Select(report => report.Project));
    }

    [Fact]
    public async Task Should_read_a_library_file_through_the_format_of_the_application_referencing_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.loc", "not a line"));
        var loader = new StubProjectLoader(libraryProject, LineApplication(directory, "Contoso.App", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Path == Path.Combine(directory.Root, "Widgets", ".locales", "Widget.he.loc"));
    }

    [Fact]
    public async Task Should_name_the_applications_a_library_file_finding_holds_in_where_it_holds_in_only_some()
    {
        // Arrange — the application reading through its own format takes the .json file for no locale file.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.json", "{"));
        var loader = new StubProjectLoader(libraryProject, LineApplication(directory, "Contoso.App", library), JsonApplication(directory, "Contoso.Site", library));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics, diagnostic => diagnostic.Path == Path.Combine(directory.Root, "Widgets", ".locales", "Widget.he.json"));
        Assert.EndsWith(" This holds for 'Contoso.Site'.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Should_read_a_library_through_the_format_of_a_project_reading_it_on_its_own()
    {
        // Arrange — no application references either, so the gallery reads the library through its own format, and the library itself
        // through Forma's JSON, which finds the entry.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר")), ("Widget.he.loc", LineFile("he", "Today=Hayom")));
        var source = directory.Write(Path.Combine("Gallery", "Showcase.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.Gallery;

            public sealed class Showcase
            {
                private IStringLocale<Contoso.Widgets.Widget> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);
        var gallery = CompilationTestFactory.ReferencedFiles("Contoso.Gallery", source).AddReferences(CompilationTestFactory.MetadataOf(library));
        var loader = new StubProjectLoader(libraryProject, LineProject(directory.Write(Path.Combine("Gallery", "Contoso.Gallery.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), gallery));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal((LintingCodes.MissingLocalization, source), (diagnostic.Code, diagnostic.Path));
    }

    [Fact]
    public async Task Should_read_a_pack_through_the_format_of_the_application_referencing_it()
    {
        // Arrange — the pack resolves no format of its own, and its file answers the key the application's own file leaves out.
        using var directory = new TempDirectory();
        var (pack, packProject) = LinePack(directory);
        var app = Application("Contoso.App", pack, WritePage(directory), WritePackRecord(directory));
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        var loader = new StubProjectLoader(packProject, LineProject(directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />"""), app));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_hold_a_key_a_pack_the_application_does_not_reference_may_answer_inconclusive()
    {
        // Arrange — the pack is read through Forma's JSON alone, and a run that hosted it beside the application would read its file.
        using var directory = new TempDirectory();
        var (_, packProject) = LinePack(directory);
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        var app = Application("Contoso.App", CompilationTestFactory.Referenced(), WritePage(directory));
        var loader = new StubProjectLoader(packProject, LineProject(directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />"""), app));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingLocalization),
            () => Assert.Contains(result.Inconclusive, finding => finding.Diagnostic.Code == LintingCodes.MissingLocalization && finding.Reason == InconclusiveReason.UnreadFiles));
    }

    [Fact]
    public async Task Should_list_a_file_of_a_pack_the_application_does_not_reference_unread_under_the_project_it_names()
    {
        // Arrange
        using var directory = new TempDirectory();
        var (_, packProject) = LinePack(directory);
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(packProject, LineProject(project, Application("Contoso.App", CompilationTestFactory.Referenced(), WritePage(directory))));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var unread = Assert.Single(Assert.Single(result.Formats, report => report.Project == project).UnreadFiles);
        Assert.Multiple(
            () => Assert.Equal(Path.Combine(directory.Root, "Packs", "Contoso.App", "Page.he.loc"), unread.Path),
            () => Assert.Contains("doesn't reference its pack, 'Contoso.App.Locales.Hebrew.csproj'", unread.Reason, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_list_a_file_of_a_pack_the_application_does_not_reference_unread_where_its_build_records_no_format()
    {
        // Arrange — the application's build records no format, and its code may still give it one that reads the pack.
        using var directory = new TempDirectory();
        var (_, packProject) = LinePack(directory);
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var application = LineProject(project, Application("Contoso.App", CompilationTestFactory.Referenced(), WritePage(directory))) with { LocaleFileFormats = [] };
        var loader = new StubProjectLoader(packProject, application);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var report = Assert.Single(result.Formats, report => report.Project == project);
        var unread = Assert.Single(report.UnreadFiles);
        Assert.Multiple(
            () => Assert.Equal((null, null, ProjectFormatStatus.Unavailable, false), (report.Identity, report.Extension, report.Status, report.IsNotice)),
            () => Assert.Equal(Path.Combine(directory.Root, "Packs", "Contoso.App", "Page.he.loc"), unread.Path),
            () => Assert.Contains("doesn't reference its pack, 'Contoso.App.Locales.Hebrew.csproj'", unread.Reason, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_key_only_a_pack_the_applications_build_does_not_record_answers()
    {
        // Arrange — the application references the pack, whose file alone answers 'Tomorrow', and its build records no pack, so its runtime
        // never reads the pack.
        using var directory = new TempDirectory();
        var (pack, packProject) = LinePack(directory);
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        var app = Application("Contoso.App", pack, WritePage(directory));
        var loader = new StubProjectLoader(packProject, LineProject(directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />"""), app));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnrecordedLocalePack, LintingCodes.MissingLocalization], result.Diagnostics.Codes().OrderBy(code => code.Id, StringComparer.Ordinal)),
            () => Assert.Empty(result.Inconclusive));
    }

    [Fact]
    public async Task Should_list_a_file_of_a_pack_the_applications_build_does_not_record_unread_naming_the_record()
    {
        // Arrange
        using var directory = new TempDirectory();
        var (pack, packProject) = LinePack(directory);
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(packProject, LineProject(project, Application("Contoso.App", pack, WritePage(directory))));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var unread = Assert.Single(Assert.Single(result.Formats, report => report.Project == project).UnreadFiles);
        Assert.Multiple(
            () => Assert.Equal(Path.Combine(directory.Root, "Packs", "Contoso.App", "Page.he.loc"), unread.Path),
            () => Assert.Contains("reaches its pack, 'Contoso.App.Locales.Hebrew.csproj', which its build doesn't record", unread.Reason, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_key_only_a_pack_the_application_reaches_through_a_library_and_does_not_record_answers()
    {
        // Arrange — the library references the pack where the application can't see it, so the application's build records no pack and
        // its runtime never reads one.
        using var directory = new TempDirectory();
        var (pack, packProject) = LinePack(directory);
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        var library = CompilationTestFactory.Referencing("Contoso.Widgets", [CompilationTestFactory.MetadataOf(pack)]);
        var libraryProject = new LoadedProject(directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), library, false, false);
        var app = Application("Contoso.App", library, WritePage(directory));
        var loader = new StubProjectLoader(packProject, libraryProject, LineProject(directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />"""), app));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingLocalization], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_read_a_pack_the_applications_build_does_not_record_where_its_code_names_packs_in_its_options()
    {
        // Arrange — the runtime reads each pack the options name beside the recorded ones, which may be this one.
        using var directory = new TempDirectory();
        var (pack, packProject) = LinePack(directory);
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Today=Hayom"));
        var startup = directory.Write("Startup.cs", "public static class Startup { public static Forma.Framework.Localization.LocalizationOptions Options() => new() { LocalePacks = [] }; }");
        var app = Application("Contoso.App", pack, WritePage(directory), startup);
        var loader = new StubProjectLoader(packProject, LineProject(directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />"""), app));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_report_a_key_no_file_of_a_pack_the_application_does_not_reference_could_answer()
    {
        // Arrange — the pack's one file is Hebrew, which no Spanish reader of Page reads.
        using var directory = new TempDirectory();
        var (_, packProject) = LinePack(directory);
        directory.Write(Path.Combine(".locales", "Page.es.loc"), LineFile("es", "Today=Hoy"));
        var app = Application("Contoso.App", CompilationTestFactory.Referenced(), WritePage(directory));
        var loader = new StubProjectLoader(packProject, LineProject(directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />"""), app));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingLocalization),
            () => Assert.Empty(result.Inconclusive));
    }

    [Fact]
    public async Task Should_hold_an_applications_lookup_of_a_library_type_a_file_of_the_application_named_for_the_library_the_format_throws_reading_may_answer_inconclusive()
    {
        // Arrange — the application's Hebrew file named for the library's Widget may carry its entries, and its format throws reading it.
        using var directory = new TempDirectory();
        var loader = ApplicationLookingUpALibraryType(directory, "Contoso.Widgets.Widget.he.loc");

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], result.Diagnostics.Codes()),
            () => Assert.Equal([LintingCodes.MissingLocalization], result.Inconclusive.Select(finding => finding.Diagnostic.Code)));
    }

    [Fact]
    public async Task Should_report_an_applications_lookup_of_a_library_type_a_file_of_the_application_named_for_its_own_type_the_format_throws_reading_can_not_answer()
    {
        // Arrange — the application's Hebrew file named for its own Page is read for its own types alone, and its format throws reading it.
        using var directory = new TempDirectory();
        var loader = ApplicationLookingUpALibraryType(directory, "Page.he.loc");

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat, LintingCodes.MissingLocalization], result.Diagnostics.Codes().OrderBy(code => code.Id)),
            () => Assert.Empty(result.Inconclusive));
    }

    [Fact]
    public async Task Should_hold_a_lookup_a_file_of_a_parent_culture_the_format_throws_reading_may_answer_inconclusive()
    {
        // Arrange — a lookup in Austrian German falls back to German, whose file the format throws reading.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.de-AT.loc"), LineFile("de-AT", "Today=Heute"));
        directory.Write(Path.Combine(".locales", "Page.de.loc"), LineFile("de", "Tomorrow=Morgen"));
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.German", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("Page.de.loc")));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], result.Diagnostics.Codes()),
            () => Assert.Equal([LintingCodes.MissingLocalization], result.Inconclusive.Select(finding => finding.Diagnostic.Code)));
    }

    [Fact]
    public async Task Should_count_a_library_lookup_one_reading_checks_and_another_leaves_a_file_unread_for_short_of_fully_checked()
    {
        // Arrange — the application, read first, reads the library's entry through Forma's JSON, and the site's format throws reading its line file.
        using var directory = new TempDirectory();
        var (library, libraryProject, _) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר")), ("Widget.he.loc", LineFile("he", "Tomorrow=Machar")));
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.Widget", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("Widget.he.loc")));
        var site = LineProject(directory.Write(Path.Combine("Contoso.Site", "Contoso.Site.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), Application("Contoso.Site", library), backend);
        var loader = new StubProjectLoader(libraryProject, JsonApplication(directory, "Contoso.App", library), site);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal((1, 0, 1), (result.Coverage.Lookups, result.Coverage.FullyChecked, result.Coverage.PartiallyChecked)),
            () => Assert.Equal(new Dictionary<string, int> { ["unavailableFormat"] = 1 }, result.Coverage.Reasons));
    }
    [Fact]
    public async Task Should_count_a_lookup_a_file_the_format_throws_reading_may_answer_short_of_fully_checked_for_an_unavailable_format()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.loc"), LineFile("he", "Tomorrow=Machar"));
        directory.Write(Path.Combine(".locales", "Page.fr.loc"), LineFile("fr", "Tomorrow=Demain"));
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend.French", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn("Page.fr.loc")));
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory)), backend));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var coverage = result.Coverage;
        Assert.Multiple(
            () => Assert.Equal((1, 0, 1, 0), (coverage.Lookups, coverage.FullyChecked, coverage.PartiallyChecked, coverage.Unchecked)),
            () => Assert.Equal(new Dictionary<string, int> { ["unavailableFormat"] = 1 }, coverage.Reasons));
    }

    [Fact]
    public async Task Should_count_a_lookup_of_a_project_whose_format_the_run_can_not_use_unchecked_for_an_unavailable_format()
    {
        // Arrange — the format's runtime assembly is on no disk, so the run reads none of the project's files.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.yaml"), "Tomorrow: Machar");
        var app = LocaleBackendTestFactory.WithoutJson(CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory))).AddReferences(YamlBackend());
        var loader = new StubProjectLoader(new LoadedProject(project, app, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var entry = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Equal(["unavailableFormat"], entry.Reasons);
    }

    [Fact]
    public async Task Should_leave_a_file_of_the_extension_of_a_loaded_format_no_project_reads_unread()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("App", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("App", ".locales", "he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;");
        directory.Write(Path.Combine("Notes", "he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;\nnot a line");
        var loader = new StubProjectLoader(LineProject(project, LocaleBackendTestFactory.Using()));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_answer_a_lookup_from_a_file_of_the_format_its_project_loads()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;\nTomorrow=Machar");
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory))));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_report_a_lookup_the_files_of_the_format_its_project_loads_lack()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".locales", "Page.he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;\nToday=Hayom");
        var loader = new StubProjectLoader(LineProject(project, CompilationTestFactory.ReferencedFiles("Contoso.App", WritePage(directory))));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingLocalization], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_hold_a_file_of_the_format_its_project_loads_to_its_locale_sources_line()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "**": ["pack"] } }""");
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Scratch/Components/.locales/he.loc" };
        var loader = new StubProjectLoader(LineProject(project, LocaleBackendTestFactory.Using()) with { EmbeddedResourceNames = resourceNames });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.DisallowedLocaleSource], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_hold_a_file_of_a_format_the_run_does_not_load_for_its_project_to_its_locale_sources_line()
    {
        // Arrange — the project takes another version of the core, so the run reads its files through no format, and its names still answer.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "**": ["pack"] } }""");
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Scratch/Components/.locales/he.loc" };
        var loader = new StubProjectLoader(LineProject(project, LocaleBackendTestFactory.Using()) with
        {
            EmbeddedResourceNames = resourceNames,
            LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "0.0.1"),
        });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.DisallowedLocaleSource], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_hold_a_file_of_a_format_the_run_does_not_load_for_its_project_to_its_locale_sources_line_beside_a_project_loading_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "Old/**": ["pack"] } }""");
        var current = directory.Write(Path.Combine("Current", "Current.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var old = directory.Write(Path.Combine("Old", "Old.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Old", "Components", ".locales", "he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Old/Components/.locales/he.loc" };
        var loader = new StubProjectLoader(
            LineProject(current, CompilationTestFactory.Referencing("Current", [])),
            LineProject(old, CompilationTestFactory.Referencing("Old", [])) with
            {
                EmbeddedResourceNames = resourceNames,
                LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "0.0.1"),
            });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.DisallowedLocaleSource], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_count_a_locale_sources_line_over_a_file_of_another_format_in_a_project_the_run_leaves_unloaded_as_applied()
    {
        // Arrange — the solution lists the current project alone, and the other one beside it keeps a file of the format the current one loads.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "Other/**": ["pack"] } }""");
        var solution = directory.Write("Contoso.slnx", "<Solution />");
        var current = directory.Write(Path.Combine("Current", "Current.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Other", "Other.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Other", "Components", ".locales", "he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;");
        var loader = new StubProjectLoader(LineProject(current, CompilationTestFactory.Referencing("Current", [])));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.StaleConfigurationEntry);
    }

    [Fact]
    public async Task Should_count_a_locale_sources_line_over_a_file_of_a_second_format_its_build_gives_as_applied()
    {
        // Arrange — the project's build gives Forma's JSON and the line backend, so its '.loc' file is one of its locale files.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "**": ["pack"] } }""");
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Components", ".locales", "he.loc"), $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;");
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend());
        var loader = new StubProjectLoader(new LoadedProject(project, LocaleBackendTestFactory.Using(backend), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_report_a_format_a_project_resolves_that_can_not_be_used()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var backend = LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend("public abstract class LineFormat", extension: ".json", declaredExtension: ".json"));
        var loader = new StubProjectLoader(new LoadedProject(project, LocaleBackendTestFactory.WithoutJson(LocaleBackendTestFactory.Using(backend)), false, false)
        {
            LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, LocalizationRuntime.Version),
        });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.UnusableLocaleFormat], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_leave_a_file_a_project_whose_format_the_run_can_not_see_embeds_from_outside_its_folder_unread()
    {
        // Arrange — the project's application may read the file through a format its build couldn't say.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("App", "App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("App", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var shared = directory.Write(Path.Combine("Shared", ".locales", "he.json"), LocalizationFileFakeData.Unreadable);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(shared)] = "App/.locales/he.json" };
        var loader = new StubProjectLoader(new LoadedProject(project, LocaleBackendTestFactory.Using(), false, false, EmbeddedResourceNames: resourceNames) { IsRestored = false });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.InvalidJson);
    }

    [Fact]
    public async Task Should_hold_a_file_that_may_be_a_locale_file_of_a_project_whose_format_the_run_can_not_see_to_no_locale_sources_line()
    {
        // Arrange — the file is a locale file only where one of the formats its build couldn't say reads its extension.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "**": ["pack"] } }""");
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Scratch/Components/.locales/he.json" };
        var loader = new StubProjectLoader(new LoadedProject(project, LocaleBackendTestFactory.Using(), false, false, EmbeddedResourceNames: resourceNames) { IsRestored = false });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.DisallowedLocaleSource);
    }

    [Fact]
    public async Task Should_hold_the_files_of_a_project_reading_a_format_the_tool_does_not_carry_to_their_locale_sources_line()
    {
        // Arrange — where a file comes from is told by its name, whatever format reads it. The backend has no runtime assembly, so it stays unread.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "**": ["embedded"] } }""");
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Scratch/Components/.locales/he.json" };
        var loader = new StubProjectLoader(ReadingCustomJson(project, resourceNames));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.MissingFormatAssembly], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_count_a_locale_sources_line_over_the_files_of_a_project_whose_format_the_run_can_not_see_as_applied()
    {
        // Arrange — a format the project's build couldn't say may read the file.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "**": ["embedded"] } }""");
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Scratch/Components/.locales/he.json" };
        var loader = new StubProjectLoader(new LoadedProject(project, LocaleBackendTestFactory.Using(), false, false, EmbeddedResourceNames: resourceNames) { IsRestored = false });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.StaleConfigurationEntry);
    }

    [Fact]
    public async Task Should_count_a_locale_sources_line_over_the_files_of_a_project_reading_two_formats_as_applied()
    {
        // Arrange — the runtime reads the '.json' file through Forma's JSON beside the '.yaml' format, which reads no file.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "**": ["embedded"] } }""");
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Scratch/Components/.locales/he.json" };
        var compilation = CompilationTestFactory.Referencing("Scratch", [YamlBackend()], "namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: resourceNames));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.StaleConfigurationEntry);
    }

    [Fact]
    public async Task Should_count_a_locale_sources_line_where_a_file_of_a_pack_whose_format_the_run_can_not_see_stands_as_applied()
    {
        // Arrange — the pack's file stands in the project it localizes, where the line governs it, and a format its build couldn't say may
        // read it.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "Widgets/**": ["pack"] } }""");
        var solution = directory.Write("Contoso.slnx", "<Solution />");
        var widgetsProject = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), "namespace Contoso.Widgets; public sealed class Widget;");
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var packFile = directory.Write(Path.Combine("Packs", "Contoso.Widgets", "he.json"), LocalizationFileFakeData.WithSection("he", "Widget", "Bye", "להתראות"));
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(packFile)] = "Contoso.Widgets/he.json" };
        var loader = new StubProjectLoader(
            new LoadedProject(pack, LocaleBackendTestFactory.Using(), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true) { IsRestored = false },
            new LoadedProject(widgetsProject, CompilationTestFactory.ReferencedFiles("Contoso.Widgets", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.StaleConfigurationEntry);
    }

    [Fact]
    public async Task Should_leave_a_key_of_a_type_a_pack_reading_two_formats_localizes_alone()
    {
        // Arrange — the pack's file, which it reads through Forma's JSON beside the '.yaml' format, may answer the key the library's own file
        // leaves out.
        using var directory = new TempDirectory();
        var widgetsProject = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.ForCulture("he", "Hello", "שלום"));
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.Widgets;

            public sealed class Widget
            {
                private IStringLocale<Widget> L { get; } = default!;

                public void Show() => _ = (L["Hello"], L["Bye"]);
            }
            """);
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var packFile = directory.Write(Path.Combine("Packs", "Contoso.Widgets", "he.json"), LocalizationFileFakeData.WithSection("he", "Widget", "Bye", "להתראות"));
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(packFile)] = "Contoso.Widgets/he.json" };
        var loader = new StubProjectLoader(
            new LoadedProject(pack, CompilationTestFactory.Referencing("Contoso.Widgets.Locales.Hebrew", [YamlBackend()]), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true),
            new LoadedProject(widgetsProject, CompilationTestFactory.ReferencedFiles("Contoso.Widgets", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingLocalization);
    }

    [Fact]
    public async Task Should_leave_a_key_of_a_type_a_pack_names_in_a_file_of_a_format_the_tool_does_not_carry_alone()
    {
        // Arrange — the pack's '.yaml' file may answer the key the library's own file leaves out, and the solution lists the pack, though
        // the run finds none of its files.
        using var directory = new TempDirectory();
        var solution = directory.Write("Contoso.slnx", "<Solution />");
        var widgetsProject = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.ForCulture("he", "Hello", "שלום"));
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.Widgets;

            public sealed class Widget
            {
                private IStringLocale<Widget> L { get; } = default!;

                public void Show() => _ = (L["Hello"], L["Bye"]);
            }
            """);
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var packFile = directory.Write(Path.Combine("Packs", "Contoso.Widgets", "he.yaml"), "Widget:\n  Bye: להתראות\n");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(packFile)] = "Contoso.Widgets/he.yaml" };
        var loader = new StubProjectLoader(
            new LoadedProject(pack, CompilationTestFactory.Referencing("Contoso.Widgets.Locales.Hebrew", [YamlBackend()]), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true),
            new LoadedProject(widgetsProject, CompilationTestFactory.ReferencedFiles("Contoso.Widgets", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingLocalization);
    }

    [Fact]
    public async Task Should_leave_a_key_of_a_type_a_pack_names_in_a_file_of_a_format_the_run_can_not_see_alone()
    {
        // Arrange — the pack's packages, which the run didn't restore, may give a format reading its '.loc' file, which may answer the key
        // the library's own file leaves out.
        using var directory = new TempDirectory();
        var solution = directory.Write("Contoso.slnx", "<Solution />");
        var widgetsProject = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.ForCulture("he", "Hello", "שלום"));
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.Widgets;

            public sealed class Widget
            {
                private IStringLocale<Widget> L { get; } = default!;

                public void Show() => _ = (L["Hello"], L["Bye"]);
            }
            """);
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var packFile = directory.Write(Path.Combine("Packs", "Contoso.Widgets", "he.loc"), "Widget.Bye = להתראות\n");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(packFile)] = "Contoso.Widgets/he.loc" };
        var loader = new StubProjectLoader(
            new LoadedProject(pack, CompilationTestFactory.Building("Contoso.Widgets.Locales.Hebrew"), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true) { IsRestored = false },
            new LoadedProject(widgetsProject, CompilationTestFactory.ReferencedFiles("Contoso.Widgets", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingLocalization);
    }

    [Fact]
    public async Task Should_report_a_pack_file_whose_name_starts_with_no_assembly_of_the_solution()
    {
        // Arrange — the solution lists every project, so a name starting with none of them and nothing they reference names an assembly built nowhere.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Packs", "Contoso.Widgetz", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Contoso.Widgetz/he.json" };
        var loader = new StubProjectLoader(
            new LoadedProject(pack, CompilationTestFactory.Building("Contoso.Widgets.Locales.Hebrew"), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true),
            new LoadedProject(Path.Combine(directory.Root, "Widgets", "Contoso.Widgets.csproj"), CompilationTestFactory.Building("Contoso.Widgets", "namespace Contoso.Widgets; public sealed class Widget;"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.UnknownLocalePackAssembly, diagnostic.Code),
            () => Assert.Equal(file, diagnostic.Path),
            () => Assert.Contains("'Contoso.Widgetz'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_read_a_pack_for_the_project_its_files_name()
    {
        // Arrange — the pack's file is held to the target's types, and reported where it sits.
        using var directory = new TempDirectory();
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Packs", "Contoso.Widgets", "he.json"), LocalizationFileFakeData.WithSections(("Widget", "Today", "היום"), ("Gadget", "Today", "היום")));
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Contoso.Widgets/he.json" };
        var loader = new StubProjectLoader(
            new LoadedProject(pack, CompilationTestFactory.Building("Contoso.Widgets.Locales.Hebrew"), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true),
            new LoadedProject(Path.Combine(directory.Root, "Widgets", "Contoso.Widgets.csproj"), CompilationTestFactory.Building("Contoso.Widgets", "namespace Contoso.Widgets; public sealed class Widget;"), false, false, EmbeddedResourceNames: new Dictionary<string, string>()));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.UnreachableLocalization, diagnostic.Code),
            () => Assert.Equal(file, diagnostic.Path),
            () => Assert.Contains("'Gadget'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_a_pack_folder_alone_when_the_run_named_a_directory()
    {
        // Arrange — a directory lists no project but what sits beneath it, so the assembly may be built elsewhere.
        using var directory = new TempDirectory();
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Packs", "Contoso.Widgetz", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Contoso.Widgetz/he.json" };
        var loader = new StubProjectLoader(new LoadedProject(pack, CompilationTestFactory.Building("Contoso.Widgets.Locales.Hebrew"), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_leave_the_files_no_project_of_a_solution_owns_unread()
    {
        // Arrange — a sandbox beside the solution's projects holds a loose locale file, a throwaway project and a configuration of its own.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", "Widget.cs"), "class Widget;");
        directory.Write(Path.Combine(".sandbox", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unmarked);
        directory.Write(Path.Combine(".sandbox", "Throwaway", "Throwaway.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine(".sandbox", "Throwaway", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unmarked);
        directory.Write(Path.Combine(".sandbox", "Throwaway", "Probe.cs"), "class Probe;");
        directory.Write(Path.Combine(".sandbox", "Probe", ".locali.json"), "{}");
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Building("Scratch"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal(1, result.FileCount));
    }

    [Fact]
    public async Task Should_leave_an_exception_for_a_file_another_solution_in_the_folder_builds_unreported()
    {
        // Arrange — two solutions share a folder and its configuration, and this one does not list the project the exception is written for.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "ignoreDiagnostics": { "Website/.locales/*.json": ["LOC0119"] } }""");
        var solution = directory.Write("Mobile.slnx", "<Solution />");
        var project = directory.Write(Path.Combine("Mobile", "Mobile.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Mobile", "App.cs"), "class App;");
        directory.Write(Path.Combine("Website", "Website.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Website", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Building("Mobile"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_leave_a_locale_sources_line_for_a_project_another_solution_in_the_folder_builds_unreported()
    {
        // Arrange — two solutions share a folder and its configuration, and this one does not list the project the line is written for.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "Website/**": ["embedded"] } }""");
        var solution = directory.Write("Mobile.slnx", "<Solution />");
        var project = directory.Write(Path.Combine("Mobile", "Mobile.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Mobile", "App.cs"), "class App;");
        directory.Write(Path.Combine("Website", "Website.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Website", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Building("Mobile"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_report_a_locale_sources_line_matching_no_locale_file_beneath_a_solution()
    {
        // Arrange — the line names a folder that holds a project the solution does not list, but no locale file.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "localeSources": { "Website/**": ["embedded"] } }""");
        var solution = directory.Write("Mobile.slnx", "<Solution />");
        var project = directory.Write(Path.Combine("Mobile", "Mobile.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Mobile", "App.cs"), "class App;");
        directory.Write(Path.Combine("Website", "Website.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Website", "Page.cs"), "class Page;");
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Building("Mobile"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([LintingCodes.StaleConfigurationEntry], result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_leave_the_entries_for_another_project_unreported_by_a_run_given_one()
    {
        // Arrange — a gate lints each project a change reaches, under a configuration written for every project beside it.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "ignoreDiagnostics": { "Website/.locales/*.json": ["LOC0119"] }, "localeSources": { "Website/**": ["embedded"] } }""");
        var project = directory.Write(Path.Combine("Mobile", "Mobile.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Mobile", "App.cs"), "class App;");
        directory.Write(Path.Combine("Website", "Website.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Website", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Building("Mobile"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(project, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_name_each_referenced_project_once_however_many_projects_read_it()
    {
        // Arrange — two projects read one referenced project from its built assembly, and one of them compiles another from source.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var alpha = directory.Write(Path.Combine("Alpha", "Alpha.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var beta = directory.Write(Path.Combine("Beta", "Beta.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var widgets = Path.Combine(directory.Root, "Widgets", "Widgets.csproj");
        var gadgets = Path.Combine(directory.Root, "Gadgets", "Gadgets.csproj");
        var loader = new StubProjectLoader(
            new LoadedProject(alpha, CompilationTestFactory.Building("Alpha"), false, false) { ReferencesReadFromBuiltAssembly = [widgets] },
            new LoadedProject(beta, CompilationTestFactory.Building("Beta"), false, false) { ReferencesReadFromBuiltAssembly = [widgets], ReferencesCompiledFromSource = [gadgets] });

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([widgets], result.ReferencesReadFromBuiltAssembly),
            () => Assert.Equal([gadgets], result.ReferencesCompiledFromSource));
    }

    [Fact]
    public async Task Should_list_each_project_whose_code_the_run_does_not_read()
    {
        // Arrange — the run builds the F# project for its formats, its items and its references, compiling none of its code.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var pricing = directory.Write(Path.Combine("Pricing", "Contoso.Pricing.fsproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var app = directory.Write(Path.Combine("App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(
            new LoadedProject(pricing, null, false, false) { ReferenceCompilation = CompilationTestFactory.Building("Contoso.Pricing") },
            new LoadedProject(app, CompilationTestFactory.Building("Contoso.App"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([pricing], result.ProjectsWithUnreadCode);
    }

    [Fact]
    public async Task Should_report_a_lookup_on_a_type_of_a_project_whose_code_the_run_does_not_read_that_its_files_leave_out()
    {
        // Arrange — the library's Hebrew file lacks the key the application looks up for the library's type.
        using var directory = new TempDirectory();
        var (library, application, page) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום"))]);
        var loader = new StubProjectLoader(library, application);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal((LintingCodes.MissingLocalization, page), (diagnostic.Code, diagnostic.Path));
    }

    [Fact]
    public async Task Should_count_a_lookup_on_a_type_of_a_project_whose_code_the_run_does_not_read_as_checked()
    {
        // Arrange — the library's Hebrew file holds the key the application looks up for the library's type.
        using var directory = new TempDirectory();
        var (library, application, _) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר"))]);
        var loader = new StubProjectLoader(library, application);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var coverage = result.Coverage;
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal((1, 1, 0, 0), (coverage.Lookups, coverage.FullyChecked, coverage.PartiallyChecked, coverage.Unchecked)));
    }

    [Fact]
    public async Task Should_leave_a_lookup_on_a_type_of_a_project_beyond_the_folder_the_run_reads_unchecked_naming_the_project()
    {
        // Arrange — the run reads the application's folder, and the library it loads lies beside it, with a Hebrew file lacking the key.
        using var directory = new TempDirectory();
        var (library, application, page) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום"))]);
        var loader = new StubProjectLoader(library, application);

        // Act
        var result = await LintingServiceTestFactory.Create(Path.Combine(directory.Root, "App"), LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var lookup = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal(page, lookup.Path),
            () => Assert.Equal(["unreadProject"], lookup.Reasons),
            () => Assert.Contains("'Contoso.Widgets.fsproj'", lookup.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_a_lookup_on_a_type_of_a_built_reference_beyond_the_folder_the_run_reads_unchecked_naming_its_project()
    {
        // Arrange — the run reads the assembly the library's build wrote, from a project beside the application's folder.
        using var directory = new TempDirectory();
        var (library, application, page) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר"))]);
        var loader = new StubProjectLoader(application with { ReferencedProjects = new Dictionary<string, string> { ["Contoso.Widgets"] = library.Path } });

        // Act
        var result = await LintingServiceTestFactory.Create(Path.Combine(directory.Root, "App"), LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var lookup = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Equal(page, lookup.Path),
            () => Assert.Equal(["unreadProject"], lookup.Reasons),
            () => Assert.Contains("'Contoso.Widgets.fsproj'", lookup.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_a_lookup_on_a_type_of_the_project_of_the_one_file_the_run_reads_unchecked_naming_the_project()
    {
        // Arrange — the run reads the library's source file alone, and the library's Hebrew file, which the run doesn't read, lacks the key.
        using var directory = new TempDirectory();
        var (_, library, source) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום")));
        var loader = new StubProjectLoader(library);

        // Act
        var result = await LintingServiceTestFactory.Create(source, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var lookup = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal(["unreadProject"], lookup.Reasons),
            () => Assert.Contains("'Contoso.Widgets.csproj'", lookup.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_a_lookup_on_a_type_of_a_project_the_configuration_excludes_unchecked_naming_the_project()
    {
        // Arrange — the run's configuration excludes the library's folder, whose Hebrew file lacks the key.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "excludeFiles": ["Widgets/*"] }""");
        var (library, application, page) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום"))]);
        var loader = new StubProjectLoader(library, application);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var lookup = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.DoesNotContain(LintingCodes.MissingLocalization, result.Diagnostics.Codes()),
            () => Assert.Equal(page, lookup.Path),
            () => Assert.Equal(["unreadProject"], lookup.Reasons));
    }

    [Fact]
    public async Task Should_check_a_lookup_on_a_type_of_a_project_whose_project_file_alone_the_configuration_excludes()
    {
        // Arrange — the configuration excludes the library's project file, and the run still walks its source and locale files.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "excludeFiles": ["Widgets/*.csproj"] }""");
        var (_, library, _) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר")));
        var loader = new StubProjectLoader(library);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal((1, 1), (result.Coverage.Lookups, result.Coverage.FullyChecked));
    }

    [Fact]
    public async Task Should_check_a_lookup_on_a_type_a_project_within_the_folder_the_run_reads_builds_where_one_beyond_it_builds_the_same_assembly()
    {
        // Arrange — a second project beside the library's folder builds the library's assembly for another platform.
        using var directory = new TempDirectory();
        var (_, library, _) = LibraryProject(directory, ("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר")));
        var mobile = library with { Path = directory.Write(Path.Combine("Mobile", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""") };
        var loader = new StubProjectLoader(library, mobile);

        // Act
        var result = await LintingServiceTestFactory.Create(Path.Combine(directory.Root, "Widgets"), LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal((0, 0), (result.Coverage.PartiallyChecked, result.Coverage.Unchecked));
    }

    [Fact]
    public async Task Should_read_no_entries_of_a_project_beyond_the_folder_the_run_reads_from_a_pack_within_it()
    {
        // Arrange — a pack within the application's folder gives the library's Hebrew entries without the key, which the library's own
        // Hebrew file, beside the folder, holds.
        using var directory = new TempDirectory();
        var pack = CompilationTestFactory.Referencing("Contoso.Widgets.Locales.Hebrew", []);
        var packPath = directory.Write(Path.Combine("App", "Locales", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var packFile = directory.Write(Path.Combine("App", "Locales", "Contoso.Widgets", "Widget.he.json"), LocalizationFileFakeData.ForCulture("he", "Today", "היום"));
        var record = directory.Write(Path.Combine("App", "Packs.cs"), """[assembly: Forma.Framework.Localization.LocalePack("Contoso.Widgets.Locales.Hebrew")]""");
        var (library, application, _) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר"))], [pack], [record]);
        var loader = new StubProjectLoader(
            new LoadedProject(packPath, pack, false, false, EmbeddedResourceNames: new Dictionary<string, string> { [Path.GetFullPath(packFile)] = "Contoso.Widgets/Widget.he.json" }, IsLocalePack: true),
            library,
            application);

        // Act
        var result = await LintingServiceTestFactory.Create(Path.Combine(directory.Root, "App"), LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(LintingCodes.MissingLocalization, result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_hold_a_finding_a_pack_beyond_the_folder_the_run_reads_may_answer_inconclusive()
    {
        // Arrange — the application's own Hebrew file lacks the key, which the pack it records gives from beside the application's folder.
        using var directory = new TempDirectory();
        var pack = CompilationTestFactory.Referencing("Contoso.App.Locales.Hebrew", []);
        var packPath = directory.Write(Path.Combine("Packs", "Contoso.App.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var packFile = directory.Write(Path.Combine("Packs", "Contoso.App", "Page.he.json"), LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר"));
        directory.Write(Path.Combine("App", ".locales", "Page.he.json"), LocalizationFileFakeData.ForCulture("he", "Today", "היום"));
        var page = directory.Write(Path.Combine("App", "Page.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Page> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);
        var record = directory.Write(Path.Combine("App", "Packs.cs"), """[assembly: Forma.Framework.Localization.LocalePack("Contoso.App.Locales.Hebrew")]""");
        var application = new LoadedProject(directory.Write(Path.Combine("App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), Application("Contoso.App", pack, page, record), false, false);
        var loader = new StubProjectLoader(
            new LoadedProject(packPath, pack, false, false, EmbeddedResourceNames: new Dictionary<string, string> { [Path.GetFullPath(packFile)] = "Contoso.App/Page.he.json" }, IsLocalePack: true),
            application);

        // Act
        var result = await LintingServiceTestFactory.Create(Path.Combine(directory.Root, "App"), LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.DoesNotContain(LintingCodes.MissingLocalization, result.Diagnostics.Codes()),
            () => Assert.Contains(LintingCodes.MissingLocalization, result.Inconclusive.Select(finding => finding.Diagnostic.Code)));
    }

    [Fact]
    public async Task Should_leave_a_lookup_on_a_type_of_a_built_reference_within_the_folder_the_run_reads_to_the_entries_it_reads()
    {
        // Arrange — the library lies within the folder the run reads, and the run reads the assembly its build wrote, loading no project of it.
        using var directory = new TempDirectory();
        var (library, application, page) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר"))]);
        var loader = new StubProjectLoader(application with { ReferencedProjects = new Dictionary<string, string> { ["Contoso.Widgets"] = library.Path } });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var lookup = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Equal(page, lookup.Path),
            () => Assert.Equal(["unavailableEntries"], lookup.Reasons));
    }

    [Fact]
    public async Task Should_leave_a_lookup_on_a_type_of_a_project_whose_code_the_run_does_not_read_the_applications_file_for_its_assembly_answers_alone()
    {
        // Arrange — the library's own Hebrew file lacks the key, which the runtime finds in the application's file for the library's assembly.
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("App", ".locales", "he", "Contoso.Widgets.json"), LocalizationFileFakeData.WithSection("he", "Widget", "Tomorrow", "מחר"));
        var (library, application, _) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום"))]);
        var loader = new StubProjectLoader(library, application);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public async Task Should_hold_a_lookup_on_a_type_of_a_project_whose_code_the_run_does_not_read_a_file_of_a_format_the_run_can_not_load_may_answer_inconclusive()
    {
        // Arrange — the library's build and the application's both give the line backend's format, and the run reads the library's '.json'
        // file and leaves its '.loc' file unread, since the line backend was never built.
        using var directory = new TempDirectory();
        var (library, application, _) = UnreadLibraryAndApplication(
            directory,
            [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום")), ("Widget.he.loc", LineFile("he", "Tomorrow=Machar"))]);
        var backend = CompilationTestFactory.Referencing("Contoso.Backend", [], LocaleBackendTestFactory.LineBackend()).ToMetadataReference();
        var loader = new StubProjectLoader(
            library with { ReferenceCompilation = library.ReferenceCompilation!.AddReferences(backend), LocaleFileFormats = LibraryFormats },
            application with { Compilation = application.Compilation!.AddReferences(backend) });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.DoesNotContain(LintingCodes.MissingLocalization, result.Diagnostics.Codes()),
            () => Assert.Equal([(application.Path, LintingCodes.MissingLocalization, InconclusiveReason.UnreadFiles)], result.Inconclusive.Select(finding => (finding.Project, finding.Diagnostic.Code, finding.Reason))));
    }

    [Fact]
    public async Task Should_leave_a_lookup_on_a_type_of_a_project_whose_code_the_run_does_not_read_a_pack_the_application_records_answers_alone()
    {
        // Arrange — the library's own Hebrew file lacks the key, which the pack the application records gives.
        using var directory = new TempDirectory();
        var pack = CompilationTestFactory.Referencing("Contoso.Widgets.Locales.Hebrew", []);
        var packPath = directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var packFile = directory.Write(Path.Combine("Packs", "Contoso.Widgets", "Widget.he.json"), LocalizationFileFakeData.ForCulture("he", "Tomorrow", "מחר"));
        var record = directory.Write(Path.Combine("App", "Packs.cs"), """[assembly: Forma.Framework.Localization.LocalePack("Contoso.Widgets.Locales.Hebrew")]""");
        var (library, application, _) = UnreadLibraryAndApplication(directory, [("Widget.he.json", LocalizationFileFakeData.ForCulture("he", "Today", "היום"))], [pack], [record]);
        var loader = new StubProjectLoader(
            new LoadedProject(packPath, pack, false, false, EmbeddedResourceNames: new Dictionary<string, string> { [Path.GetFullPath(packFile)] = "Contoso.Widgets/Widget.he.json" }, IsLocalePack: true),
            library,
            application);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(LintingCodes.MissingLocalization, result.Diagnostics.Codes());
    }

    [Fact]
    public async Task Should_list_a_project_its_build_never_compiled_as_one_whose_code_the_run_does_not_read()
    {
        // Arrange — the build stopped before the project's compiler, so the run holds none of its code.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var widgets = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(new LoadedProject(widgets, null, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([widgets], result.ProjectsWithUnreadCode);
    }

    [Fact]
    public async Task Should_list_a_project_whose_loading_build_reported_an_error_whatever_the_severity()
    {
        // Arrange — the run reports errors alone, and the rule reporting the project is a warning.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var widgets = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(new LoadedProject(widgets, null, false, false) { BuildError = "The reference couldn't be resolved." });

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([new LoadingBuildError(widgets, "The reference couldn't be resolved.")], result.LoadingBuildErrors);
    }

    [Fact]
    public async Task Should_report_a_project_whose_loading_build_reported_an_error_at_a_warning()
    {
        // Arrange
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var widgets = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(new LoadedProject(widgets, null, false, false) { BuildError = "The reference couldn't be resolved." });

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.LoadingBuildError);
        Assert.Equal(widgets, diagnostic.Path);
    }

    [Fact]
    public async Task Should_leave_a_project_loaded_without_its_restore_output_out_of_those_whose_loading_build_reported_an_error()
    {
        // Arrange — LOC0216 reports the project, and its build failed for that.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var widgets = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(new LoadedProject(widgets, null, false, false) { BuildError = "The assets file wasn't found.", IsRestored = false });

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(result.LoadingBuildErrors);
    }

    [Fact]
    public async Task Should_list_the_runtime_each_project_compiles_against_by_project()
    {
        // Arrange — the core's own project compiles against no core, so it goes unlisted.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var core = directory.Write(Path.Combine("Core", "Forma.Framework.Localization.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var widgets = directory.Write(Path.Combine("Widgets", "Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var app = directory.Write(Path.Combine("App", "App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var loader = new StubProjectLoader(
            new LoadedProject(widgets, CompilationTestFactory.Building("Widgets"), false, false) { LocalizationRuntime = new(LocalizationRuntimeSource.Project, "9.9.9") },
            new LoadedProject(core, CompilationTestFactory.Building("Forma.Framework.Localization"), false, false),
            new LoadedProject(app, CompilationTestFactory.Building("App"), false, false) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, LocalizationRuntime.Version) });

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [
                (app, LocalizationRuntimeSource.Package, LocalizationRuntime.Version, RuntimeCompatibilityStatus.Matched),
                (widgets, LocalizationRuntimeSource.Project, "9.9.9", RuntimeCompatibilityStatus.Unverified),
            ],
            result.RuntimeCompatibility.Select(entry => (entry.Project, entry.Source, entry.Version, entry.Status)));
    }

    [Fact]
    public async Task Should_name_the_latest_release_of_Locali_targeting_every_version_a_project_on_other_versions_takes()
    {
        // Arrange — the project takes the JSON format at 0.0.2 beside the core Locali targets, which one recorded release targets.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var app = directory.Write(Path.Combine("App", "App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        const string Json = "formaui-net.Framework.Localization.Json";
        var core = LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId);
        var loader = new StubProjectLoader(
            new LoadedProject(app, CompilationTestFactory.Building("App"), false, false)
            {
                LocalizationRuntime = new(LocalizationRuntimeSource.Package, core),
                LocalizationPackages = new Dictionary<string, LocalizationRuntimeReference> { [Json] = new(LocalizationRuntimeSource.Package, "0.0.2") },
            });
        var releases = LocaliReleasesTestFactory.Of(
            LocaliReleasesTestFactory.Release("1.0.0-rc.4", "0.0.2", new Dictionary<string, string> { [LocalizationRuntime.PackageId] = core }),
            LocaliReleasesTestFactory.Release("1.0.0-rc.5", "0.0.3", new Dictionary<string, string> { [LocalizationRuntime.PackageId] = core }));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader, releases: releases).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("1.0.0-rc.4", Assert.Single(result.RuntimeCompatibility).LocaliRelease);
    }

    [Fact]
    public async Task Should_hold_what_a_project_on_another_version_may_define_inconclusive()
    {
        // Arrange — another version may define '$fallback'.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Widgets", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.WithLocalizationEntry("$fallback", "en"));
        var loader = new StubProjectLoader(OnRuntime(project, "0.0.1"));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal([(project, file, LintingCodes.ReservedShapedKey)], result.Inconclusive.Select(finding => (finding.Project, finding.Diagnostic.Path, finding.Diagnostic.Code))));
    }

    [Fact]
    public async Task Should_report_what_Locali_does_not_define_in_a_project_on_the_version_it_targets()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.WithLocalizationEntry("$fallback", "en"));
        var loader = new StubProjectLoader(OnRuntime(project, LocalizationRuntime.Version));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.ReservedShapedKey], result.Diagnostics.Codes()),
            () => Assert.Empty(result.Inconclusive));
    }

    [Fact]
    public async Task Should_report_what_holds_whatever_the_version_in_a_project_on_another()
    {
        // Arrange — a key declared twice loses its first text in every version.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(
            Path.Combine("Widgets", ".locales", LocalizationFileFakeData.HebrewName),
            """{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "$fallback": "en", "Today": "ראשון", "Today": "אחרון" }""");
        var loader = new StubProjectLoader(OnRuntime(project, "0.0.1"));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.DuplicateKey], result.Diagnostics.Codes()),
            () => Assert.Contains(result.Inconclusive, finding => finding.Diagnostic.Code == LintingCodes.ReservedShapedKey));
    }

    [Fact]
    public async Task Should_hold_a_locale_config_key_a_project_on_another_version_may_read_inconclusive()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(".locale.json", """{ "fallbackCulture": "en" }""");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(config)] = "Scratch/.locale.json" };
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: resourceNames) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, "0.0.1") });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal([LintingCodes.MalformedLocaleConfig], result.Inconclusive.Select(finding => finding.Diagnostic.Code)));
    }

    [Fact]
    public async Task Should_hold_what_a_project_rule_finds_inconclusive_where_the_projects_files_hold_what_its_version_may_define()
    {
        // Arrange — a config beneath the project's root is reported by a rule reading the project's files, one of which holds '$fallback'.
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(Path.Combine("Components", ".locale.json"), "{}");
        var file = directory.Write(Path.Combine("Components", ".locales", "Widget.he.json"), LocalizationFileFakeData.WithLocalizationEntry("$fallback", "en"));
        var resourceNames = new Dictionary<string, string>
        {
            [Path.GetFullPath(config)] = "Scratch/Components/.locale.json",
            [Path.GetFullPath(file)] = "Scratch/Components/.locales/Widget.he.json",
        };
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: resourceNames) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, "0.0.1") });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Contains(result.Inconclusive, finding => finding.Diagnostic.Code == LintingCodes.MalformedLocaleConfig && finding.Diagnostic.Path == config));
    }

    [Fact]
    public async Task Should_report_what_a_project_rule_finds_in_a_project_on_another_version_whose_files_hold_nothing_it_may_define()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", """<Project Sdk="Microsoft.NET.Sdk" />""");
        var config = directory.Write(Path.Combine("Components", ".locale.json"), "{}");
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(config)] = "Scratch/Components/.locale.json" };
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch.Components; public sealed class Widget;");
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false, EmbeddedResourceNames: resourceNames) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, "0.0.1") });

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.MalformedLocaleConfig], result.Diagnostics.Codes()),
            () => Assert.Empty(result.Inconclusive));
    }

    [Fact]
    public async Task Should_read_the_files_of_every_project_a_solution_run_loads()
    {
        // Arrange — a tree never built loads the projects a solution's projects reference, which the solution need not list.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var library = directory.Write(Path.Combine("Libraries", "Widgets", "Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Libraries", "Widgets", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unmarked);
        var loader = new StubProjectLoader(new LoadedProject(library, CompilationTestFactory.Building("Widgets"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingMarker && diagnostic.Path == file);
    }

    [Fact]
    public async Task Should_report_a_configuration_file_above_the_projects_of_a_solution()
    {
        // Arrange — no project owns a folder above the projects, but a configuration there was written for them.
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        var project = directory.Write(Path.Combine("src", "Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var configuration = directory.Write(Path.Combine("src", ".locali.json"), "{}");
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Building("Scratch"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(solution, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.UnreadConfiguration, diagnostic.Code),
            () => Assert.Equal(configuration, diagnostic.Path));
    }

    [Fact]
    public async Task Should_leave_a_nested_project_a_project_run_does_not_load_unread()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".sandbox", "Throwaway", "Throwaway.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".sandbox", "Throwaway", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unmarked);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Building("Scratch"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(project, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal(0, result.FileCount));
    }

    [Fact]
    public async Task Should_read_a_file_no_project_owns_when_the_run_named_a_directory()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine(".sandbox", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unmarked);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.Building("Scratch"), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, projectLoader: loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(file, Assert.Single(result.Diagnostics).Path);
    }

    [Fact]
    public async Task Should_report_a_key_left_out_for_the_type_a_property_another_project_of_the_run_builds_names()
    {
        // Arrange — the project reads the other's reference assembly, and loads first, as a load of a built tree may hand it over.
        using var directory = new TempDirectory();
        var componentsProject = directory.Write(Path.Combine("Components", "Contoso.Components.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            namespace Scratch;

            public sealed class Widget : Contoso.Components.Component
            {
                public void Show() => _ = L["Tomorrow"];
            }
            """);
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        directory.Write(".locali.json", """
            {
              "hints": {
                "localeMembers": [
                  { "assembly": "Contoso.Components", "type": "Contoso.Components.Component", "member": "L", "typeMember": "LocalizationSourceType" }
                ]
              }
            }
            """);
        var components = CompilationTestFactory.Referenced("""
            using System;

            using Forma.Framework.Localization;

            namespace Contoso.Components;

            public abstract class Component
            {
                protected virtual Type LocalizationSourceType => GetType();

                protected IStringLocale L => default!;
            }
            """).WithAssemblyName("Contoso.Components");
        var compilation = CompilationTestFactory.ReferencedFiles("Scratch", source).AddReferences(CompilationTestFactory.MetadataOf(components));
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false), new LoadedProject(componentsProject, components, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MissingLocalization, diagnostic.Code),
            () => Assert.Equal(source, diagnostic.Path),
            () => Assert.Contains("'Tomorrow' has no entry", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains("'Scratch.Widget'", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains($"by the hint at '{Path.Combine("..", ".locali.json")}:4'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_read_the_hints_a_project_of_the_run_carries_for_its_own_members()
    {
        // Arrange — the library states its member's relationship beside its project, and the lookup in another project reads it.
        using var directory = new TempDirectory();
        var componentsProject = directory.Write(Path.Combine("Components", "Contoso.Components.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Components", ".locali-hints.json"), """
            {
              "localeMembers": [
                { "assembly": "Contoso.Components", "type": "Contoso.Components.Component", "member": "L", "typeMember": "LocalizationSourceType" }
              ]
            }
            """);
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            namespace Scratch;

            public sealed class Widget : Contoso.Components.Component
            {
                public void Show() => _ = L["Tomorrow"];
            }
            """);
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        var components = CompilationTestFactory.Referenced("""
            using System;

            using Forma.Framework.Localization;

            namespace Contoso.Components;

            public abstract class Component
            {
                protected virtual Type LocalizationSourceType => GetType();

                protected IStringLocale L => default!;
            }
            """).WithAssemblyName("Contoso.Components");
        var compilation = CompilationTestFactory.ReferencedFiles("Scratch", source).AddReferences(CompilationTestFactory.MetadataOf(components));
        var loader = new StubProjectLoader(new LoadedProject(project, compilation, false, false), new LoadedProject(componentsProject, components, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MissingLocalization, diagnostic.Code),
            () => Assert.Contains("'Scratch.Widget'", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains($"by the hint at '{Path.Combine("..", "Components", ".locali-hints.json")}:3'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_hint_naming_a_type_its_assembly_does_not_declare_where_it_is_written()
    {
        // Arrange
        using var directory = new TempDirectory();
        var (widgets, widgetsProject) = WidgetsProject(directory, LocalizationFileFakeData.Valid);
        var configuration = directory.Write(".locali.json", """
            {
              "hints": {
                "localeMembers": [
                  { "assembly": "Contoso.Widgets", "type": "Contoso.Widgets.Missing", "member": "L", "typeMember": "LocaleSourceType" }
                ]
              }
            }
            """);
        var loader = new StubProjectLoader(widgetsProject);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.InvalidHint, diagnostic.Code),
            () => Assert.Equal(configuration, diagnostic.Path),
            () => Assert.Equal(4, diagnostic.Line));
    }

    [Fact]
    public async Task Should_count_how_far_the_run_checked_its_lookups()
    {
        // Arrange — one lookup reads its type's own files, and another a locale a factory the code builds makes.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using System;

            using Forma.Framework.Localization;

            namespace Scratch;

            internal sealed class Factory : IStringLocaleFactory
            {
                public IStringLocale Create(Type resourceSource) => throw new NotSupportedException();

                public IStringLocale Create(string baseName, string location) => throw new NotSupportedException();
            }

            public sealed class Widget(IStringLocale<Widget> locale)
            {
                public string Show() => locale["Today"].Value;

                public string Other() => new Factory().Create(typeof(Widget))["Tomorrow"].Value;
            }
            """);
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.ReferencedFiles("Scratch", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var coverage = result.Coverage;
        Assert.Multiple(
            () => Assert.Equal((2, 1, 0, 1), (coverage.Lookups, coverage.FullyChecked, coverage.PartiallyChecked, coverage.Unchecked)),
            () => Assert.Equal(new LookupEvidence(1, 0, 0), coverage.Evidence),
            () => Assert.Equal(new Dictionary<string, int> { ["customFactory"] = 1 }, coverage.Reasons));
    }

    [Fact]
    public async Task Should_list_each_lookup_the_run_could_not_check_with_what_kept_it_unchecked()
    {
        // Arrange — a factory the code builds makes the locale, so no path reaches the type it is read for.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using System;

            using Forma.Framework.Localization;

            namespace Scratch;

            internal sealed class Factory : IStringLocaleFactory
            {
                public IStringLocale Create(Type resourceSource) => throw new NotSupportedException();

                public IStringLocale Create(string baseName, string location) => throw new NotSupportedException();
            }

            public sealed class Widget
            {
                public string Show() => new Factory().Create(typeof(Widget))["Tomorrow"].Value;
            }
            """);
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.ReferencedFiles("Scratch", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var entry = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal((source, 16), (entry.Path, entry.Line)),
            () => Assert.Equal(["customFactory"], entry.Reasons),
            () => Assert.Contains("a factory other than the host's", entry.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_count_and_list_a_key_written_as_an_expression_as_unchecked()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Scratch;

            public sealed class Widget(IStringLocale<Widget> locale)
            {
                public string Show(object column) => locale[column.ToString()!].Value;
            }
            """);
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.ReferencedFiles("Scratch", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var coverage = result.Coverage;
        var entry = Assert.Single(coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal((1, 0, 1), (coverage.Lookups, coverage.FullyChecked, coverage.Unchecked)),
            () => Assert.Equal(new Dictionary<string, int> { ["keyNotWritten"] = 1 }, coverage.Reasons),
            () => Assert.Equal(7, entry.Line),
            () => Assert.Equal(["keyNotWritten"], entry.Reasons));
    }

    [Fact]
    public async Task Should_count_and_list_a_lookup_its_compilation_cannot_bind_as_unchecked()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Scratch;

            public sealed class Widget(IStringLocale<Widget> locale)
            {
                public string Show() => locale["Write to {Address}.", Missing.Address].Value;
            }
            """);
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.ReferencedFiles("Scratch", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var coverage = result.Coverage;
        var entry = Assert.Single(coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Equal((1, 0, 1), (coverage.Lookups, coverage.FullyChecked, coverage.Unchecked)),
            () => Assert.Equal(new Dictionary<string, int> { ["notCompiled"] = 1 }, coverage.Reasons),
            () => Assert.Equal(7, entry.Line),
            () => Assert.Contains("Missing", entry.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_count_a_lookup_through_Microsofts_localizer_as_unchecked_where_the_run_cannot_tell_whether_Formas_adapter_answers_it()
    {
        // Arrange — which of the two registering methods runs first turns on code the run doesn't follow.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Checkout", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Checkout", "Checkout.cs"), $$"""
            using Microsoft.Extensions.DependencyInjection;

            {{StringLocalizerFakeData.Declarations}}
            namespace Scratch
            {
                public static class Host
                {
                    public static void RegisterForma(IServiceCollection services) => Forma.Framework.Localization.StringLocalizerAdapter.ServiceCollectionExtensions.AddFormaStringLocalizerAdapter(services);

                    public static void RegisterMicrosoft(IServiceCollection services) => services.AddLocalization();
                }

                public sealed class Checkout(Microsoft.Extensions.Localization.IStringLocalizer<Checkout> localizer)
                {
                    public string Title => localizer["Checkout"].Value;
                }
            }
            """);
        directory.Write(Path.Combine("Checkout", ".locales", "Checkout.he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.ReferencedFiles("Scratch", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var coverage = result.Coverage;
        var entry = Assert.Single(coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Equal((1, 0, 1), (coverage.Lookups, coverage.FullyChecked, coverage.Unchecked)),
            () => Assert.Equal(new Dictionary<string, int> { ["adapterUnknown"] = 1 }, coverage.Reasons),
            () => Assert.Contains("registered before the call to 'AddLocalization'", entry.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_count_a_lookup_through_Microsofts_localizer_as_unchecked_only_in_the_project_whose_adapter_answer_the_run_cannot_tell()
    {
        // Arrange — the checkout's registrations turn on code the run doesn't follow, and billing never registers the adapter.
        using var directory = new TempDirectory();
        var checkout = Localized(directory, "Checkout", """
                public static void RegisterForma(IServiceCollection services) => Forma.Framework.Localization.StringLocalizerAdapter.ServiceCollectionExtensions.AddFormaStringLocalizerAdapter(services);

                public static void RegisterMicrosoft(IServiceCollection services) => services.AddLocalization();
            """, """localizer["Checkout"]""");
        var billing = Localized(directory, "Billing", """
                public static void Register(IServiceCollection services) => services.AddLocalization();
            """, """localizer["Billing"]""");
        var loader = new StubProjectLoader(checkout, billing);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var coverage = result.Coverage;
        var entry = Assert.Single(coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Equal((1, 1), (coverage.Lookups, coverage.Unchecked)),
            () => Assert.Equal(new Dictionary<string, int> { ["adapterUnknown"] = 1 }, coverage.Reasons),
            () => Assert.Contains("Checkout", entry.Path, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_count_a_lookup_through_Microsofts_localizer_whose_key_is_no_text_as_unchecked_where_Formas_adapter_answers_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var loader = new StubProjectLoader(Localized(directory, "Checkout", """
                public static void Register(IServiceCollection services) => Forma.Framework.Localization.StringLocalizerAdapter.ServiceCollectionExtensions.AddFormaStringLocalizerAdapter(services);
            """, "localizer[Column]"));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var coverage = result.Coverage;
        Assert.Multiple(
            () => Assert.Equal((1, 1), (coverage.Lookups, coverage.Unchecked)),
            () => Assert.Equal(new Dictionary<string, int> { ["keyNotWritten"] = 1 }, coverage.Reasons));
    }

    [Fact]
    public async Task Should_leave_out_a_lookup_through_Microsofts_localizer_whose_key_is_no_text_where_Microsofts_localizer_answers_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var loader = new StubProjectLoader(Localized(directory, "Checkout", """
                public static void Register(IServiceCollection services) => services.AddLocalization();
            """, "localizer[Column]"));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(0, result.Coverage.Lookups);
    }

    [Fact]
    public async Task Should_tell_how_a_hint_lets_consumers_check_a_public_library_methods_key()
    {
        // Arrange — the library's own run makes no call writing the key, which its consumers write outside the run.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Scratch;

            public sealed class Widget(IStringLocale<Widget> locale)
            {
                public string Label(string key) => locale[key].Value;
            }
            """);
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.ReferencedFiles("Scratch", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var entry = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Empty(result.Diagnostics),
            () => Assert.Equal(["keyFromParameter"], entry.Reasons),
            () => Assert.Contains("a localeKeys hint its body bears out lets its consumers' runs check the calls they make", entry.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_check_a_key_a_lookup_takes_from_a_parameter_at_the_calls_writing_it()
    {
        // Arrange — one call writes a key the file leaves out, and another writes its key as an expression.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Widgets", "Scratch.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Scratch;

            public sealed class Widget(IStringLocale<Widget> locale)
            {
                private string Label(string key) => locale[key].Value;

                public string Show(object column) => Label("Tomorrow") + Label(column.ToString()!);
            }
            """);
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        var loader = new StubProjectLoader(new LoadedProject(project, CompilationTestFactory.ReferencedFiles("Scratch", source), false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        var unread = Assert.Single(result.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Equal((LintingCodes.MissingLocalization, 9), (diagnostic.Code, diagnostic.Line)),
            () => Assert.StartsWith("'Tomorrow' has no entry", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Equal(7, unread.Line),
            () => Assert.Equal(["keyFromParameter"], unread.Reasons),
            () => Assert.Contains("the parameter 'key'", unread.Explanation, StringComparison.Ordinal),
            () => Assert.DoesNotContain("localeKeys", unread.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_key_left_out_of_the_files_of_the_assembly_declaring_the_type()
    {
        // Arrange — the lookup sits in one project and reads a type the other declares, whose files the runtime reads.
        using var directory = new TempDirectory();
        var (widgets, widgetsProject) = WidgetsProject(directory, LocalizationFileFakeData.Valid);
        var appProject = directory.Write(Path.Combine("App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine("App", "Page.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Contoso.Widgets.Widget> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", source).AddReferences(CompilationTestFactory.MetadataOf(widgets));
        var loader = new StubProjectLoader(new LoadedProject(appProject, app, false, false), widgetsProject);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MissingLocalization, diagnostic.Code),
            () => Assert.Equal(source, diagnostic.Path),
            () => Assert.Contains("'Contoso.Widgets.Widget' in 'he'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_read_a_type_in_its_own_assembly_rather_than_one_declaring_the_same_name()
    {
        // Arrange — the app declares a type of the same full name whose file answers the key; the lookup reads the other assembly's.
        using var directory = new TempDirectory();
        var (widgets, widgetsProject) = WidgetsProject(directory, LocalizationFileFakeData.Valid);
        var appProject = directory.Write(Path.Combine("App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("App", ".locales", "Contoso.Widgets.Widget.he.json"), LocalizationFileFakeData.WithSection("he", "Contoso.Widgets.Widget", "Tomorrow", "מחר"));
        var source = directory.Write(Path.Combine("App", "Page.cs"), """
            extern alias widgets;

            using Forma.Framework.Localization;

            namespace Contoso.Widgets
            {
                public sealed class Widget;
            }

            namespace Contoso.App
            {
                public sealed class Page
                {
                    private IStringLocale<widgets::Contoso.Widgets.Widget> L { get; } = default!;

                    public void Show() => _ = L["Tomorrow"];
                }
            }
            """);
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", source).AddReferences(CompilationTestFactory.MetadataOf(widgets).WithAliases(["widgets"]));
        var loader = new StubProjectLoader(new LoadedProject(appProject, app, false, false), widgetsProject);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingLocalization && diagnostic.Path == source);
    }

    [Fact]
    public async Task Should_leave_a_key_of_a_type_no_project_of_the_run_builds_alone()
    {
        // Arrange — the assembly declaring the type is read as metadata alone, so none of its entries can be read.
        using var directory = new TempDirectory();
        var (widgets, _) = WidgetsProject(directory, LocalizationFileFakeData.Valid);
        var appProject = directory.Write(Path.Combine("App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("App", ".locales", "Page.he.json"), LocalizationFileFakeData.Valid);
        var source = directory.Write(Path.Combine("App", "Page.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Contoso.Widgets.Widget> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", source).AddReferences(CompilationTestFactory.MetadataOf(widgets));
        var loader = new StubProjectLoader(new LoadedProject(appProject, app, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingLocalization);
    }

    [Fact]
    public async Task Should_leave_a_key_an_applications_file_for_the_declaring_assembly_answers_alone()
    {
        // Arrange — the runtime lays an application's files for another assembly over that assembly's own.
        using var directory = new TempDirectory();
        var (widgets, widgetsProject) = WidgetsProject(directory, LocalizationFileFakeData.Valid);
        var appProject = directory.Write(Path.Combine("App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("App", ".locales", "he", "Contoso.Widgets.json"), LocalizationFileFakeData.WithSection("he", "Widget", "Tomorrow", "מחר"));
        var source = directory.Write(Path.Combine("App", "Program.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public static class Program
            {
                private static IStringLocale<Contoso.Widgets.Widget> L { get; } = default!;

                public static void Main() => _ = L["Tomorrow"];
            }
            """);
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", source).AddReferences(CompilationTestFactory.MetadataOf(widgets));
        app = app.WithOptions(app.Options.WithOutputKind(OutputKind.ConsoleApplication));
        var loader = new StubProjectLoader(new LoadedProject(appProject, app, false, false), widgetsProject);

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.MissingLocalization);
    }

    [Fact]
    public async Task Should_report_a_type_an_applications_file_localizes_in_each_culture_of_its_assembly_the_file_leaves_out()
    {
        // Arrange — the library localizes only Gadget, in Hebrew and Spanish, and the application gives Widget Hebrew alone.
        using var directory = new TempDirectory();
        var widgetsProject = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".locales", "Gadget.he.json"), LocalizationFileFakeData.Valid);
        directory.Write(Path.Combine("Widgets", ".locales", "Gadget.es.json"), LocalizationFileFakeData.ForCulture("es", "Today", "hoy"));
        var widgets = CompilationTestFactory.Referenced("namespace Contoso.Widgets; public sealed class Widget; public sealed class Gadget;").WithAssemblyName("Contoso.Widgets");
        var appProject = directory.Write(Path.Combine("App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("App", ".locales", "he", "Contoso.Widgets.json"), LocalizationFileFakeData.WithSection("he", "Widget", "Tomorrow", "מחר"));
        var source = directory.Write(Path.Combine("App", "Program.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public static class Program
            {
                private static IStringLocale<Contoso.Widgets.Widget> L { get; } = default!;

                public static void Main() => _ = L["Tomorrow"];
            }
            """);
        var app = CompilationTestFactory.ReferencedFiles("Contoso.App", source).AddReferences(CompilationTestFactory.MetadataOf(widgets));
        app = app.WithOptions(app.Options.WithOutputKind(OutputKind.ConsoleApplication));
        var loader = new StubProjectLoader(new LoadedProject(appProject, app, false, false), new LoadedProject(widgetsProject, widgets, false, false));

        // Act
        var result = await LintingServiceTestFactory.Create(directory.Root, LintingSeverity.Warning, loader).RunAsync(TestContext.Current.CancellationToken);

        // Assert
        var diagnostic = Assert.Single(result.Diagnostics, diagnostic => diagnostic.Code == LintingCodes.UnlocalizedType);
        Assert.Contains("no entries in 'es'", diagnostic.Message, StringComparison.Ordinal);
    }

    // A library declaring Contoso.Widgets.Widget, which looks 'Tomorrow' up, and Contoso.Widgets.Gadget, with the given files beside them,
    // under its own folder of the run.
    private static (Compilation Compilation, LoadedProject Project, string Source) LibraryProject(TempDirectory directory, params (string Name, string Content)[] files)
    {
        var path = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        foreach (var (name, content) in files)
        {
            directory.Write(Path.Combine("Widgets", ".locales", name), content);
        }

        var source = directory.Write(Path.Combine("Widgets", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.Widgets;

            public sealed class Widget
            {
                private IStringLocale<Widget> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }

            public sealed class Gadget;
            """);
        var compilation = CompilationTestFactory.ReferencedFiles("Contoso.Widgets", source);

        return (compilation, new LoadedProject(path, compilation, false, false) { LocaleFileFormats = LibraryFormats }, source);
    }

    // The F# library Contoso.Widgets, whose code the run doesn't read, with the files given in its folder of locale files, and the
    // application Contoso.App, whose Page looks 'Tomorrow' up for the library's Widget through the library's built assembly, referencing
    // the packs given and building the sources given beside its page.
    private static (LoadedProject Library, LoadedProject Application, string Page) UnreadLibraryAndApplication(
        TempDirectory directory,
        (string Name, string Content)[] files,
        Compilation[]? packs = null,
        string[]? sources = null)
    {
        var libraryPath = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.fsproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        foreach (var (name, content) in files)
        {
            directory.Write(Path.Combine("Widgets", ".locales", name), content);
        }

        var built = CompilationTestFactory.Referencing("Contoso.Widgets", [], "namespace Contoso.Widgets; public sealed class Widget;");
        var page = directory.Write(Path.Combine("App", "Page.cs"), """
            using Contoso.Widgets;
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Widget> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);

        var application = Application("Contoso.App", built, [page, .. sources ?? []]).AddReferences((packs ?? []).Select(CompilationTestFactory.MetadataOf));

        return (
            new LoadedProject(libraryPath, null, false, false) { ReferenceCompilation = CompilationTestFactory.Referencing("Contoso.Widgets", []), LocaleFileFormats = [LibraryFormats[0]] },
            new LoadedProject(directory.Write(Path.Combine("App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), application, false, false),
            page);
    }

    // An application referencing the library, reading through the line backend.
    private static LoadedProject LineApplication(TempDirectory directory, string name, Compilation library)
        => LineProject(directory.Write(Path.Combine(name, $"{name}.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), Application(name, library));

    // An application referencing the library, reading through Forma's JSON.
    private static LoadedProject JsonApplication(TempDirectory directory, string name, Compilation library)
        => new(directory.Write(Path.Combine(name, $"{name}.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), Application(name, library), false, false);

    // An application referencing the library, building the sources given beside its entry point.
    private static Compilation Application(string name, Compilation library, params string[] paths)
    {
        var compilation = CompilationTestFactory.Referencing(name, [CompilationTestFactory.MetadataOf(library)], "public static class Program { public static void Main() { } }")
            .AddSyntaxTrees(paths.Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path)));

        return compilation.WithOptions(compilation.Options.WithOutputKind(OutputKind.ConsoleApplication));
    }

    // The library Contoso.Widgets, with a Hebrew file for its Widget lacking 'Tomorrow', and the application Contoso.App, whose Page looks
    // 'Tomorrow' up for Widget, and whose format throws reading its own Hebrew file of the name given in its folder of locale files.
    private static StubProjectLoader ApplicationLookingUpALibraryType(TempDirectory directory, string throwingFileName)
    {
        var libraryPath = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.loc"), LineFile("he", "Today=Hayom"));
        var library = CompilationTestFactory.Referenced("namespace Contoso.Widgets; public sealed class Widget;").WithAssemblyName("Contoso.Widgets");
        var page = directory.Write(Path.Combine("Contoso.App", "Page.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Contoso.Widgets.Widget> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);
        directory.Write(Path.Combine("Contoso.App", ".locales", throwingFileName), LineFile("he", "Today=Hayom"));
        var backend = LocaleBackendTestFactory.Shared($"Contoso.Backend.{Path.GetFileNameWithoutExtension(throwingFileName).Replace(".", string.Empty, StringComparison.Ordinal)}", LocaleBackendTestFactory.LineBackend(reading: ThrowsIn($"Contoso.App/.locales/{throwingFileName}")));
        var app = LineProject(directory.Write(Path.Combine("Contoso.App", "Contoso.App.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />"""), Application("Contoso.App", library, page), backend);

        return new StubProjectLoader(new LoadedProject(libraryPath, library, false, false) { LocaleFileFormats = LibraryFormats }, app);
    }

    // A locale pack beneath the run's folder, its build giving the line backend's format, which it compiles without, embedding a line file that gives Contoso.App's Page 'Tomorrow'
    // in Hebrew.
    private static (Compilation Compilation, LoadedProject Project) LinePack(TempDirectory directory)
    {
        var path = directory.Write(Path.Combine("Packs", "Contoso.App.Locales.Hebrew.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var file = directory.Write(Path.Combine("Packs", "Contoso.App", "Page.he.loc"), LineFile("he", "Tomorrow=Machar"));
        var compilation = CompilationTestFactory.Referencing("Contoso.App.Locales.Hebrew", []);

        return (compilation, new LoadedProject(path, compilation, false, false, EmbeddedResourceNames: new Dictionary<string, string> { [Path.GetFullPath(file)] = "Contoso.App/Page.he.loc" }, IsLocalePack: true) { LocaleFileFormats = [LineFormatItem] });
    }

    // A source recording the line pack in the application building it, as the build file of a pack's package writes it.
    private static string WritePackRecord(TempDirectory directory)
        => directory.Write("Packs.cs", """[assembly: Forma.Framework.Localization.LocalePack("Contoso.App.Locales.Hebrew")]""");

    // A file of the line backend for the culture, holding the one name=value line given.
    private static string LineFile(string culture, string entry)
        => $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: {culture};\n{entry}";

    // A library declaring Contoso.Widgets.Widget, with a Hebrew file for it, written under its own folder of the run.
    private static (Compilation Compilation, LoadedProject Project) WidgetsProject(TempDirectory directory, string hebrew)
    {
        var path = directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        directory.Write(Path.Combine("Widgets", ".locales", "Widget.he.json"), hebrew);
        var compilation = CompilationTestFactory.Referenced("namespace Contoso.Widgets; public sealed class Widget;").WithAssemblyName("Contoso.Widgets");

        return (compilation, new LoadedProject(path, compilation, false, false));
    }

    // A project whose build reads its '.json' files through a format the tool doesn't carry, which has no runtime assembly to load.
    private static LoadedProject ReadingCustomJson(string path, IReadOnlyDictionary<string, string> resourceNames)
        => new(path, CompilationTestFactory.Referencing("Scratch", [LocaleBackendTestFactory.Declaring("Vendor.Formats", "Vendor.Formats.CustomJsonFormat", ".json")], "namespace Scratch.Components; public sealed class Widget;"), false, false, EmbeddedResourceNames: resourceNames)
        {
            LocaleFileFormats = [new(".json", "Vendor.Formats.CustomJsonFormat", IsOwn: false)],
        };

    // A project reading its files through the line backend, a format the tool doesn't carry, for '.loc' files.
    // A statement a test backend runs to throw.
    private const string ThrowsNotHere = "if (fileName.Length > 0) { throw new System.InvalidOperationException(\"Not here.\"); }";

    // A statement a test backend runs to throw on a file whose path ends with the one given, written with forward slashes.
    private static string ThrowsIn(string pathEnd)
        => $$"""if (fileName.Replace('\\', '/').EndsWith("{{pathEnd}}", System.StringComparison.Ordinal)) { throw new System.InvalidOperationException("Not here."); }""";

    private static LoadedProject LineProject(string path, Compilation compilation, MetadataReference? backend = null)
        => new(path, LocaleBackendTestFactory.WithoutJson(compilation).AddReferences(backend ?? LocaleBackendTestFactory.Shared("Contoso.Backend", LocaleBackendTestFactory.LineBackend())), false, false)
        {
            LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, LocalizationRuntime.Version),
        };

    private static string WritePage(TempDirectory directory)
        => directory.Write("Page.cs", """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Page
            {
                private IStringLocale<Page> L { get; } = default!;

                public void Show() => _ = L["Tomorrow"];
            }
            """);

    // A backend declaring a format for '.yaml' files, which the tool doesn't carry.
    private static MetadataReference YamlBackend()
        => LocaleBackendTestFactory.Declaring("Vendor.Yaml", "Vendor.Yaml.YamlFormat", ".yaml");

    // A project building nothing, taking the given version of the runtime's localization core as a package.
    // A project on the version of the runtime given, whose build gives Forma's JSON.
    private static LoadedProject OnRuntime(string path, string version)
        => new(path, CompilationTestFactory.Referenced().WithAssemblyName("Scratch"), false, false) { LocalizationRuntime = new(LocalizationRuntimeSource.Package, version) };

    // A project of its own folder, whose host registers its services with the members given and whose page reads its title through
    // Microsoft's localizer with the lookup given.
    private static LoadedProject Localized(TempDirectory directory, string name, string registrations, string lookup)
    {
        var project = directory.Write(Path.Combine(name, $"{name}.csproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var source = directory.Write(Path.Combine(name, "Page.cs"), $$"""
            using Microsoft.Extensions.DependencyInjection;

            {{StringLocalizerFakeData.Declarations}}
            namespace {{name}}
            {
                public static class Host
                {
            {{registrations}}
                }

                public sealed class Page(Microsoft.Extensions.Localization.IStringLocalizer<Page> localizer)
                {
                    private string Column { get; } = "Name";

                    public string Title => {{lookup}}.Value;
                }
            }
            """);
        directory.Write(Path.Combine(name, ".locales", "Page.he.json"), LocalizationFileFakeData.Valid);

        return new LoadedProject(project, CompilationTestFactory.ReferencedFiles(name, source), false, false);
    }

}
