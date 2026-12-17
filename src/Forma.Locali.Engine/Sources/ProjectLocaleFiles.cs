namespace Forma.Locali.Sources;

using System.Globalization;

using Forma.Framework.Localization;
using Forma.Framework.Localization.Files;
using Forma.Locali.Documents;
using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

/// <summary>Resolves a project's locale files against the types the runtime finds them by.</summary>
public static class ProjectLocaleFiles
{
    /// <summary>Every readable culture-named file the project embeds, and every pack's files naming its assembly, resolved against the compilation, or null when the project's build never reached its compiler or the project is a locale pack, whose files are other assemblies'.</summary>
    /// <remarks>A project whose code the run doesn't compile, such as an F# project, is resolved against the compilation of its references, under the name of the assembly its build writes. Its files are read for a type another project's lookup names, and the run knows none of its types and takes it for no application.</remarks>
    /// <param name="formats">The formats the files are written in, each file read through the one whose extension its name ends with, as the runtime reads it.</param>
    /// <param name="project">The project the files belong to.</param>
    /// <param name="localizationFiles">The locale files this project owns, which the target attributed.</param>
    /// <param name="packs">Every locale pack of the run, none unless given.</param>
    /// <param name="builtAssemblies">Every assembly a project of the run builds, none unless given.</param>
    public static ProjectLocalization? Resolve(
        IReadOnlyList<ILocaleFileFormat> formats,
        LoadedProject project,
        IReadOnlyCollection<string> localizationFiles,
        IReadOnlyList<LocalePack>? packs = null,
        IReadOnlyList<BuiltAssembly>? builtAssemblies = null)
    {
        ArgumentNullException.ThrowIfNull(formats);
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(localizationFiles);

        // A pack embeds its files for the assemblies their names start with, and declares no type of its own to read them.
        if (project.IsLocalePack || (project.Compilation ?? project.ReferenceCompilation) is not { AssemblyName.Length: > 0 } compilation)
        {
            return null;
        }

        var projectDirectory = Path.GetDirectoryName(Path.GetFullPath(project.Path))!;

        // The build embeds under RootNamespace, which a project may declare apart from its assembly name.
        var root = project.RootNamespace ?? compilation.AssemblyName!;
        var configPaths = GetConfigPaths(project);
        var localesDir = ReadLocalesDir(new ProjectLocaleSource([], configPaths, formats), compilation.AssemblyName!);
        var files = new List<ProjectLocaleFile>();
        var unreadFileNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in localizationFiles)
        {
            var fullPath = Path.GetFullPath(file);

            // A file the project does not embed is the host's, and localizes other assemblies' types from the folder beside the application.
            string name;
            if (project.EmbeddedResourceNames is { } resourceNames)
            {
                // A satellite holding a file under another culture's name lists it in no culture.
                if (!resourceNames.TryGetValue(fullPath, out var resourceName) || project.GetCultureOutsideSatellite(fullPath) is not null)
                {
                    continue;
                }

                name = resourceName;
            }
            else if (GetDefaultResourceName(root, projectDirectory, fullPath, localesDir) is { } defaultName)
            {
                name = defaultName;
            }
            else
            {
                continue;
            }

            // The runtime reads a file through the format its name's extension names, and its culture from the name it is embedded under,
            // without the assembly's folder of locale files.
            if (formats.FormatOf(name) is not { } format || LocalizationFileName.Read(name, format.Extension, localesDir) is not { } fileName)
            {
                continue;
            }

            // A file that will not read is the file rules' business, and the runtime reads nothing from it; its name says what it may hold.
            if (Read(format, fullPath, fileName.Culture) is not { } read)
            {
                unreadFileNames[fullPath] = name;
                continue;
            }

            files.Add(new ProjectLocaleFile(fullPath, CultureInfo.GetCultureInfo(fileName.Culture), name, read));
        }

        var source = new ProjectLocaleSource(files, configPaths, formats);

        // A pack is read whole for the project, as the runtime reads it, laid out by the root namespace the project's own config
        // declares and read without .locales, as the runtime reads every pack.
        List<PackLocalization> packLocalizations = [];
        foreach (var pack in packs ?? [])
        {
            foreach (var assembly in pack.Assemblies.Where(assembly => assembly.Target == project))
            {
                var packSource = new AssemblyNamedLocaleSource($"{GetPackName(pack)}/", pack.Files.Select(file => (file.Name, file)), source.GetRootNamespace, LocaleConfig.DefaultLocalesDir, formats);
                packLocalizations.Add(new PackLocalization(pack, assembly, packSource));
            }
        }

