namespace Forma.Locali.Tests.Support.Formats;

using Microsoft.CodeAnalysis;

/// <summary>Builds assemblies declaring locale file formats through the core's attribute, as a backend's package or project hands one to a project.</summary>
public static partial class LocaleBackendTestFactory
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<MetadataReference>> SharedBackends = new(StringComparer.Ordinal);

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

    /// <summary>A backend's assembly written once for the test process as its build writes it, so a run can load it while the test's own directory stays free to remove.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    /// <param name="source">The backend's source.</param>
    /// <param name="references">The references beside the test run's own.</param>
    public static MetadataReference Shared(string assemblyName, string source, params MetadataReference[] references)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);
        ArgumentNullException.ThrowIfNull(source);

        var key = string.Join('\n', [assemblyName, source, .. references.Select(reference => reference.Display)]);

        return SharedBackends.GetOrAdd(key, _ => new Lazy<MetadataReference>(() => Written(
            Path.Combine(TempDirectory.ForProcess, Guid.NewGuid().ToString("N"), $"{assemblyName}.dll"),
            source,
            references))).Value;
    }

    /// <summary>A backend's assembly written to a file as its build writes it, so a run can load it.</summary>
    /// <param name="path">The file to write the assembly to.</param>
    /// <param name="source">The backend's source.</param>
    /// <param name="references">The references beside the test run's own.</param>
    public static MetadataReference Written(string path, string source, params MetadataReference[] references)
        => CompilationTestFactory.WrittenTo(CompilationTestFactory.Referencing(Path.GetFileNameWithoutExtension(path), references, source), path);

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
