namespace Forma.Locali.Sources;

using System.Globalization;

using Forma.Framework.Localization.Files;
using Forma.Locali.Projects;

/// <summary>The locale files of every project of a run, each resolved against its project's types once, found by project and by the assembly the project builds.</summary>
public sealed class RunLocalizations
{
    private readonly Dictionary<string, ProjectLocalization?> _byProject = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, ProjectLocalization> _byAssembly = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, ILocaleFileFormat> _formats = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly HashSet<string> _unreadAssemblies = [with(StringComparer.Ordinal)];
    private ILookup<string, UnreadLocaleFile> _unreadFiles = Enumerable.Empty<UnreadLocaleFile>().ToLookup(file => file.AssemblyName);
    private string? _namesExtension;

    private RunLocalizations()
    {
    }

    /// <summary>Resolves every project's locale files, each against the projects of the run and the packs naming its assembly.</summary>
    /// <param name="formatOf">The format a project's files are written in, read as the runtime reads it.</param>
    /// <param name="projects">Every project the run loaded.</param>
    /// <param name="localizationFilesOf">The locale files a project owns, by the project's path.</param>
    /// <param name="packs">Every locale pack of the run.</param>
    /// <param name="builtAssemblies">Every assembly a project of the run builds.</param>
    /// <param name="namesExtension">The extension the locale files of a project the run reads none of end with, which their names are read by, or null where the run can't tell it.</param>
    /// <param name="unreadFiles">The locale files of the projects given that the run left unread, asked for once every project's files are read; none unless given.</param>
    /// <param name="unreadAssemblies">The assemblies built by projects of the run whose locale files it read none of, none unless given.</param>
    public static RunLocalizations Resolve(
        Func<LoadedProject, ILocaleFileFormat> formatOf,
        IReadOnlyList<LoadedProject> projects,
        Func<string, IReadOnlyList<string>> localizationFilesOf,
        IReadOnlyList<LocalePack> packs,
        IReadOnlyList<BuiltAssembly> builtAssemblies,
        string? namesExtension = null,
        Func<IReadOnlyList<UnreadLocaleFile>>? unreadFiles = null,
        IReadOnlyCollection<string>? unreadAssemblies = null)
    {
        ArgumentNullException.ThrowIfNull(formatOf);
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(localizationFilesOf);
        ArgumentNullException.ThrowIfNull(packs);
        ArgumentNullException.ThrowIfNull(builtAssemblies);

        var run = new RunLocalizations { _namesExtension = namesExtension };
        run._unreadAssemblies.UnionWith(unreadAssemblies ?? []);

        // Projects building one assembly, one per platform, are told apart by path, and the first by path speaks for the assembly.
        foreach (var project in projects.OrderBy(project => project.Path, StringComparer.Ordinal))
        {
            var format = formatOf(project);
            var localization = ProjectLocaleFiles.Resolve(format, project, localizationFilesOf(project.Path), packs, builtAssemblies);
            run._formats[project.Path] = format;
            run._byProject[project.Path] = localization;

            if (localization is not null)
            {
                run._byAssembly.TryAdd(localization.AssemblyName, localization);
            }
        }

        // Which files a format failed on is known only once it has read them all.
        run._unreadFiles = (unreadFiles?.Invoke() ?? []).ToLookup(file => file.AssemblyName, StringComparer.Ordinal);

        return run;
    }

    /// <summary>Whether a locale file the run left unread may localize a type of the assembly in a culture the predicate accepts: one of the assembly's own, one a locale pack holds for it, or, where the assembly reading the type is an application, one of the application's named for the assembly.</summary>
    /// <param name="assemblyName">The assembly declaring the type.</param>
    /// <param name="readerAssemblyName">The assembly of the project whose lookup reads the type, or null where none does.</param>
    /// <param name="isCulture">Whether a culture is one the finding concerns.</param>
    public bool MayBeSupplied(string assemblyName, string? readerAssemblyName, Func<CultureInfo, bool> isCulture)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);
        ArgumentNullException.ThrowIfNull(isCulture);

        // Any file of the assembly may hold entries for any of its types, through a section named from its root.
        return _unreadFiles[assemblyName].Any(file => isCulture(file.Culture))
            || (readerAssemblyName is { } reader && reader != assemblyName && _byAssembly.GetValueOrDefault(reader) is { IsApplication: true } application
                && _unreadFiles[reader].Any(file => isCulture(file.Culture) && application.IsUnreadFileFor(file.Path, assemblyName)));
    }

    /// <summary>Whether a project of the run builds the assembly and the run read none of its locale files, its format being one it can't read through.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    public bool IsUnread(string assemblyName)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);

        return _unreadAssemblies.Contains(assemblyName);
    }

    /// <summary>The extension the project's locale files end with, which their names are read by: that of the format the run read them through, the one given for a project it read none of, or null where the run can't tell it.</summary>
    /// <param name="project">The project, one of the run's.</param>
    public string? ExtensionOf(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        return _formats.TryGetValue(project.Path, out var format) ? format.Extension : _namesExtension;
    }

    /// <summary>The project's locale files resolved against its types, or null when the project did not compile or is a locale pack.</summary>
    /// <param name="project">The project, one of the run's.</param>
    public ProjectLocalization? ForProject(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        return _byProject.GetValueOrDefault(project.Path);
    }

    /// <summary>The locale files of the project of the run building an assembly, which the runtime reads a type of that assembly from, or null when no project of the run builds it.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    public ProjectLocalization? ForAssembly(string assemblyName)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);

        return _byAssembly.GetValueOrDefault(assemblyName);
    }
}
