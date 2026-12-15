namespace Forma.Locali.Tests.Support.Formats;

using Microsoft.CodeAnalysis;

/// <summary>Builds assemblies declaring locale file formats through the core's attribute, as a backend's package or project hands one to a project.</summary>
public static class LocaleBackendTestFactory
{
    /// <summary>The metadata of an assembly declaring a format of its own for an extension.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    /// <param name="typeName">The format's type's full name, which the assembly declares.</param>
    /// <param name="extension">The extension the attribute gives the format's files.</param>
    public static MetadataReference Declaring(string assemblyName, string typeName, string extension)
    {
        ArgumentException.ThrowIfNullOrEmpty(typeName);

        var dot = typeName.LastIndexOf('.', StringComparison.Ordinal);

        return CompilationTestFactory.MetadataOf(CompilationTestFactory.Referencing(
            assemblyName,
            [],
            $$"""
            [assembly: Forma.Framework.Localization.Files.LocaleFileFormat(typeof({{typeName}}), "{{extension}}")]

            namespace {{typeName[..dot]}}
            {
                public sealed class {{typeName[(dot + 1)..]}};
            }
            """));
    }

    /// <summary>The metadata of an assembly declaring, for an extension, a format another assembly declares.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    /// <param name="backend">The assembly declaring the format's type.</param>
    /// <param name="typeName">The format's type's full name.</param>
    /// <param name="extension">The extension the attribute gives the format's files.</param>
    public static MetadataReference Redeclaring(string assemblyName, MetadataReference backend, string typeName, string extension)
        => CompilationTestFactory.MetadataOf(CompilationTestFactory.Referencing(
            assemblyName,
            [backend],
            $"""[assembly: Forma.Framework.Localization.Files.LocaleFileFormat(typeof({typeName}), "{extension}")]"""));

    /// <summary>A project's compilation referencing the backends given beside everything the test run loaded, Forma's JSON backend among it.</summary>
    /// <param name="backends">The backends the project references.</param>
    public static Compilation Using(params MetadataReference[] backends)
        => CompilationTestFactory.Referencing("Scratch", backends, "namespace Scratch; public sealed class Widget;");

    /// <summary>A compilation without Forma's JSON backend, so the project resolves only the backends it references beside it.</summary>
    /// <param name="compilation">The compilation, referencing everything the test run loaded.</param>
    public static Compilation WithoutJson(Compilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        return compilation.RemoveReferences(compilation.References.Where(reference =>
            reference is PortableExecutableReference { FilePath: { } path }
            && Path.GetFileNameWithoutExtension(path).Equals("Forma.Framework.Localization.Json", StringComparison.Ordinal)));
    }
}
