namespace Forma.Locali.Tests.Sources;

using System.Globalization;

using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

public sealed class ProjectLocaleFilesTests
{
    [Fact]
    public void Should_name_a_file_for_its_folder_position_under_the_root()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Components", "Explorer", ".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var resolved = Assert.Single(Resolve(directory, Compile("namespace Scratch;"), file).Files);

        // Assert
        Assert.Multiple(
            () => Assert.Equal("Scratch/Components/Explorer/.locales/he.json", resolved.Name),
            () => Assert.Equal(CultureInfo.GetCultureInfo("he"), resolved.Culture));
    }

    [Fact]
    public void Should_name_a_file_under_the_root_namespace_rather_than_the_assembly_name()
    {
        // Arrange — an AddOn embeds under the namespace it borrows, not its own name.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Emojis", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), Compile("namespace Scratch;"), false, false, "Forma.Framework");

        // Act
        var resolved = Assert.Single(ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!.Files);

        // Assert
        Assert.Equal("Forma.Framework/Emojis/.locales/he.json", resolved.Name);
    }

    [Theory]
    [InlineData("my-folder")]
    [InlineData("My Folder")]
    [InlineData("2024")]
    public void Should_name_a_file_as_the_build_does_when_the_projects_items_were_not_read(string folder)
    {
        // Arrange — the build embeds a locale file under the root namespace and its path, every folder as written.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(folder, ".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var resolved = Assert.Single(Resolve(directory, Compile("namespace Scratch;"), file).Files);

        // Assert
        Assert.Equal($"Scratch/{folder}/.locales/he.json", resolved.Name);
    }

    [Fact]
    public void Should_skip_a_file_in_a_hidden_folder_when_the_projects_items_were_not_read()
    {
        // Arrange — the build takes no locale file from a folder whose name starts with a dot, but for a folder of locale files.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".config", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var resolved = Resolve(directory, Compile("namespace Scratch;"), file);

        // Assert
        Assert.Empty(resolved.Files);
    }

    [Fact]
    public void Should_read_a_files_culture_from_a_culture_folder()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "es", "Components.json"), LocalizationFileFakeData.ForCulture("es", "Today", "Hoy"));

        // Act
        var resolved = Assert.Single(Resolve(directory, Compile("namespace Scratch;"), file).Files);

        // Assert
        Assert.Equal(CultureInfo.GetCultureInfo("es"), resolved.Culture);
    }

    [Fact]
    public void Should_read_a_file_by_the_name_the_build_gives_it()
    {
        // Arrange — a project may give a file a name of its own, which the build embeds it under.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Widgets", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Contoso.Widgets..locales.he.json" };
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), Compile("namespace Scratch;"), false, false, EmbeddedResourceNames: resourceNames);

        // Act
        var resolved = Assert.Single(ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!.Files);

        // Assert
        Assert.Equal("Contoso.Widgets..locales.he.json", resolved.Name);
    }

    [Fact]
    public void Should_read_the_files_in_the_folder_of_locale_files_its_config_names()
    {
        // Arrange — the runtime reads each name without the folder the assembly's config names.
        using var directory = new TempDirectory();
        var config = directory.Write(".locale.json", """{ "localesDir": ".strings" }""");
        var rootFile = directory.Write(Path.Combine(".strings", "he.json"), LocalizationFileFakeData.Valid);
        var uploadsFile = directory.Write(Path.Combine("Uploads", ".strings", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string>
        {
            [Path.GetFullPath(config)] = "Contoso.Library/.locale.json",
            [Path.GetFullPath(rootFile)] = "Contoso.Library/.strings/he.json",
            [Path.GetFullPath(uploadsFile)] = "Contoso.Library/Uploads/.strings/he.json",
        };
        var project = new LoadedProject(Path.Combine(directory.Root, "Contoso.Library.csproj"), CompilationTestFactory.Building("Contoso.Library"), false, false, EmbeddedResourceNames: resourceNames);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [config, rootFile, uploadsFile])!;

        // Assert
        Assert.Equal(
            [("Contoso.Library/.strings/he.json", "he"), ("Contoso.Library/Uploads/.strings/he.json", "he")],
            resolved.Files.Select(file => (file.Name, file.Culture.Name)));
    }

    [Fact]
    public void Should_name_a_file_in_the_folder_of_locale_files_its_config_names_when_the_projects_items_were_not_read()
    {
        // Arrange — the build takes the files beneath the folders the config names, in order, though one starts with a dot.
        using var directory = new TempDirectory();
        directory.Write(".locale.json", """{ "localesDir": ".i18n/strings" }""");
        var file = directory.Write(Path.Combine("Uploads", ".i18n", "strings", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var resolved = Assert.Single(Resolve(directory, Compile("namespace Scratch;"), file).Files);

        // Assert
        Assert.Multiple(
            () => Assert.Equal("Scratch/Uploads/.i18n/strings/he.json", resolved.Name),
            () => Assert.Equal(CultureInfo.GetCultureInfo("he"), resolved.Culture));
    }

    [Fact]
    public void Should_read_the_root_config_under_the_root_namespace_when_the_projects_items_were_not_read()
    {
        // Arrange — the build embeds the config under the root namespace, which a project may declare apart from its assembly
        // name, so the assembly's names begin there and the file at the root stands for the assembly's root.
        using var directory = new TempDirectory();
        directory.Write(".locale.json", """{ "localesDir": ".strings" }""");
        var file = directory.Write(Path.Combine(".strings", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "היום"));
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), Compile("namespace Scratch;"), false, false, "Contoso.Components");

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Assert
        Assert.Single(resolved.Read("Scratch.Widget", CultureInfo.GetCultureInfo("he")));
    }

    [Fact]
    public void Should_skip_a_locales_folder_its_config_names_another_for_when_the_projects_items_were_not_read()
    {
        // Arrange — once the config names another folder of locale files, the build takes none from .locales.
        using var directory = new TempDirectory();
        directory.Write(".locale.json", """{ "localesDir": ".strings" }""");
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);

        // Act
        var resolved = Resolve(directory, Compile("namespace Scratch;"), file);

        // Assert
        Assert.Empty(resolved.Files);
    }

    [Theory]
    [InlineData("es-419.json")]
    [InlineData("ResourceFormatter.es-419.json")]
    public void Should_carry_the_culture_the_file_name_gives_it(string name)
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(name, LocalizationFileFakeData.ForCulture("es-419", "Today", "hoy"));

        // Act
        var resolved = Assert.Single(Resolve(directory, Compile("namespace Scratch;"), file).Files);

        // Assert
        Assert.Equal(CultureInfo.GetCultureInfo("es-419"), resolved.Culture);
    }

    [Fact]
    public void Should_skip_a_file_carrying_no_recognised_culture()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write("launchSettings.json", LocalizationFileFakeData.Valid);

        // Act
        var resolved = Resolve(directory, Compile("namespace Scratch;"), file);

        // Assert
        Assert.Empty(resolved.Files);
    }

    [Fact]
    public void Should_skip_a_file_the_runtime_cannot_read()
    {
        // Arrange — an unreadable file is the file rules' business, and the runtime reads nothing from it.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Unmarked);

        // Act
        var resolved = Resolve(directory, Compile("namespace Scratch;"), file);

        // Assert
        Assert.Empty(resolved.Files);
    }

    [Fact]
    public void Should_skip_a_file_the_project_does_not_embed()
    {
        // Arrange — the host's own folder is copied beside the application and localizes other assemblies' types.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Forma.Blazor", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), Compile("namespace Scratch;"), false, false, EmbeddedResourceNames: new Dictionary<string, string>());

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Assert
        Assert.Empty(resolved.Files);
    }

    [Fact]
    public void Should_skip_a_file_a_satellite_holds_under_another_cultures_name()
    {
        // Arrange — the 'he' satellite holds the file under a name whose culture is 'es', which no culture's reading lists.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "es", "Widget.he.json"), LocalizationFileFakeData.ForCulture("es", "Today", "Hoy"));
        var fullPath = Path.GetFullPath(file);
        var project = new LoadedProject(
            Path.Combine(directory.Root, "Scratch.csproj"),
            Compile("namespace Scratch;"),
            false,
            false,
            EmbeddedResourceNames: new Dictionary<string, string> { [fullPath] = "Scratch/.locales/es/Widget.he.json" },
            SatelliteCultures: new Dictionary<string, string> { [fullPath] = "he" });

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Assert
        Assert.Empty(resolved.Files);
    }

    [Fact]
    public void Should_read_a_file_an_application_embeds_for_another_assembly_as_its_own_too()
    {
        // Arrange — the build embeds every locale file alike, and the assembly's own source reads each.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Forma.Blazor", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Scratch/.locales/Forma.Blazor/he.json" };
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), Compile("namespace Scratch;"), false, false, EmbeddedResourceNames: resourceNames);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Assert
        Assert.Single(resolved.Files);
    }

    [Theory]
    [InlineData(OutputKind.ConsoleApplication)]
    [InlineData(OutputKind.WindowsApplication)]
    public void Should_take_a_project_building_an_executable_for_an_application(OutputKind outputKind)
    {
        // Arrange — an executable runs as the entry assembly, which the runtime reads as the application.
        using var directory = new TempDirectory();
        var compilation = Compile("namespace Scratch;");

        // Act
        var resolved = Resolve(directory, compilation.WithOptions(compilation.Options.WithOutputKind(outputKind)));

        // Assert
        Assert.True(resolved.IsApplication);
    }

    [Fact]
    public void Should_take_a_library_its_build_marks_for_an_application()
    {
        // Arrange — where no entry assembly runs, as on Android, the runtime reads the assembly the build marked.
        using var directory = new TempDirectory();
        var compilation = CompilationTestFactory.Referenced("""[assembly: Forma.Framework.Localization.LocaleApplicationAttribute("Scratch")]""");

        // Act
        var resolved = Resolve(directory, compilation);

        // Assert
        Assert.True(resolved.IsApplication);
    }

    [Fact]
    public void Should_take_a_library_no_build_marks_for_no_application()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var resolved = Resolve(directory, CompilationTestFactory.Referenced("namespace Scratch;"));

        // Assert
        Assert.False(resolved.IsApplication);
    }

    [Fact]
    public void Should_list_every_type_the_project_declares()
    {
        // Arrange
        using var directory = new TempDirectory();
        var compilation = Compile("""
            namespace Scratch.Bars;

            public sealed class Outer
            {
                public sealed class Inner<TValue>;
            }
            """);

        // Act
        var resolved = Resolve(directory, compilation);

        // Assert
        Assert.Equal(["Scratch.Bars.Outer", "Scratch.Bars.Outer.Inner"], resolved.TypeNames);
    }

    [Fact]
    public void Should_resolve_nothing_when_the_project_failed_to_load()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), null, false, false);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid)]);

        // Assert
        Assert.Null(resolved);
    }

    [Fact]
    public void Should_read_a_pack_folder_naming_the_project_for_its_types()
    {
        // Arrange — the pack's folder for the assembly is laid out by namespace, and its sections name the types.
        using var directory = new TempDirectory();
        var target = Target(directory, Compile("namespace Contoso.Widgets.Bars; public sealed class Widget;"));
        var packFile = directory.Write(Path.Combine(LocalePackTestFactory.Folder, "Contoso.Widgets", "Bars", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "היום"));
        var pack = LocalePackTestFactory.Resolve(directory, target, packFile);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], target, [], [pack])!;

        // Assert
        var entry = Assert.Single(resolved.Read("Contoso.Widgets.Bars.Widget", CultureInfo.GetCultureInfo("he")));
        Assert.Multiple(
            () => Assert.Single(resolved.Packs),
            () => Assert.Empty(resolved.EmbeddedFiles),
            () => Assert.Equal([packFile], resolved.Files.Select(file => file.Path)),
            () => Assert.Equal(["he"], resolved.Cultures.Select(culture => culture.Name)),
            () => Assert.Equal("Today", entry.Key),
            () => Assert.Equal(packFile, resolved.GetFile(entry.FileName)!.Path),
            () => Assert.Equal(["Contoso.Widgets.Bars"], resolved.GetAnchorNames(resolved.Files[0])));
    }

    [Fact]
    public void Should_lay_a_pack_folder_out_by_the_root_namespace_the_project_declares()
    {
        // Arrange — the runtime counts the pack's anchors from the root namespace the project's own config declares, not from the assembly's name.
        using var directory = new TempDirectory();
        var config = directory.Write(Path.Combine("Widgets", ".locale.json"), """{ "rootNamespace": "Contoso.Components.Widgets" }""");
        var target = Target(directory, CompilationTestFactory.Building("Contoso.Widgets", "namespace Contoso.Components.Widgets.Bars; public sealed class Widget;"), new Dictionary<string, string> { [Path.GetFullPath(config)] = "Contoso.Widgets/.locale.json" });
        var packFile = directory.Write(Path.Combine(LocalePackTestFactory.Folder, "Contoso.Widgets", "Bars", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "היום"));
        var pack = LocalePackTestFactory.Resolve(directory, target, packFile);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], target, [config], [pack])!;

        // Assert
        Assert.Multiple(
            () => Assert.Equal(["Contoso.Components.Widgets.Bars"], resolved.GetAnchorNames(resolved.Files[0])),
            () => Assert.Single(resolved.Read("Contoso.Components.Widgets.Bars.Widget", CultureInfo.GetCultureInfo("he"))));
    }

    [Fact]
    public void Should_read_a_pack_without_locales_whatever_folder_the_projects_config_names()
    {
        // Arrange — the runtime reads every pack's names without .locales, whatever the project it localizes names for its own.
        using var directory = new TempDirectory();
        var config = directory.Write(Path.Combine("Widgets", ".locale.json"), """{ "localesDir": ".strings" }""");
        var target = Target(directory, Compile("namespace Contoso.Widgets.Bars; public sealed class Widget;"), new Dictionary<string, string> { [Path.GetFullPath(config)] = "Contoso.Widgets/.locale.json" });
        var packFile = directory.Write(Path.Combine(LocalePackTestFactory.Folder, "Contoso.Widgets", "Bars", ".locales", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "היום"));
        var pack = LocalePackTestFactory.Resolve(directory, target, packFile);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], target, [config], [pack])!;

        // Assert
        Assert.Single(resolved.Read("Contoso.Widgets.Bars.Widget", CultureInfo.GetCultureInfo("he")));
    }

    [Fact]
    public void Should_read_the_projects_own_files_before_a_packs()
    {
        // Arrange — the runtime reads an assembly's embedded files first, then each pack, so a pack's entry overrides the assembly's own.
        using var directory = new TempDirectory();
        var own = directory.Write(Path.Combine("Widgets", "Bars", ".locales", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "היום"));
        var target = Target(directory, Compile("namespace Contoso.Widgets.Bars; public sealed class Widget;"), new Dictionary<string, string> { [Path.GetFullPath(own)] = "Contoso.Widgets/Bars/.locales/he.json" });
        var packFile = directory.Write(Path.Combine(LocalePackTestFactory.Folder, "Contoso.Widgets", "Bars", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "מחר"));
        var pack = LocalePackTestFactory.Resolve(directory, target, packFile);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], target, [own], [pack])!;

        // Assert
        var entries = resolved.Read("Contoso.Widgets.Bars.Widget", CultureInfo.GetCultureInfo("he"));
        Assert.Equal([own, packFile], entries.Select(entry => resolved.GetFile(entry.FileName)!.Path));
    }

    [Fact]
    public void Should_leave_a_pack_folder_naming_another_assembly_out()
    {
        // Arrange
        using var directory = new TempDirectory();
        var target = Target(directory, Compile("namespace Contoso.Widgets; public sealed class Widget;"));
        var packFile = directory.Write(Path.Combine(LocalePackTestFactory.Folder, "Contoso.Gadgets", "he.json"), LocalizationFileFakeData.Valid);
        var pack = LocalePackTestFactory.Resolve(directory, target, packFile);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], target, [], [pack])!;

        // Assert
        Assert.Multiple(
            () => Assert.Empty(resolved.Packs),
            () => Assert.Empty(resolved.Files));
    }

    [Fact]
    public void Should_resolve_nothing_for_a_locale_pack()
    {
        // Arrange — a pack embeds its files for the assemblies its folders are named for, and declares no type to read them.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Contoso.Widgets", "Bars", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string> { [Path.GetFullPath(file)] = "Contoso.Widgets/Bars/he.json" };
        var project = new LoadedProject(Path.Combine(directory.Root, "Contoso.Widgets.Locales.Hebrew.csproj"), Compile(string.Empty), false, false, EmbeddedResourceNames: resourceNames, IsLocalePack: true);

        // Act
        var resolved = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file]);

        // Assert
        Assert.Null(resolved);
    }

    private static Compilation Compile(string source)
        => CompilationTestFactory.Unreferenced(source);

    // A project a pack may name, in a folder of its own beside the pack's, building Contoso.Widgets.
    private static LoadedProject Target(TempDirectory directory, Compilation compilation, IReadOnlyDictionary<string, string>? resourceNames = null)
        => new(Path.Combine(directory.Root, "Widgets", "Contoso.Widgets.csproj"), compilation.WithAssemblyName("Contoso.Widgets"), false, false, EmbeddedResourceNames: resourceNames ?? new Dictionary<string, string>());

    private static ProjectLocalization Resolve(TempDirectory directory, Compilation compilation, params string[] files)
        => ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), compilation, false, false), files)!;
}
