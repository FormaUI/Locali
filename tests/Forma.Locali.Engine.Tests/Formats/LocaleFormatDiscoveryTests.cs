namespace Forma.Locali.Tests.Formats;

using Microsoft.CodeAnalysis;

public sealed class LocaleFormatDiscoveryTests
{
    [Fact]
    public void Should_find_the_format_a_referenced_assembly_declares()
    {
        // Arrange
        var compilation = LocaleBackendTestFactory.Using(LocaleBackendTestFactory.Declaring("Contoso.Localization.Loc", "Contoso.Localization.Loc.LocFormat", ".loc"));

        // Act
        var declarations = LocaleFormatDiscovery.Discover(compilation);

        // Assert
        Assert.Contains(declarations, declaration => declaration is { Extension: ".loc", Identity: { TypeName: "Contoso.Localization.Loc.LocFormat", AssemblyName: "Contoso.Localization.Loc" } });
    }

    [Fact]
    public void Should_find_the_json_backend_the_test_run_references()
    {
        // Arrange
        var compilation = LocaleBackendTestFactory.Using();

        // Act
        var declarations = LocaleFormatDiscovery.Discover(compilation);

        // Assert
        var declaration = Assert.Single(declarations);
        Assert.Equal(new LocaleFormatIdentity("Forma.Framework.Localization.Json.JsonLocaleFileFormat", "Forma.Framework.Localization.Json"), declaration.Identity);
    }

    [Fact]
    public void Should_find_one_implementation_two_references_declare_once()
    {
        // Arrange
        var backend = LocaleBackendTestFactory.Declaring("Contoso.Localization.Loc", "Contoso.Localization.Loc.LocFormat", ".loc");
        var redeclaring = LocaleBackendTestFactory.Redeclaring("Contoso.Localization", backend, "Contoso.Localization.Loc.LocFormat", ".loc");

        // Act
        var declarations = LocaleFormatDiscovery.Discover(LocaleBackendTestFactory.Using(backend, redeclaring));

        // Assert
        Assert.Single(declarations, declaration => declaration.Extension == ".loc");
    }

    [Fact]
    public void Should_name_a_nested_format_as_its_loaded_type_is_named()
    {
        // Arrange
        var backend = CompilationTestFactory.MetadataOf(CompilationTestFactory.Referencing(
            "Contoso.Localization.Loc",
            [],
            """
            [assembly: Forma.Framework.Localization.Files.LocaleFileFormat(typeof(Contoso.Formats.Outer.LocFormat), ".loc")]

            namespace Contoso.Formats
            {
                public static class Outer
                {
                    public sealed class LocFormat;
                }
            }
            """));

        // Act
        var declarations = LocaleFormatDiscovery.Discover(LocaleBackendTestFactory.Using(backend));

        // Assert
        Assert.Contains(declarations, declaration => declaration.Identity.TypeName == "Contoso.Formats.Outer+LocFormat");
    }

    [Fact]
    public void Should_find_the_format_a_referenced_projects_compilation_declares_where_it_stands_in_for_the_assembly()
    {
        // Arrange — a tree never built hands a project the compilation of the project it references, with no file behind it.
        var backend = CompilationTestFactory.Referencing(
            "Contoso.Localization.Loc",
            [],
            """
            [assembly: Forma.Framework.Localization.Files.LocaleFileFormat(typeof(Contoso.Localization.Loc.LocFormat), ".loc")]

            namespace Contoso.Localization.Loc
            {
                public sealed class LocFormat;
            }
            """);

        // Act
        var declarations = LocaleFormatDiscovery.Discover(LocaleBackendTestFactory.Using(backend.ToMetadataReference()));

        // Assert
        var declaration = Assert.Single(declarations, declaration => declaration.Extension == ".loc");
        Assert.Null(declaration.ReferencePath);
    }

    [Fact]
    public void Should_leave_out_an_attribute_another_assembly_declares_under_the_cores_name()
    {
        // Arrange — the attribute is the core's own type, and an assembly declaring one of the same name declares no format.
        var backend = CompilationTestFactory.MetadataOf(CompilationTestFactory.Unreferenced(
            """
            [assembly: Forma.Framework.Localization.Files.LocaleFileFormat(typeof(Contoso.LocFormat), ".loc")]

            namespace Forma.Framework.Localization.Files
            {
                [System.AttributeUsage(System.AttributeTargets.Assembly)]
                public sealed class LocaleFileFormatAttribute(System.Type formatType, string extension) : System.Attribute;
            }

            namespace Contoso
            {
                public sealed class LocFormat;
            }
            """).AddReferences(MetadataReference.CreateFromFile(typeof(object).Assembly.Location)).WithAssemblyName("Contoso.Imposter"));

        // Act
        var declarations = LocaleFormatDiscovery.Discover(LocaleBackendTestFactory.Using(backend));

        // Assert
        Assert.DoesNotContain(declarations, declaration => declaration.Extension == ".loc");
    }

    [Fact]
    public void Should_leave_out_a_format_the_compilation_declares_itself()
    {
        // Arrange — a backend's own project reads no file through its format, which its host's runtime does.
        var compilation = CompilationTestFactory.Referencing(
            "Contoso.Localization.Loc",
            [],
            """
            [assembly: Forma.Framework.Localization.Files.LocaleFileFormat(typeof(Contoso.Localization.Loc.LocFormat), ".loc")]

            namespace Contoso.Localization.Loc
            {
                public sealed class LocFormat;
            }
            """);

        // Act
        var declarations = LocaleFormatDiscovery.Discover(compilation);

        // Assert
        Assert.DoesNotContain(declarations, declaration => declaration.Extension == ".loc");
    }
}
