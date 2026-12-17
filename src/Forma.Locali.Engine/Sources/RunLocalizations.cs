namespace Forma.Locali.Sources;

using System.Globalization;

using Forma.Framework.Localization.Files;
using Forma.Locali.Projects;

/// <summary>The locale files of every project of a run, each resolved against its project's types once, found by project and by the assembly the project builds.</summary>
public sealed class RunLocalizations
{
    private readonly Dictionary<string, ProjectLocalization?> _byProject = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, ProjectLocalization> _byAssembly = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, IReadOnlyList<ILocaleFileFormat>> _formats = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly HashSet<string> _unreadAssemblies = [with(StringComparer.Ordinal)];
    private ILookup<string, UnreadLocaleFile> _unreadFiles = Enumerable.Empty<UnreadLocaleFile>().ToLookup(file => file.AssemblyName);
    private IReadOnlyCollection<string> _namesExtensions = [];
    private IReadOnlyDictionary<string, string> _unreadProjects = new Dictionary<string, string>();

    private RunLocalizations()
    {
    }

    /// <summary>Resolves every project's locale files, each against the projects of the run and the packs naming its assembly.</summary>
    /// <param name="formatsOf">The formats a project's files are written in, each file read through the one whose extension its name ends with, as the runtime reads it.</param>
    /// <param name="projects">Every project the run loaded.</param>
    /// <param name="localizationFilesOf">The locale files a project owns, by the project's path.</param>
    /// <param name="packs">Every locale pack of the run.</param>
    /// <param name="builtAssemblies">Every assembly a project of the run builds.</param>
    /// <param name="namesExtensions">The extensions of the formats the run reads no file through, which the names of their files are read by; none unless given.</param>
    /// <param name="unreadFiles">The locale files of the projects given that the run left unread, asked for once every project's files are read; none unless given.</param>
    /// <param name="unreadAssemblies">The assemblies built by projects of the run whose locale files it read none of, none unless given.</param>
    /// <param name="unreadProjects">The project building each assembly, by the project's full path, keyed by the assembly's name, where the project lies beyond the folder or the one file the run reads, or is excluded from it, so the run can't tell its locale files; none unless given.</param>
    public static RunLocalizations Resolve(
        Func<LoadedProject, IReadOnlyList<ILocaleFileFormat>> formatsOf,
        IReadOnlyList<LoadedProject> projects,
        Func<string, IReadOnlyList<string>> localizationFilesOf,
        IReadOnlyList<LocalePack> packs,
        IReadOnlyList<BuiltAssembly> builtAssemblies,
        IReadOnlyCollection<string>? namesExtensions = null,
        Func<IReadOnlyList<UnreadLocaleFile>>? unreadFiles = null,
        IReadOnlyCollection<string>? unreadAssemblies = null,
        IReadOnlyDictionary<string, string>? unreadProjects = null)
    {
        ArgumentNullException.ThrowIfNull(formatsOf);
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(localizationFilesOf);
        ArgumentNullException.ThrowIfNull(packs);
        ArgumentNullException.ThrowIfNull(builtAssemblies);

        var run = new RunLocalizations { _namesExtensions = namesExtensions ?? [], _unreadProjects = unreadProjects ?? new Dictionary<string, string>() };
        run._unreadAssemblies.UnionWith(unreadAssemblies ?? []);

        // Projects building one assembly, one per platform, are told apart by path, and the first by path speaks for the assembly.
        foreach (var project in projects.OrderBy(project => project.Path, StringComparer.Ordinal))
        {
            var formats = formatsOf(project);
            var localization = ProjectLocaleFiles.Resolve(formats, project, localizationFilesOf(project.Path), packs, builtAssemblies);
            run._formats[project.Path] = formats;

            // The project rules read a project's types, which the run knows only where it compiles the project's code.
            run._byProject[project.Path] = project.Compilation is null ? null : localization;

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

    /// <summary>Whether a project of the run builds the assembly and the run read none of its locale files, since it can't tell the formats the project reads them through.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    public bool IsUnread(string assemblyName)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);

        return _unreadAssemblies.Contains(assemblyName);
    }

    /// <summary>The project building the assembly, by its full path, where it lies beyond the folder or the one file the run reads, or is excluded from it, so the run can't tell its locale files; null otherwise.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    public string? UnreadProjectOf(string assemblyName)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);

        return _unreadProjects.GetValueOrDefault(assemblyName);
    }

    /// <summary>The extension a locale file of the project ends with, which its name is read by: that of the format the run read it through, or of one it reads no file through, or null where the run can't tell it.</summary>
    /// <param name="project">The project, one of the run's.</param>
    /// <param name="file">The file, one of the project's.</param>
    public string? ExtensionOf(LoadedProject project, string file)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentException.ThrowIfNullOrEmpty(file);

        var name = Path.GetFileName(file);

        return _formats.GetValueOrDefault(project.Path)?.FormatOf(name)?.Extension
            ?? _namesExtensions.Where(extension => name.Length > extension.Length && name.EndsWith(extension, StringComparison.Ordinal)).MaxBy(extension => extension.Length);
    }

    /// <summary>The project's locale files resolved against its types, or null when the run doesn't compile the project's code or the project is a locale pack.</summary>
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
