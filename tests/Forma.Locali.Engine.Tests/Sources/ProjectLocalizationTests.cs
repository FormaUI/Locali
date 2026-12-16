namespace Forma.Locali.Tests.Sources;

using System.Globalization;

using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

public sealed class ProjectLocalizationTests
{
    [Fact]
    public void Should_name_a_referenced_assembly_a_files_name_starts_with()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Forma.Framework.Localization", "Components", "he.json"), LocalizationFileFakeData.Valid);
        var localization = Resolve(directory, CompilationTestFactory.Referenced("namespace Scratch;"), file);

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Equal(["Forma.Framework.Localization"], named);
    }

    [Fact]
    public void Should_name_the_projects_own_assembly_where_a_files_name_starts_with_it()
    {
        // Arrange — an application reads its own files for its own types by its own name too.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "es", "Scratch", "Components.json"), LocalizationFileFakeData.ForCulture("es", "Today", "Hoy"));
        var localization = Resolve(directory, CompilationTestFactory.Unreferenced("namespace Scratch;"), file);

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Equal(["Scratch"], named);
    }

    [Fact]
    public void Should_name_an_assembly_a_project_of_the_run_builds()
    {
        // Arrange — a Web App's client may word its server's strings, an assembly it does not reference.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Contoso.Server", "he.json"), LocalizationFileFakeData.Valid);
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), CompilationTestFactory.Unreferenced("namespace Scratch;"), false, false);
        var localization = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file], builtAssemblies: [new BuiltAssembly("Contoso.Server", [], "Contoso.Server")])!;

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Equal(["Contoso.Server"], named);
    }

    [Fact]
    public void Should_name_an_assembly_whatever_paths_the_projects_config_states()
    {
        // Arrange — the paths an application states read its own types, and its files for other assemblies are read by the default reading.
        using var directory = new TempDirectory();
        var config = directory.Write(".locale.json", """{ "paths": ["$RootDir/strings-$Culture/$AnchorName$Extension"] }""");
        var file = directory.Write(Path.Combine(".locales", "Forma.Framework.Localization", "he.json"), LocalizationFileFakeData.Valid);
        var resourceNames = new Dictionary<string, string>
        {
            [Path.GetFullPath(config)] = "Scratch/.locale.json",
            [Path.GetFullPath(file)] = "Scratch/.locales/Forma.Framework.Localization/he.json",
        };
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), CompilationTestFactory.Referenced("namespace Scratch;"), false, false, EmbeddedResourceNames: resourceNames);
        var localization = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Equal(["Forma.Framework.Localization"], named);
    }

    [Fact]
    public void Should_name_no_assembly_for_a_file_laid_out_by_the_projects_own_namespaces()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Components", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var localization = Resolve(directory, CompilationTestFactory.Referenced("namespace Scratch.Components;"), file);

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Empty(named);
    }

    [Fact]
    public void Should_name_no_assembly_for_a_file_an_item_of_the_projects_own_names_with_dots()
    {
        // Arrange — the runtime reads an application's files for other assemblies beneath its root and a /, which the SDK's name, every folder made a dot, is not.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Forma.Framework.Localization", "he.json"), LocalizationFileFakeData.Valid);
        var compilation = CompilationTestFactory.Referenced("namespace Scratch;");
        var project = new LoadedProject(
            Path.Combine(directory.Root, "Scratch.csproj"),
            compilation.WithOptions(compilation.Options.WithOutputKind(OutputKind.ConsoleApplication)),
            false,
            false,
            EmbeddedResourceNames: new Dictionary<string, string> { [Path.GetFullPath(file)] = "Scratch..locales.Forma.Framework.Localization.he.json" });
        var localization = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Empty(named);
    }

    [Fact]
    public void Should_name_an_assembly_a_marked_applications_file_names_beneath_the_root_namespace_its_mark_records()
    {
        // Arrange — the build names the files under the root namespace Contoso.Web and records it on the mark, which the runtime begins the names at.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Forma.Framework.Localization", "he.json"), LocalizationFileFakeData.Valid);
        var compilation = CompilationTestFactory.Referenced("""[assembly: Forma.Framework.Localization.LocaleApplicationAttribute("Contoso.Web")]""").WithAssemblyName("Contoso.Host");
        var project = new LoadedProject(Path.Combine(directory.Root, "Contoso.Host.csproj"), compilation, false, false, RootNamespace: "Contoso.Web");
        var localization = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Equal(["Forma.Framework.Localization"], named);
    }

    [Fact]
    public void Should_name_no_assembly_for_an_unmarked_applications_file_beneath_a_root_namespace_apart_from_its_name()
    {
        // Arrange — with no mark, the runtime begins an application's names at its name, Contoso.Host, which the build's name does not start with.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Forma.Framework.Localization", "he.json"), LocalizationFileFakeData.Valid);
        var compilation = CompilationTestFactory.Referenced("namespace Contoso.Web;").WithAssemblyName("Contoso.Host");
        var project = new LoadedProject(
            Path.Combine(directory.Root, "Contoso.Host.csproj"),
            compilation.WithOptions(compilation.Options.WithOutputKind(OutputKind.ConsoleApplication)),
            false,
            false,
            RootNamespace: "Contoso.Web");
        var localization = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Empty(named);
    }

    [Fact]
    public void Should_name_an_assembly_a_marked_applications_file_names_beneath_where_its_config_puts_its_names()
    {
        // Arrange — the config's rootDir begins the names at Contoso.Web/Strings, whatever the mark records.
        using var directory = new TempDirectory();
        var config = directory.Write(".locale.json", """{ "rootDir": "Strings" }""");
        var file = directory.Write(Path.Combine("Strings", ".locales", "Forma.Framework.Localization", "he.json"), LocalizationFileFakeData.Valid);
        var compilation = CompilationTestFactory.Referenced("""[assembly: Forma.Framework.Localization.LocaleApplicationAttribute("Contoso.Web")]""").WithAssemblyName("Contoso.Web");
        var project = new LoadedProject(
            Path.Combine(directory.Root, "Contoso.Web.csproj"),
            compilation,
            false,
            false,
            EmbeddedResourceNames: new Dictionary<string, string>
            {
                [Path.GetFullPath(config)] = "Contoso.Web/.locale.json",
                [Path.GetFullPath(file)] = "Contoso.Web/Strings/.locales/Forma.Framework.Localization/he.json",
            });
        var localization = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file])!;

        // Act
        var named = localization.GetNamedAssemblies(Assert.Single(localization.Files));

        // Assert
        Assert.Equal(["Forma.Framework.Localization"], named);
    }

    [Fact]
    public void Should_take_an_applications_file_whose_longest_assembly_name_is_anothers_for_another_assemblys()
    {
        // Arrange — the application Scratch.App reads the file for both assemblies its name starts with, and the longer, Scratch.App.Core, lays it out.
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Scratch.App.Core", "he.json"), LocalizationFileFakeData.Valid);
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch.App;").WithAssemblyName("Scratch.App");
        var project = new LoadedProject(Path.Combine(directory.Root, "Scratch.App.csproj"), compilation.WithOptions(compilation.Options.WithOutputKind(OutputKind.ConsoleApplication)), false, false);
        var localization = ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [file], builtAssemblies: [new BuiltAssembly("Scratch.App.Core", [], "Scratch.App.Core")])!;

        // Act
        var isForAnotherAssembly = localization.IsForAnotherAssembly(Assert.Single(localization.Files));

        // Assert
        Assert.True(isForAnotherAssembly);
    }

    [Fact]
    public void Should_take_an_applications_file_named_for_itself_for_its_own()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine(".locales", "Scratch", "he.json"), LocalizationFileFakeData.Valid);
        var compilation = CompilationTestFactory.Unreferenced("namespace Scratch;");
        var localization = Resolve(directory, compilation.WithOptions(compilation.Options.WithOutputKind(OutputKind.ConsoleApplication)), file);

        // Act
        var isForAnotherAssembly = localization.IsForAnotherAssembly(Assert.Single(localization.Files));

        // Assert
        Assert.False(isForAnotherAssembly);
    }

    [Fact]
    public void Should_take_an_applications_file_beneath_the_folder_of_locale_files_its_config_names_for_another_assemblys()
    {
        // Arrange — after where the application's names begin, '.strings' is left out, so the name starts with Forma.Blazor.
        using var directory = new TempDirectory();
        var localization = ApplicationWithStrings(directory);

        // Act
        var isForAnotherAssembly = localization.IsForAnotherAssembly(Assert.Single(localization.Files));

        // Assert
        Assert.True(isForAnotherAssembly);
    }

    [Fact]
    public void Should_read_an_applications_file_for_another_assembly_without_the_folder_of_locale_files_its_config_names()
    {
        // Arrange — the file reads for Forma.Blazor as Components.Bars, where its section completes FormaToolbar.
        using var directory = new TempDirectory();
        var localization = ApplicationWithStrings(directory);

        // Act
        var sections = localization.GetApplicationSections(CultureInfo.GetCultureInfo("es"));

        // Assert
        Assert.Equal(["Forma.Blazor"], sections.Select(read => read.AssemblyName).Distinct());
    }

    // An application Contoso.App whose config names '.strings', holding a file for Forma.Blazor, which a project of the run builds.
    private static ProjectLocalization ApplicationWithStrings(TempDirectory directory)
    {
        var config = directory.Write(".locale.json", """{ "localesDir": ".strings" }""");
        var file = directory.Write(Path.Combine(".strings", "es", "Forma.Blazor", "Components", "Bars.json"), LocalizationFileFakeData.WithSection("es", "FormaToolbar", "Bold", "Negrita"));
        var compilation = CompilationTestFactory.Building("Contoso.App");
        var project = new LoadedProject(
            Path.Combine(directory.Root, "Contoso.App.csproj"),
            compilation.WithOptions(compilation.Options.WithOutputKind(OutputKind.ConsoleApplication)),
            false,
            false,
            EmbeddedResourceNames: new Dictionary<string, string>
            {
                [Path.GetFullPath(config)] = "Contoso.App/.locale.json",
                [Path.GetFullPath(file)] = "Contoso.App/.strings/es/Forma.Blazor/Components/Bars.json",
            });
        var formaBlazor = new BuiltAssembly("Forma.Blazor", ["Forma.Blazor.Components.Bars.FormaToolbar"], "Forma.Blazor");

        return ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], project, [config, file], builtAssemblies: [formaBlazor])!;
    }

    private static ProjectLocalization Resolve(TempDirectory directory, Compilation compilation, params string[] files)
        => ProjectLocaleFiles.Resolve([LocaleFormatTestFactory.Json.RuntimeFormat], new LoadedProject(Path.Combine(directory.Root, "Scratch.csproj"), compilation, false, false), files)!;
}
