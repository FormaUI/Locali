namespace Forma.Locali.Projects;

using Forma.Framework.Localization.Files;

using Microsoft.CodeAnalysis;

/// <summary>A project loaded far enough to analyse, and what the load could not do.</summary>
/// <param name="Path">The project file the compilation came from.</param>
/// <param name="Compilation">The compilation, or null when the project would not load or is written in a language the linter does not read.</param>
/// <param name="HasGeneratedSources">Whether generated C# for Razor markup was found on disk.</param>
/// <param name="HasRazorMarkup">Whether the project carries any Razor markup at all.</param>
/// <param name="RootNamespace">The root the project embeds its resources under, or null when it declares none.</param>
/// <param name="EmbeddedResourceNames">The name the build embeds each file under, keyed by the file's full path, or null when its items were not read, in which case every locale file beneath it is taken as embedded under the name the build would give it.</param>
/// <param name="IsLocalePack">Whether the project declares <c>IsLocalePack</c>, making it a locale pack: an assembly of nothing but locale files for other assemblies' types.</param>
/// <param name="SatelliteCultures">The culture of the satellite assembly the build moves each such embedded file into, keyed by the file's full path, or null when its items were not read.</param>
public sealed record LoadedProject(
    string Path,
    Compilation? Compilation,
    bool HasGeneratedSources,
    bool HasRazorMarkup,
    string? RootNamespace = null,
    IReadOnlyDictionary<string, string>? EmbeddedResourceNames = null,
    bool IsLocalePack = false,
    IReadOnlyDictionary<string, string>? SatelliteCultures = null)
{
    /// <summary>The assembly the build runs in place of each one the compiler reads where the two differ, keyed by the full path the compiler reads: a referenced project's own assembly for its reference assembly, or a package's runtime assembly for its compile-time one.</summary>
    public IReadOnlyDictionary<string, string> RuntimeAssemblyPaths { get; init; } = new Dictionary<string, string>();

    /// <summary>The path of each assembly the build runs that no reference of the compiler's gives, keyed by its name: each file the build copies beside the application, and each assembly of a shared framework the project references beside .NET's own.</summary>
    public IReadOnlyDictionary<string, string> RuntimeAssets { get; init; } = new Dictionary<string, string>();

    /// <summary>Whether the project declares <c>IsTestProject</c>, whose calls and registrations never speak for product code.</summary>
    public bool IsTestProject { get; init; }

    /// <summary>Whether the project's packages were restored, or it references none; a project loaded without its restore output reads none of the types its packages declare.</summary>
    public bool IsRestored { get; init; } = true;

    /// <summary>Whether the compilation reads every assembly the project references; one on no disk that no project of the run stood in for is missing from it, with the types it declares.</summary>
    public bool IsEveryReferenceRead { get; init; } = true;

    /// <summary>The runtime's localization core the project compiles against, or null where it compiles against none, as the core itself does.</summary>
    public LocalizationRuntimeReference? LocalizationRuntime { get; init; }

    /// <summary>Each other package of the runtime Locali bundles that the project compiles against, by package id.</summary>
    public IReadOnlyDictionary<string, LocalizationRuntimeReference> LocalizationPackages { get; init; } = new Dictionary<string, LocalizationRuntimeReference>();

    /// <summary>The formats the project's build gives through Forma's <c>GetLocaleFileFormats</c> target, or null where its build doesn't answer it.</summary>
    public IReadOnlyList<LocaleFileFormatItem>? LocaleFileFormats { get; init; }

    /// <summary>Whether the project's build has Forma's <c>GetLocaleFileFormats</c> target, whether or not it ran to the end.</summary>
    public bool HasLocaleFileFormatsTarget { get; init; }

    /// <summary>A compilation of none of the project's code, holding its references under the name of the assembly its build writes, where the run builds the project without compiling its code, as for a project in a language whose code Locali doesn't read; null otherwise.</summary>
    public Compilation? ReferenceCompilation { get; init; }

    /// <summary>The project each assembly the build resolves from a project reference comes from, by the project's full path, keyed by the assembly's name.</summary>
    public IReadOnlyDictionary<string, string> ReferencedProjects { get; init; } = new Dictionary<string, string>();

    /// <summary>The name of the assembly the project's build writes, from its compilation or, where the run compiles none of its code, from the compilation of its references; null where its build never reached its compiler.</summary>
    public string? AssemblyName
        => (Compilation ?? ReferenceCompilation)?.AssemblyName;

    /// <summary>Each file the project's build copies beside its output or its published output, by its full path, or null when its items were not read.</summary>
    public IReadOnlySet<string>? CopiedFiles { get; init; }

    /// <summary>Each file the project's build compiles into a binary resource rather than embedding as written, as the SDK compiles a RESX file, by its full path, or null when its items were not read.</summary>
    public IReadOnlySet<string>? CompiledResources { get; init; }

    /// <summary>The patterns the SDK leaves out of every default item of the project, from its <c>DefaultItemExcludes</c>, or null where the load didn't read them.</summary>
    public IReadOnlyList<string>? DefaultItemExcludes { get; init; }

    /// <summary>The patterns the SDK leaves out of the default items it finds in the project's own folder, from its <c>DefaultExcludesInProjectFolder</c>, or null where the load didn't read them.</summary>
    public IReadOnlyList<string>? DefaultExcludesInProjectFolder { get; init; }

    /// <summary>The assembly the project's build writes, or null where the load didn't say it.</summary>
    public string? TargetPath { get; init; }

    /// <summary>The first error the project's build reported, or where it reported none, the first warning with which it left out a reference it couldn't resolve; null where it reported neither.</summary>
    public string? BuildError { get; init; }

    /// <summary>Each package the project compiles against, with the folder it was restored into and the assemblies it ships.</summary>
    public IReadOnlyList<RestoredPackage> Packages { get; init; } = [];

    /// <summary>Each referenced project, by path, the compilation read from the assembly its build wrote, its reference assembly missing.</summary>
    public IReadOnlyList<string> ReferencesReadFromBuiltAssembly { get; init; } = [];

    /// <summary>Each referenced project, by path, compiled for the run in place of its assembly, no assembly of its build being on disk: from its source, or, for an F# project, into a reference assembly by the SDK's F# compiler.</summary>
    public IReadOnlyList<string> ReferencesCompiledFromSource { get; init; } = [];

    /// <summary>The culture the name a satellite assembly holds a file under gives it where that is not the satellite's culture, so the runtime reads the file under no name, or null where the runtime reads it.</summary>
    /// <param name="fullPath">The file, as a full path.</param>
    public string? GetCultureOutsideSatellite(string fullPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(fullPath);

        if (SatelliteCultures?.GetValueOrDefault(fullPath) is not { } satelliteCulture || EmbeddedResourceNames?.GetValueOrDefault(fullPath) is not { } name)
        {
            return null;
        }

        // A satellite's file is read for the first culture its name holds, folders and dots alike separating its parts.
        var nameCulture = name[..^System.IO.Path.GetExtension(name).Length].Split('.', '/').FirstOrDefault(part => LocaleFileNames.IsCulture(part));

        return nameCulture is not null && nameCulture != satelliteCulture ? nameCulture : null;
    }
}