        // Placing an application's own files takes its code, so a project whose code goes unread is read as a library.
        var isCompiled = project.Compilation is not null;

        return new ProjectLocalization(
            compilation.AssemblyName!,
            isCompiled ? ResourceTypeNames.GetAll(compilation) : [],
            files,
            unreadFileNames,
            source,
            localesDir,
            packLocalizations,
            isCompiled && IsApplication(compilation),
            isCompiled && GetMark(compilation) is { ConstructorArguments: [{ Value: string markedRootNamespace }] } ? markedRootNamespace : null,
            [.. compilation.ReferencedAssemblyNames.Select(identity => identity.Name)],
            builtAssemblies ?? [],
            formats);
    }

    // The runtime reports a pack's file under the pack assembly's name, which its project file also spells where it did not compile.
    private static string GetPackName(LocalePack pack)
        => pack.Project.Compilation?.AssemblyName is { Length: > 0 } assemblyName ? assemblyName : Path.GetFileNameWithoutExtension(pack.Project.Path);

    /// <summary>The full path of each config file the project embeds, keyed by the name the build embeds it under, which the runtime reads the assembly's settings from; where its items were not read, the one at its root, which the build embeds whenever it is there.</summary>
    /// <param name="project">The project.</param>
    internal static Dictionary<string, string> GetConfigPaths(LoadedProject project)
    {
        var configPaths = new Dictionary<string, string>(StringComparer.Ordinal);

        if (project.EmbeddedResourceNames is null)
        {
            var rootConfig = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(project.Path))!, LocaleConfig.FileName);
            if ((project.RootNamespace ?? (project.Compilation ?? project.ReferenceCompilation)?.AssemblyName) is { Length: > 0 } root && File.Exists(rootConfig))
            {
                configPaths[$"{root}/{LocaleConfig.FileName}"] = rootConfig;
            }

            return configPaths;
        }

        foreach (var (path, name) in project.EmbeddedResourceNames)
        {
            if (Path.GetFileName(path).Equals(LocaleConfig.FileName, StringComparison.OrdinalIgnoreCase))
            {
                configPaths[name] = path;
            }
        }

        return configPaths;
    }

    /// <summary>Whether a compilation builds an application: the assembly that runs, or, where none runs, the one its build marked.</summary>
    /// <param name="compilation">The compilation.</param>
    internal static bool IsApplication(Compilation compilation)
        => compilation.Options.OutputKind is OutputKind.ConsoleApplication or OutputKind.WindowsApplication or OutputKind.WindowsRuntimeApplication
            || GetMark(compilation) is not null;

    // The mark the build writes into an application, recording the root namespace it names the application's locale files under.
    private static AttributeData? GetMark(Compilation compilation)
        => compilation.Assembly.GetAttributes().FirstOrDefault(attribute => attribute.AttributeClass?.ToDisplayString() == typeof(LocaleApplicationAttribute).FullName);

    // A config the runtime cannot place is reported by the rules, which find it refused wherever they read the assembly's names.
    private static string ReadLocalesDir(ProjectLocaleSource configs, string assemblyName)
    {
        try
        {
            return configs.GetLocalesDir(assemblyName);
        }
        catch (LocaleConfigException)
        {
            return LocaleConfig.DefaultLocalesDir;
        }
    }

    // The build embeds every locale file in its folder of locale files, whose folders it names in order, or outside any folder
    // whose name starts with a dot, as {RootNamespace}/{path} with every folder joined by a /.
    private static string? GetDefaultResourceName(string root, string projectDirectory, string fullPath, string localesDir)
    {
        var segments = Path.GetRelativePath(projectDirectory, fullPath).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var folders = segments[..^1];

        if (folders.AsSpan().IndexOf(localesDir.Split('/')) < 0 && folders.Any(folder => folder.StartsWith('.', StringComparison.Ordinal)))
        {
            return null;
        }

        return string.Join('/', [root, .. segments]);
    }

    /// <summary>The file as the runtime reads it, or null when it cannot be opened or will not read, which is the file rules' business.</summary>
    /// <param name="format">The format the file is written in.</param>
    /// <param name="path">The file, as a full path.</param>
    /// <param name="culture">The culture the file's own name gives it.</param>
    public static LocaleFile? Read(ILocaleFileFormat format, string path, string culture)
    {
        ArgumentNullException.ThrowIfNull(format);
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentException.ThrowIfNullOrEmpty(culture);

        try
        {
            using var stream = File.OpenRead(path);

            return format.Read(stream, path, culture);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (LocaleFileException)
        {
            return null;
        }
    }
}
