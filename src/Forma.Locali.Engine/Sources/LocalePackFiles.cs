namespace Forma.Locali.Sources;

using System.Globalization;

using Forma.Framework.Localization.Files;
using Forma.Locali.Documents;
using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

/// <summary>Resolves a locale pack's files against the projects of the run, by the assemblies their names start with.</summary>
public static class LocalePackFiles
{
    /// <summary>The pack's files, each resolved to the longest assembly name the run builds or references that its name starts with, or null when the project is not a locale pack or its items were not read.</summary>
    /// <param name="formats">The formats the files are written in, each file read through the one whose extension its name ends with, as the runtime reads it.</param>
    /// <param name="project">The project the files belong to.</param>
    /// <param name="localizationFiles">The locale files this project owns, which the target attributed.</param>
    /// <param name="projects">Every project the run loaded, which the files are resolved against.</param>
    public static LocalePack? Resolve(IReadOnlyList<ILocaleFileFormat> formats, LoadedProject project, IReadOnlyCollection<string> localizationFiles, LoadedProjects projects)
    {
        ArgumentNullException.ThrowIfNull(formats);
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(localizationFiles);
        ArgumentNullException.ThrowIfNull(projects);

        // Without the project's items no file is known to be embedded, and the runtime reads a pack's files by the names the build gives them.
        if (!project.IsLocalePack || project.EmbeddedResourceNames is not { } resourceNames)
        {
            return null;
        }

        var (built, knownNames) = Assemblies(projects);
        var assemblies = new Dictionary<string, List<ProjectLocaleFile>>(StringComparer.Ordinal);
        var fileNames = new Dictionary<string, PackFileName>(StringComparer.OrdinalIgnoreCase);

        // The runtime reads every pack's names without .locales, whatever its project's config names.
        foreach (var file in localizationFiles)
        {
            var fullPath = Path.GetFullPath(file);
            if (!resourceNames.TryGetValue(fullPath, out var name)
                || formats.FormatOf(name) is not { } format
                || LocalizationFileName.Read(name, format.Extension, LocaleConfig.DefaultLocalesDir) is not { } fileName)
            {
                continue;
            }

            var packFileName = new PackFileName(name, fileName, Starting(fileName, knownNames));
            fileNames[fullPath] = packFileName;

            // A file is held to the types of the assembly its name spells longest, since a shorter one reads it as another assembly's namespace.
            if (packFileName.AssemblyName is not { } assemblyName)
            {
                continue;
            }

            if (!assemblies.TryGetValue(assemblyName, out var files))
            {
                assemblies[assemblyName] = files = [];
            }

            // A file that will not read is the file rules' business, and its name still names its assembly.
            if (ProjectLocaleFiles.Read(format, fullPath, fileName.Culture) is { } read)
            {
                files.Add(new ProjectLocaleFile(fullPath, CultureInfo.GetCultureInfo(fileName.Culture), name, read));
            }
        }

        return new LocalePack(
            project,
            [.. assemblies
                .OrderBy(assembly => assembly.Key, StringComparer.Ordinal)
                .Select(assembly => new LocalePackAssembly(assembly.Key, assembly.Value, built.GetValueOrDefault(assembly.Key)))],
            fileNames,
            projects.IsWholeSolution && projects.All.All(candidate => candidate.AssemblyName is not null));
    }

    /// <summary>Every locale pack of the run, each resolved against the run's projects.</summary>
    /// <param name="formatsOf">The formats a pack's files are written in, read as the runtime reads them.</param>
    /// <param name="projects">Every project the run loaded.</param>
    /// <param name="localizationFilesOf">The locale files a project owns, by the project's path.</param>
    public static IReadOnlyList<LocalePack> ResolveAll(Func<LoadedProject, IReadOnlyList<ILocaleFileFormat>> formatsOf, LoadedProjects projects, Func<string, IReadOnlyList<string>> localizationFilesOf)
    {
        ArgumentNullException.ThrowIfNull(formatsOf);
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(localizationFilesOf);

        return [.. projects.All
            .Where(project => project.IsLocalePack)
            .Select(project => Resolve(formatsOf(project), project, localizationFilesOf(project.Path), projects))
            .OfType<LocalePack>()];
    }

