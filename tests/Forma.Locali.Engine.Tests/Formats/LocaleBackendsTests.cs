namespace Forma.Locali.Tests.Formats;

using System.Text;

using Forma.Framework.Localization.Files;
using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

public sealed class LocaleBackendsTests
{
    // The package of the runtime's JSON format, one of those Locali bundles beside the core.
    private const string JsonPackageId = "formaui-net.Framework.Localization.Json";

    private static readonly LocalizationRuntimeReference Targeted = new(LocalizationRuntimeSource.Package, LocalizationRuntime.Version);

    [Fact]
    public void Should_load_a_format_the_tool_does_not_carry_from_the_assembly_the_project_references()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = Project(directory, Backend(LocaleBackendTestFactory.LineBackend()));

        // Act
        var format = Load(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Available, format.Status),
            () => Assert.Equal(".loc", format.Extension),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_load_a_format_the_tool_does_not_carry_from_the_assembly_a_project_the_run_builds_without_compiling_references()
    {
        // Arrange — an F# project's build copies none of its references, so only its references name the backend's assembly.
        using var directory = new TempDirectory();
        var project = new LoadedProject(Path.Combine(directory.Root, "App", "App.fsproj"), null, false, false)
        {
            ReferenceCompilation = Project(directory, Backend(LocaleBackendTestFactory.LineBackend())).Compilation,
            LocalizationRuntime = Targeted,
        };

        // Act
        var format = Load(project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.Available, format.Status),
            () => Assert.Empty(format.Diagnostics));
    }

    [Fact]
    public void Should_read_a_file_through_a_loaded_format()
    {
        // Arrange
        using var directory = new TempDirectory();
        var format = Load(Project(directory, Backend(LocaleBackendTestFactory.LineBackend())));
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
        var first = Load(app, backends);
        var second = Load(other, backends);

        // Assert
        Assert.Same(first.Format, second.Format);
    }

    [Fact]
    public void Should_leave_a_format_the_tool_carries_as_chosen()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = new LoadedProject(Path.Combine(directory.Root, "App", "App.csproj"), LocaleBackendTestFactory.Using(), false, false)
        {
            LocalizationRuntime = Targeted,
            LocaleFileFormats = [new(".json", "Forma.Framework.Localization.Json.JsonLocaleFileFormat", IsOwn: false)],
        };
        var chosen = new LocaleFormats(LocaleFormatTestFactory.Json).Resolve(project);

        // Act
        var formats = new LocaleBackends().Load(project, chosen, _ => true);

        // Assert
        Assert.Same(Assert.Single(chosen.Formats), Assert.Single(formats.Formats));
    }

    [Fact]
    public void Should_leave_a_format_no_file_needs_unloaded()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = Project(directory, Backend(LocaleBackendTestFactory.LineBackend())) with
        {
            LocaleFileFormats = [new(".loc", "Contoso.Backend.LineFormat", IsOwn: false)],
        };

        // Act
        var formats = new LocaleBackends().Load(project, new LocaleFormats(LocaleFormatTestFactory.Json).Resolve(project), _ => false);

        // Assert
        var format = Assert.Single(formats.Formats);
        Assert.Multiple(
            () => Assert.Equal(ProjectFormatStatus.NotCarried, format.Status),
            () => Assert.Null(format.Format));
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
        var format = Load(project);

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
        var format = Load(Project(directory, backend));

        // Assert
        Assert.Equal([LintingCodes.MissingFormatAssembly], format.Diagnostics.Codes());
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
        var format = Load(project);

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
        var format = Load(Project(directory, Backend(source)));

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
        var format = Load(Project(directory, Backend(source, helpers)));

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
        var format = Load(Project(directory, Backend(source, helpers), helpers));

        // Assert
        Assert.Equal(ProjectFormatStatus.Available, format.Status);
    }

    [Fact]
    public void Should_leave_the_format_of_a_project_taking_another_package_of_the_runtime_at_another_version_unloaded()
    {
        // Arrange — the core is the version Locali targets, and the JSON format beside it is not.
        using var directory = new TempDirectory();
        var project = Project(directory, Backend(LocaleBackendTestFactory.LineBackend())) with
        {
            LocalizationPackages = new Dictionary<string, LocalizationRuntimeReference> { [JsonPackageId] = new(LocalizationRuntimeSource.Package, "0.0.1") },
        };

        // Act
        var format = Load(project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Fact]
    public void Should_leave_a_format_whose_constructor_throws_unreported_where_a_package_beside_the_core_can_not_be_held_to_a_version()
    {
        // Arrange — the core is the version Locali targets, and the JSON format beside it comes from its source.
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => throw new System.InvalidOperationException(\"Not here.\");");
        var project = Project(directory, Backend(source)) with
        {
            LocalizationPackages = new Dictionary<string, LocalizationRuntimeReference> { [JsonPackageId] = new(LocalizationRuntimeSource.Project, LocalizationRuntime.Version) },
        };

        // Act
        var format = Load(project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Fact]
    public void Should_leave_a_format_whose_constructor_throws_unreported_where_the_projects_core_version_can_not_be_read()
    {
        // Arrange — the failure may be the version difference the run can't see.
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => throw new System.InvalidOperationException(\"Not here.\");");
        var project = Project(directory, Backend(source)) with { LocalizationRuntime = new LocalizationRuntimeReference(LocalizationRuntimeSource.Assembly, null) };

        // Act
        var format = Load(project);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(format.Diagnostics),
            () => Assert.Equal(ProjectFormatStatus.Unavailable, format.Status));
    }

    [Fact]
    public void Should_load_a_format_whose_dependency_its_build_copies_where_no_reference_of_the_compilers_gives_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var helpers = LocaleBackendTestFactory.Shared("Contoso.Helpers", HelperSource);
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => _ = new Contoso.Helpers.Helper();");
        var project = Project(directory, Backend(source, helpers)) with { RuntimeAssets = new Dictionary<string, string> { ["Contoso.Helpers"] = PathOf(helpers) } };

        // Act
        var format = Load(project);

        // Assert
        Assert.Equal(ProjectFormatStatus.Available, format.Status);
    }

    [Fact]
    public void Should_load_a_format_whose_dependency_the_compiler_reads_as_a_reference_assembly_from_the_assembly_the_build_runs()
    {
        // Arrange — a reference assembly can't be run, so only the assembly the build runs in its place lets the backend load.
        using var directory = new TempDirectory();
        var helpers = LocaleBackendTestFactory.Shared("Contoso.Helpers", HelperSource);
        var referenceAssembly = Path.Combine(directory.Root, "ref", "Contoso.Helpers.dll");
        var compiled = CompilationTestFactory.WrittenTo(CompilationTestFactory.Referencing("Contoso.Helpers", [], HelperSource), referenceAssembly, metadataOnly: true);
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => _ = new Contoso.Helpers.Helper();");
        var project = Project(directory, Backend(source, helpers), compiled) with { RuntimeAssemblyPaths = new Dictionary<string, string> { [referenceAssembly] = PathOf(helpers) } };

        // Act
        var format = Load(project);

        // Assert
        Assert.Equal(ProjectFormatStatus.Available, format.Status);
    }

    [Fact]
    public void Should_load_a_format_whose_type_sits_in_an_assembly_its_build_copies_where_no_reference_of_the_compilers_gives_it()
    {
        // Arrange — a wrapper declares the format, and only the build's copy holds the type.
        using var directory = new TempDirectory();
        var backend = Backend(LocaleBackendTestFactory.LineBackend());
        var wrapper = LocaleBackendTestFactory.Redeclaring("Contoso.Wrapper", backend, "Contoso.Backend.LineFormat", ".loc");
        var project = Project(directory, wrapper) with { RuntimeAssets = new Dictionary<string, string> { ["Contoso.Backend"] = PathOf(backend) } };

        // Act
        var format = Load(project);

        // Assert
        Assert.Equal(ProjectFormatStatus.Available, format.Status);
    }

    [Fact]
    public void Should_report_a_format_whose_type_sits_in_an_assembly_neither_the_compiler_reads_nor_its_build_copies()
    {
        // Arrange
        using var directory = new TempDirectory();
        var backend = Backend(LocaleBackendTestFactory.LineBackend());
        var wrapper = LocaleBackendTestFactory.Redeclaring("Contoso.Wrapper", backend, "Contoso.Backend.LineFormat", ".loc");

        // Act
        var format = Load(Project(directory, wrapper));

        // Assert
        Assert.Equal([LintingCodes.MissingFormatAssembly], format.Diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_format_whose_dependency_Locali_carries_but_the_projects_build_does_not()
    {
        // Arrange — Locali's own copy of the dependency is never bound for the backend.
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => _ = typeof(Microsoft.CodeAnalysis.Compilation).Name;");
        var project = Project(directory, Backend(source));
        project = project with { Compilation = Without(project.Compilation!, "Microsoft.CodeAnalysis") };

        // Act
        var format = Load(project);

        // Assert
        Assert.Equal([LintingCodes.UnusableLocaleFormat], format.Diagnostics.Codes());
    }

    [Fact]
    public void Should_bind_the_culture_library_beneath_the_core_to_Localis_own()
    {
        // Arrange — the project's build carries no copy of the culture library, as Locali binds its own.
        using var directory = new TempDirectory();
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() => _ = typeof(Forma.Framework.Culture.AmbientCulture).Name;");
        var project = Project(directory, Backend(source));
        project = project with { Compilation = Without(project.Compilation!, "Forma.Framework.Culture") };

        // Act
        var format = Load(project);

        // Assert
        Assert.Equal(ProjectFormatStatus.Available, format.Status);
    }

    [Fact]
    public void Should_load_a_format_apart_for_projects_whose_runtime_assets_differ()
    {
        // Arrange
        using var directory = new TempDirectory();
        var backends = new LocaleBackends();
        var helpers = LocaleBackendTestFactory.Shared("Contoso.Helpers", HelperSource);
        var app = Project(directory, Backend(LocaleBackendTestFactory.LineBackend()));
        var other = app with { Path = Path.Combine(directory.Root, "Other", "Other.csproj"), RuntimeAssets = new Dictionary<string, string> { ["Contoso.Helpers"] = PathOf(helpers) } };

        // Act
        var first = Load(app, backends);
        var second = Load(other, backends);

        // Assert
        Assert.NotSame(first.Format, second.Format);
    }

    [Fact]
    public void Should_report_a_format_one_of_whose_constructors_names_a_type_of_a_dependency_that_will_not_load()
    {
        // Arrange — reading the type's constructors binds the helper, which the project's build doesn't copy.
        using var directory = new TempDirectory();
        var helpers = LocaleBackendTestFactory.Shared("Contoso.Helpers", "namespace Contoso.Helpers; public sealed class Helper;");
        var source = LocaleBackendTestFactory.LineBackend(constructor: "public LineFormat() { } public LineFormat(Contoso.Helpers.Helper helper) { }");

        // Act
        var format = Load(Project(directory, Backend(source, helpers)));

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
        var project = Project(directory, backend) with { RuntimeAssemblyPaths = new Dictionary<string, string> { [PathOf(backend)] = runtimeAssembly } };

        // Act
        var format = Load(project);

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
        var project = Project(directory, backend) with { RuntimeAssemblyPaths = new Dictionary<string, string> { [PathOf(backend)] = PathOf(helpers) } };

        // Act
        var format = Load(project);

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
        var format = Load(project);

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
        var first = Load(unverified, backends);
        var second = Load(matched, backends);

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
        var format = Load(project);

        // Assert
        Assert.Equal([LintingCodes.UnusableLocaleFormat], format.Diagnostics.Codes());
    }

    private const string HelperSource = "namespace Contoso.Helpers; public sealed class Helper;";

    private static string PathOf(MetadataReference reference)
        => ((PortableExecutableReference)reference).FilePath!;

    // The compilation without the assembly of the name given, as a build that doesn't copy it.
    private static Compilation Without(Compilation compilation, string assemblyName)
        => compilation.RemoveReferences(compilation.References.Where(reference =>
            reference is PortableExecutableReference { FilePath: { } path } && Path.GetFileNameWithoutExtension(path).Equals(assemblyName, StringComparison.Ordinal)));

    private static MetadataReference Backend(string source, params MetadataReference[] references)
        => LocaleBackendTestFactory.Shared("Contoso.Backend", source, references);

    private static LoadedProject Project(TempDirectory directory, MetadataReference backend, params MetadataReference[] others)
        => new(Path.Combine(directory.Root, "App", "App.csproj"), LocaleBackendTestFactory.WithoutJson(LocaleBackendTestFactory.Using([backend, .. others])), false, false)
        {
            LocalizationRuntime = Targeted,
        };

    // The project's build gives the formats its references declare, as Forma's targets record them.
    private static ProjectFormat Load(LoadedProject project, LocaleBackends? backends = null)
    {
        var built = project with { LocaleFileFormats = [.. LocaleFormatDiscovery.Discover((project.Compilation ?? project.ReferenceCompilation)!).Select(declaration => new LocaleFileFormatItem(declaration.Extension, declaration.Identity.TypeName, IsOwn: false))] };

        return Assert.Single((backends ?? new LocaleBackends()).Load(built, new LocaleFormats(LocaleFormatTestFactory.Json).Resolve(built), _ => true).Formats);
    }
}
