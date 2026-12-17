namespace Forma.Locali.Tests.Cli;

public sealed class LintingTargetResolverTests
{
    [Fact]
    public void Should_read_a_json_file_as_a_localization_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(file), LocaleFormatTestFactory.Json).Resolve(file);

        // Assert
        Assert.Equal([file], target.LocalizationFiles);
    }

    [Fact]
    public void Should_read_only_the_files_of_the_locale_format_as_localization_files()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write("he.yaml", "Today: היום");
        directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), new StubLocaleFormat(".yaml")).Resolve(directory.Root);

        // Assert
        Assert.Equal([file], target.LocalizationFiles);
    }

    [Fact]
    public void Should_read_the_runtime_config_file_whatever_the_locale_format()
    {
        // Arrange
        using var directory = new TempDirectory();
        var config = directory.Write(".locale.json", "{}");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), new StubLocaleFormat(".yaml")).Resolve(directory.Root);

        // Assert
        Assert.Equal([config], target.LocalizationFiles);
    }

    [Fact]
    public void Should_read_a_source_file_as_a_source_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write("Widget.cs", "class Widget;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(file), LocaleFormatTestFactory.Json).Resolve(file);

        // Assert
        Assert.Equal([file], target.SourceFiles);
    }

    [Fact]
    public void Should_read_a_Visual_Basic_file_as_a_source_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write("Widget.vb", "Class Widget\nEnd Class");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(file), LocaleFormatTestFactory.Json).Resolve(file);

        // Assert
        Assert.Equal([file], target.SourceFiles);
    }

    [Fact]
    public void Should_name_the_Visual_Basic_project_a_source_file_belongs_to()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.vbproj", "<Project />");
        directory.Write("Nested/Widget.vb", "Class Widget\nEnd Class");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(project), LocaleFormatTestFactory.Json).Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([project], target.Projects),
            () => Assert.Single(target.SourceFiles));
    }

    [Fact]
    public void Should_read_razor_markup_as_a_source_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write("Widget.razor", "<p>x</p>");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(file), LocaleFormatTestFactory.Json).Resolve(file);

        // Assert
        Assert.Equal([file], target.SourceFiles);
    }

    [Fact]
    public void Should_scan_a_directory_for_every_kind_it_reads()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);
        directory.Write("Widget.cs", "class Widget;");
        directory.Write("Widget.razor.cs", "class Other;");
        directory.Write("Widget.razor", "<p>x</p>");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Multiple(
            () => Assert.Single(target.LocalizationFiles),
            () => Assert.Equal(3, target.SourceFiles.Count));
    }

    [Fact]
    public void Should_ignore_build_output_when_scanning_a_directory()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write("bin/Debug/Widget.cs", "class Widget;");
        directory.Write("obj/Widget.razor", "<p>x</p>");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Empty(target.SourceFiles);
    }

    [Fact]
    public void Should_report_nothing_for_a_path_that_does_not_exist()
    {
        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(Path.GetTempPath()), LocaleFormatTestFactory.Json).Resolve(Path.Combine(Path.GetTempPath(), "forma-absent-a3f1"));

        // Assert
        Assert.Equal(0, target.FileCount);
    }

    [Fact]
    public void Should_name_the_project_a_source_file_belongs_to()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", "<Project />");
        directory.Write("Nested/Widget.cs", "class Widget;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Equal([project], target.Projects);
    }

    [Fact]
    public void Should_read_a_project_file_as_its_own_project()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", "<Project />");
        directory.Write("Widget.cs", "class Widget;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(project), LocaleFormatTestFactory.Json).Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([project], target.Projects),
            () => Assert.Single(target.SourceFiles),
            () => Assert.False(target.IsSolution),
            () => Assert.True(target.IsBoundToProjects));
    }

    [Fact]
    public void Should_read_an_F_sharp_project_file_as_its_own_project()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.fsproj", "<Project />");
        var file = directory.Write(Path.Combine(".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(project), LocaleFormatTestFactory.Json).Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([project], target.Projects),
            () => Assert.Equal([file], target.LocalizationFiles),
            () => Assert.True(target.IsBoundToProjects));
    }

    [Fact]
    public void Should_read_a_solution_as_the_one_that_lists_every_project()
    {
        // Arrange
        using var directory = new TempDirectory();
        var solution = directory.Write("Scratch.slnx", "<Solution />");
        directory.Write(Path.Combine("Scratch", "Scratch.csproj"), "<Project />");
        directory.Write(Path.Combine("Scratch", "Widget.cs"), "class Widget;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(solution), LocaleFormatTestFactory.Json).Resolve(solution);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([solution], target.Projects),
            () => Assert.Single(target.SourceFiles),
            () => Assert.True(target.IsSolution),
            () => Assert.True(target.IsBoundToProjects));
    }

    [Fact]
    public void Should_read_a_directory_as_every_file_beneath_it()
    {
        // Arrange — a directory names no project, so a file beneath it is read whether or not a project owns it.
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("Scratch", "Scratch.csproj"), "<Project />");
        directory.Write("Loose.cs", "class Loose;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Multiple(
            () => Assert.Single(target.SourceFiles),
            () => Assert.False(target.IsBoundToProjects));
    }

    [Fact]
    public void Should_read_a_file_of_an_extension_a_loaded_format_reads_as_a_locale_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", "<Project />");
        var file = directory.Write(Path.Combine(".locales", "he.loc"), "Save=Shmor");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root, [".loc"]);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([file], target.LocalizationFiles),
            () => Assert.Equal([file], target.LocalizationFilesOf(project)));
    }

    [Fact]
    public void Should_load_a_project_whose_folder_of_locale_files_holds_a_file_of_another_extension()
    {
        // Arrange — the project's format, which only loading it tells, may read the file, as a locale pack's does.
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Pack", "Contoso.Pack.csproj"), "<Project />");
        directory.Write(Path.Combine("Pack", ".locales", "Contoso.App", "he.loc"), "Save=Shmor");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([project], target.Projects),
            () => Assert.Empty(target.LocalizationFiles));
    }

    [Fact]
    public void Should_give_a_locale_file_beneath_an_F_sharp_project_to_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write(Path.Combine("Fs", "Contoso.Fs.fsproj"), "<Project />");
        var file = directory.Write(Path.Combine("Fs", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(project, target.ProjectsByFile[file]),
            () => Assert.Equal([project], target.Projects));
    }

    [Fact]
    public void Should_record_the_project_owning_each_file_it_found()
    {
        // Arrange
        using var directory = new TempDirectory();
        var outer = directory.Write("Outer.csproj", "<Project />");
        var inner = directory.Write(Path.Combine("Nested", "Inner.csproj"), "<Project />");
        var source = directory.Write("Widget.cs", "class Widget;");
        var file = directory.Write(Path.Combine("Nested", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);
        var configuration = directory.Write(Path.Combine("Nested", ".locali.json"), "{}");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(outer, target.ProjectsByFile[source]),
            () => Assert.Equal(inner, target.ProjectsByFile[file]),
            () => Assert.Equal(inner, target.ProjectsByFile[configuration]));
    }

    [Fact]
    public void Should_record_every_project_file_beneath_the_path_whether_or_not_a_file_it_found_belongs_to_it()
    {
        // Arrange — the pack's '.yaml' file is no file the walk reads.
        using var directory = new TempDirectory();
        var application = directory.Write(Path.Combine("App", "App.csproj"), "<Project />");
        directory.Write(Path.Combine("App", "Widget.cs"), "class Widget;");
        var pack = directory.Write(Path.Combine("Packs", "Contoso.Locales.Hebrew.vbproj"), "<Project />");
        directory.Write(Path.Combine("Packs", "Contoso", "he.yaml"), "Widget: {}");
        var backend = directory.Write(Path.Combine("Yaml", "Contoso.Yaml.fsproj"), "<Project />");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([application, pack, backend], target.ProjectFiles.Order(StringComparer.Ordinal)),
            () => Assert.Equal([application], target.Projects));
    }

    [Fact]
    public void Should_leave_an_excluded_project_file_unrecorded()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("Fixtures", "Scratch.csproj"), "<Project />");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root, ["*/Fixtures/*"]), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Empty(target.ProjectFiles);
    }

    [Fact]
    public void Should_record_no_project_for_a_file_no_project_sits_above()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.False(target.ProjectsByFile.ContainsKey(file));
    }

    [Fact]
    public void Should_find_no_project_above_a_loose_source_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write("Widget.cs", "class Widget;");

        // Act
        var project = LintingTargetResolver.ProjectOf(file);

        // Assert
        Assert.Null(project);
    }

    [Fact]
    public void Should_attribute_a_locale_file_to_the_project_above_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", "<Project />");
        var file = directory.Write(Path.Combine("Components", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Equal([file], target.LocalizationFilesOf(project));
    }

    [Fact]
    public void Should_attribute_a_locale_file_to_the_nearest_project_rather_than_its_parent()
    {
        // Arrange
        using var directory = new TempDirectory();
        var outer = directory.Write("Outer.csproj", "<Project />");
        var inner = directory.Write(Path.Combine("Nested", "Inner.csproj"), "<Project />");
        var file = directory.Write(Path.Combine("Nested", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([file], target.LocalizationFilesOf(inner)),
            () => Assert.Empty(target.LocalizationFilesOf(outer)));
    }

    [Fact]
    public void Should_leave_an_excluded_file_unread()
    {
        // Arrange
        using var directory = new TempDirectory();
        var kept = directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);
        directory.Write(Path.Combine("Fixtures", "Broken.he.json"), LocalizationFileFakeData.Unmarked);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root, ["*/Fixtures/*"]), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Equal([kept], target.LocalizationFiles);
    }

    [Fact]
    public void Should_match_an_exclude_however_the_path_is_written()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("Fixtures", "Broken.he.json"), LocalizationFileFakeData.Unmarked);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root, ["*/fixtures/*"]), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Empty(target.LocalizationFiles);
    }

    [Fact]
    public void Should_exclude_source_files_as_well_as_locale_files()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("Fixtures", "Widget.cs"), "class Widget;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root, ["*/Fixtures/*"]), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Empty(target.SourceFiles);
    }

    [Fact]
    public void Should_read_everything_when_no_exclude_is_given()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("Fixtures", "Broken.he.json"), LocalizationFileFakeData.Unmarked);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Single(target.LocalizationFiles);
    }

    [Fact]
    public void Should_apply_an_exclude_to_a_project_target()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", "<Project />");
        var kept = directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);
        directory.Write(Path.Combine("Fixtures", "Broken.he.json"), LocalizationFileFakeData.Unmarked);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(project, ["*/Fixtures/*"]), LocaleFormatTestFactory.Json).Resolve(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([kept], target.LocalizationFiles),
            () => Assert.Equal([project], target.Projects));
    }

    [Fact]
    public void Should_leave_a_single_named_file_unread_when_it_is_excluded()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Fixtures", "Broken.he.json"), LocalizationFileFakeData.Unmarked);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(file, ["*/Fixtures/*"]), LocaleFormatTestFactory.Json).Resolve(file);

        // Assert
        Assert.Empty(target.LocalizationFiles);
    }

    [Fact]
    public void Should_own_no_locale_files_when_none_sit_under_the_project()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = directory.Write("Scratch.csproj", "<Project />");
        directory.Write("Widget.cs", "class Widget;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Empty(target.LocalizationFilesOf(project));
    }

    [Fact]
    public void Should_leave_out_a_file_the_runs_own_configuration_excludes()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "excludeFiles": ["Fixtures/*"] }""");
        directory.Write(Path.Combine("Fixtures", "Widget.he.json"), LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Empty(target.LocalizationFiles);
    }

    [Fact]
    public void Should_never_read_the_runs_own_configuration_as_a_localization_file()
    {
        // Arrange — the file ends in .json like a locale file, but it is never one.
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "ignoreDiagnostics": {} }""");
        directory.Write(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.Valid);

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Equal([LocalizationFileFakeData.HebrewName], target.LocalizationFiles.Select(Path.GetFileName));
    }
    [Fact]
    public void Should_list_every_configuration_file_the_walk_finds()
    {
        // Arrange — the run reads one configuration, and lists the rest so it can say they are not read.
        using var directory = new TempDirectory();
        var root = directory.Write(".locali.json", "{}");
        var nested = directory.Write(Path.Combine("Widgets", ".locali.json"), "{}");
        directory.Write("Widget.he.json", "{}");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([root, nested], target.ConfigurationFiles.Order(StringComparer.Ordinal)),
            () => Assert.Single(target.LocalizationFiles));
    }

    [Fact]
    public void Should_leave_a_configuration_file_in_an_excluded_folder_unlisted()
    {
        // Arrange — a fixture folder may keep a .locali.json of its own to prove something, and an exclude covers it like the fixtures around it.
        using var directory = new TempDirectory();
        var root = directory.Write(".locali.json", "{}");
        directory.Write(Path.Combine("Fixtures", ".locali.json"), "not json");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root, ["*/Fixtures/*"]), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Equal([root], target.ConfigurationFiles);
    }

    [Fact]
    public void Should_scope_a_run_given_a_directory_to_that_directory()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act
        var scope = LintingTargetResolver.ScopeOf(directory.Root + Path.DirectorySeparatorChar);

        // Assert
        Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory.Root)), scope);
    }

    [Theory]
    [InlineData("Widgets.csproj")]
    [InlineData("Widgets.vbproj")]
    [InlineData("Widgets.sln")]
    [InlineData("Widgets.slnx")]
    public void Should_scope_a_run_given_a_project_or_a_solution_to_the_folder_it_sits_in(string name)
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Widgets", name), "<Project />");

        // Act
        var scope = LintingTargetResolver.ScopeOf(file);

        // Assert
        Assert.Equal(Path.GetFullPath(Path.Combine(directory.Root, "Widgets")), scope);
    }

    [Fact]
    public void Should_scope_a_run_given_any_other_file_to_that_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Widgets", "Widget.cs"), "class Widget;");

        // Act
        var scope = LintingTargetResolver.ScopeOf(file);

        // Assert
        Assert.Equal(Path.GetFullPath(file), scope);
    }

    [Fact]
    public void Should_read_every_file_beneath_the_directory_a_run_is_given()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("Widgets", "Widget.cs"), "class Widget;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(directory.Root), LocaleFormatTestFactory.Json).Resolve(directory.Root);

        // Assert
        Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory.Root)), target.Folder);
    }

    [Theory]
    [InlineData("Widgets.csproj")]
    [InlineData("Widgets.slnx")]
    public void Should_read_every_file_beneath_the_folder_a_project_or_a_solution_a_run_is_given_sits_in(string name)
    {
        // Arrange
        using var directory = new TempDirectory();
        var file = directory.Write(Path.Combine("Widgets", name), "<Project />");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(file), LocaleFormatTestFactory.Json).Resolve(file);

        // Assert
        Assert.Equal(Path.GetFullPath(Path.Combine(directory.Root, "Widgets")), target.Folder);
    }

    [Fact]
    public void Should_read_no_folder_where_a_run_is_given_one_source_file()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("Widgets", "Widgets.csproj"), "<Project />");
        var file = directory.Write(Path.Combine("Widgets", "Widget.cs"), "class Widget;");

        // Act
        var target = new LintingTargetResolver(new LintingConfiguration(file), LocaleFormatTestFactory.Json).Resolve(file);

        // Assert
        Assert.Null(target.Folder);
    }
}