    /// <summary>Each project of the run that a locale pack's resources of the given extensions name, by the longest assembly name each starts with, read as the format of its extension reads it.</summary>
    /// <param name="project">The locale pack.</param>
    /// <param name="extensions">The extensions of the formats whose files are named, each with its leading dot.</param>
    /// <param name="projects">Every project the run loaded, which the names are resolved against.</param>
    public static IReadOnlyList<LoadedProject> ProjectsNamed(LoadedProject project, IReadOnlyCollection<string> extensions, LoadedProjects projects)
        => [.. FilesNaming(project, extensions, projects).Select(file => file.Project).Distinct()];

    /// <summary>Each embedded file of a locale pack whose resource name, read with one of the given extensions, names a project of the run, with the project, the assembly name the file's name starts with and the culture it gives the file, once for each reading naming one.</summary>
    /// <param name="project">The locale pack.</param>
    /// <param name="extensions">The extensions of the formats whose files are named, each with its leading dot.</param>
    /// <param name="projects">Every project the run loaded, which the names are resolved against.</param>
    public static IReadOnlyList<(string Path, LoadedProject Project, string AssemblyName, string Culture)> FilesNaming(LoadedProject project, IReadOnlyCollection<string> extensions, LoadedProjects projects)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(extensions);
        ArgumentNullException.ThrowIfNull(projects);

        if (!project.IsLocalePack || project.EmbeddedResourceNames is not { } resourceNames || extensions.Count == 0)
        {
            return [];
        }

        var (built, knownNames) = Assemblies(projects);
        var named = new List<(string Path, LoadedProject Project, string AssemblyName, string Culture)>();

        foreach (var (path, name) in resourceNames)
        {
            foreach (var extension in extensions)
            {
                if (LocalizationFileName.Read(name, extension, LocaleConfig.DefaultLocalesDir) is { } fileName
                    && new PackFileName(name, fileName, Starting(fileName, knownNames)).AssemblyName is { } assemblyName
                    && built.GetValueOrDefault(assemblyName) is { } target)
                {
                    named.Add((path, target, assemblyName, fileName.Culture));
                }
            }
        }

        return named;
    }

    /// <summary>Where a pack's file stands in the project it localizes: its path in the pack, placed in the project's folder with its assembly's folder left out.</summary>
    /// <param name="pack">The locale pack.</param>
    /// <param name="target">The project the file localizes.</param>
    /// <param name="assemblyName">The assembly name the file's name starts with.</param>
    /// <param name="fullPath">The file, as a full path.</param>
    public static string StandIn(LoadedProject pack, LoadedProject target, string assemblyName, string fullPath)
    {
        ArgumentNullException.ThrowIfNull(pack);
        ArgumentNullException.ThrowIfNull(target);

        var relative = Path.GetRelativePath(Path.GetDirectoryName(Path.GetFullPath(pack.Path))!, fullPath);
        var segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        return Path.Combine([Path.GetDirectoryName(Path.GetFullPath(target.Path))!, .. segments.Where(segment => segment != assemblyName)]);
    }

    // The projects of the run by the assembly each builds, and every assembly name the run builds or references, split at its dots.
    private static (Dictionary<string, LoadedProject> Built, (string Name, string[] Parts)[] KnownNames) Assemblies(LoadedProjects projects)
    {
        var built = new Dictionary<string, LoadedProject>(StringComparer.Ordinal);
        var known = new HashSet<string>(StringComparer.Ordinal);

        foreach (var candidate in projects.All)
        {
            // A project whose code the run doesn't compile builds its assembly all the same, under the name its references' compilation carries.
            if ((candidate.Compilation ?? candidate.ReferenceCompilation) is not { } compilation)
            {
                continue;
            }

            if (compilation.AssemblyName is { Length: > 0 } assemblyName)
            {
                built.TryAdd(assemblyName, candidate);
                known.Add(assemblyName);
            }

            known.UnionWith(compilation.ReferencedAssemblyNames.Select(identity => identity.Name));
        }

        return (built, [.. known.Order(StringComparer.Ordinal).Select(assemblyName => (assemblyName, assemblyName.Split('.')))]);
    }

    // The runtime reads a file for every assembly its name starts with, the culture standing before the name or after it.
    private static string[] Starting(LocaleFileName fileName, (string Name, string[] Parts)[] knownNames)
        => [.. knownNames.Where(known => fileName.Parts.AsSpan().StartsWith(known.Parts)).Select(known => known.Name)];
}
