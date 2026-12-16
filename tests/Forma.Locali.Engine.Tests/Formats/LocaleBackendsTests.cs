namespace Forma.Locali.Tests.Formats;

using System.Text;

using Forma.Framework.Localization.Files;
using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

public sealed class LocaleBackendsTests
{
    private static readonly LocalizationRuntimeReference Targeted = new(LocalizationRuntimeSource.Package, LocalizationRuntime.Version);

    [Fact]
    public void Should_load_a_format_the_tool_does_not_carry_from_the_assembly_the_project_references()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = Project(directory, Backend(LocaleBackendTestFactory.LineBackend()));

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Available, format.Status),
            () => Assert.Equal([".loc"], format.Extensions),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_read_a_file_through_a_loaded_format()
    {
        // Arrange
        using var directory = new TempDirectory();
        var format = Load(directory, Project(directory, Backend(LocaleBackendTestFactory.LineBackend())));
        var content = Encoding.UTF8.GetBytes($"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;\nSave=Shmor");

        // Act
        var document = format.Format!.Inspect("he.loc", content, "he");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(2, document.Inspection.Members.Count),
            () => Assert.Empty(document.Inspection.Findings));
    }

    [Fact]
    public void Should_share_one_format_between_projects_whose_backend_and_runtime_assets_are_the_same_files()
    {
        // Arrange
        using var directory = new TempDirectory();
        var backend = Backend(LocaleBackendTestFactory.LineBackend());
        var backends = new LocaleBackends();
        var app = Project(directory, backend);
        var other = app with { Path = Path.Combine(directory.Root, "Other", "Other.csproj") };

        // Act
        var first = Load(directory, app, backends);
        var second = Load(directory, other, backends);

        // Assert
        Assert.Same(first.Format, second.Format);
    }

    [Fact]
    public void Should_leave_a_format_the_tool_carries_as_chosen()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = new LoadedProject(Path.Combine(directory.Root, "App", "App.csproj"), LocaleBackendTestFactory.Using(), false, false) { LocalizationRuntime = Targeted };
        var chosen = new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project);

        // Act
        var format = new LocaleBackends().Load(project, chosen);

        // Assert
        Assert.Same(chosen, format);
    }

    [Fact]
    public void Should_report_a_format_whose_runtime_assembly_is_not_on_disk()
    {
        // Arrange
        using var directory = new TempDirectory();
        var backend = Backend(LocaleBackendTestFactory.LineBackend());
        var project = Project(directory, backend) with
        {
            RuntimeAssemblyPaths = new Dictionary<string, string> { [((PortableExecutableReference)backend).FilePath!] = Path.Combine(directory.Root, "bin", "Contoso.Backend.dll") },
        };

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.MissingFormatAssembly], format.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Fact]
    public void Should_report_a_format_whose_project_was_never_built()
    {
        // Arrange
        using var directory = new TempDirectory();
        var backend = CompilationTestFactory.Referencing("Contoso.Backend", [], LocaleBackendTestFactory.LineBackend()).ToMetadataReference();

        // Act
        var format = Load(directory, Project(directory, backend));

        // Assert
        Assert.Equal([LintingCodes.MissingFormatAssembly], format.Diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_the_missing_format_of_a_project_loaded_without_its_restore_output_to_LOC0216()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write(".locali.json", """{ "formats": { "**": "Contoso.Backend.LineFormat" } }""");
        var backend = CompilationTestFactory.Referencing("Contoso.Backend", [], LocaleBackendTestFactory.LineBackend()).ToMetadataReference();
        var project = Project(directory, backend) with { IsRestored = false };

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Fact]
    public void Should_leave_the_format_of_a_project_on_another_version_of_the_core_unloaded()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = Project(directory, Backend(LocaleBackendTestFactory.LineBackend())) with
        {
            LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Package, "0.0.1"),
        };

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Theory]
    [InlineData("public abstract class LineFormat", "", ".loc", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat")]
    [InlineData("internal sealed class LineFormat", "", ".loc", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat")]
    [InlineData("public sealed class LineFormat<T>", "", ".loc", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat<>")]
    [InlineData("public sealed class LineFormat", "public LineFormat(int size) { }", ".loc", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat")]
    [InlineData("public sealed class LineFormat", "", ".loc", "ILocaleFileFormat", "Contoso.Backend.LineFormat")]
    [InlineData("public sealed class LineFormat", "public LineFormat() => throw new System.InvalidOperationException(\"Not here.\");", ".loc", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat")]
    [InlineData("public sealed class LineFormat", "static LineFormat() => throw new System.InvalidOperationException(\"Not here.\");", ".loc", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat")]
    [InlineData("public sealed class LineFormat", "string ILocaleFileFormat.Extension => throw new System.InvalidOperationException(\"Not here.\");", ".loc", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat")]
    [InlineData("public sealed class LineFormat", "", ".line", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat")]
    [InlineData("public sealed class LineFormat", "", "loc", "ILocaleFileFormat, ILocaleFileInspector", "Contoso.Backend.LineFormat")]
    public void Should_report_a_format_that_can_not_be_used(string modifiers, string constructor, string extension, string interfaces, string declaredType)
    {
        // Arrange
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend(modifiers, constructor, extension, ".loc", interfaces, declaredType);

        // Act
        var format = Load(directory, Project(directory, Backend(source)));

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], format.Diagnostics.Codes()),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Fact]
    public void Should_report_a_format_whose_dependency_is_not_among_the_projects_runtime_assets()
    {
        // Arrange — the project's build would copy the helper beside the backend; this one copies the backend alone.
        using var directory = new TempDirectory();
        var helpers = LocaleBackendTestFactory.Shared("Contoso.Helpers", "namespace Contoso.Helpers; public sealed class Helper;");
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => _ = new Contoso.Helpers.Helper();");

        // Act
        var format = Load(directory, Project(directory, Backend(source, helpers)));

        // Assert
        Assert.Equal([LintingCodes.UnusableLocaleFormat], format.Diagnostics.Codes());
    }

    [Fact]
    public void Should_load_a_format_whose_dependency_is_among_the_projects_runtime_assets()
    {
        // Arrange
        using var directory = new TempDirectory();
        var helpers = LocaleBackendTestFactory.Shared("Contoso.Helpers", "namespace Contoso.Helpers; public sealed class Helper;");
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => _ = new Contoso.Helpers.Helper();");

        // Act
        var format = Load(directory, Project(directory, Backend(source, helpers), helpers));

        // Assert
        Assert.Equal(ProjectFormatStatus.Available, format.Status);
    }

    [Fact]
    public void Should_leave_a_format_whose_constructor_throws_unreported_where_the_projects_core_version_can_not_be_read()
    {
        // Arrange — the failure may be the version difference the run can't see.
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => throw new System.InvalidOperationException(\"Not here.\");");
        var project = Project(directory, Backend(source)) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null) };

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Fact]
    public void Should_report_a_format_one_of_whose_constructors_names_a_type_of_a_dependency_that_will_not_load()
    {
        // Arrange — reading the type's constructors binds the helper, which the project's build doesn't copy.
        using var directory = new TempDirectory();
        var helpers = LocaleBackendTestFactory.Shared("Contoso.Helpers", "namespace Contoso.Helpers; public sealed class Helper;");
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() { } public LineFormat(Contoso.Helpers.Helper helper) { }");

        // Act
        var format = Load(directory, Project(directory, Backend(source, helpers)));

        // Assert
        Assert.Equal([LintingCodes.UnusableLocaleFormat], format.Diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_format_whose_runtime_assembly_will_not_load()
    {
        // Arrange
        using var directory = new TempDirectory();
        var backend = Backend(LocaleBackendTestFactory.LineBackend());
        var runtimeAssembly = directory.Write(Path.Combine("bin", "Contoso.Backend.dll"), "not an assembly");
        var project = Project(directory, backend) with { RuntimeAssemblyPaths = new Dictionary<string, string> { [Path.GetFullPath(((PortableExecutableReference)backend).FilePath!)] = runtimeAssembly } };

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Equal([LintingCodes.UnusableLocaleFormat], format.Diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_format_whose_runtime_assembly_declares_no_such_type()
    {
        // Arrange
        using var directory = new TempDirectory();
        var backend = Backend(LocaleBackendTestFactory.LineBackend());
        var helpers = LocaleBackendTestFactory.Shared("Contoso.Helpers", "namespace Contoso.Helpers; public sealed class Helper;");
        var project = Project(directory, backend) with { RuntimeAssemblyPaths = new Dictionary<string, string> { [Path.GetFullPath(((PortableExecutableReference)backend).FilePath!)] = ((PortableExecutableReference)helpers).FilePath! } };

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Equal([LintingCodes.UnusableLocaleFormat], format.Diagnostics.Codes());
    }

    [Theory]
    [InlineData("public sealed class LineFormat", ".loc", "ILocaleFileFormat")]
    [InlineData("public sealed class LineFormat", ".line", "ILocaleFileFormat, ILocaleFileInspector")]
    public void Should_leave_a_format_only_running_shows_can_not_be_used_unreported_where_the_projects_core_version_can_not_be_read(string modifiers, string extension, string interfaces)
    {
        // Arrange — the failure may be the version difference the run can't see.
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend(modifiers, extension: extension, interfaces: interfaces);
        var project = Project(directory, Backend(source)) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null) };

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Fact]
    public void Should_report_a_format_whose_constructor_throws_only_to_the_project_whose_core_is_the_version_Locali_targets()
    {
        // Arrange
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => throw new System.InvalidOperationException(\"Not here.\");");
        var backends = new LocaleBackends();
        var matched = Project(directory, Backend(source));
        var unverified = matched with { Path = Path.Combine(directory.Root, "Other", "Other.csproj"), LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null) };

        // Act
        var first = Load(directory, unverified, backends);
        var second = Load(directory, matched, backends);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(first.Diagnostics),
            () => Assert.Equal([LintingCodes.UnusableLocaleFormat], second.Diagnostics.Codes()));
    }

    [Fact]
    public void Should_report_an_abstract_format_where_the_projects_core_version_can_not_be_read()
    {
        // Arrange — the assembly's metadata shows the type abstract whatever version the project runs.
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend("public abstract class LineFormat");
        var project = Project(directory, Backend(source)) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null) };

        // Act
        var format = Load(directory, project);

        // Assert
        Assert.Equal([LintingCodes.UnusableLocaleFormat], format.Diagnostics.Codes());
    }

    private static MetadataReference Backend(string source, params MetadataReference[] references)
        => LocaleBackendTestFactory.Shared("Contoso.Backend", source, references);

    private static LoadedProject Project(TempDirectory directory, MetadataReference backend, params MetadataReference[] others)
        => new(Path.Combine(directory.Root, "App", "App.csproj"), LocaleBackendTestFactory.WithoutJson(LocaleBackendTestFactory.Using([backend, .. others])), false, false)
        {
            LocalizationRuntime = Targeted,
        };

    private static ProjectFormat Load(TempDirectory directory, LoadedProject project, LocaleBackends? backends = null)
        => (backends ?? new LocaleBackends()).Load(project, new LocaleFormats(LocaleFormatTestFactory.Json, new LintingConfiguration(directory.Root)).Choose(project));
}
