namespace Forma.Locali.Sources;

using Forma.Framework.Localization.Files;
using Forma.Locali.Projects;

/// <summary>The locale files of every project of a run, each resolved against its project's types once, found by project and by the assembly the project builds.</summary>
public sealed class RunLocalizations
{
    private readonly Dictionary<string, ProjectLocalization?> _byProject = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, ProjectLocalization> _byAssembly = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, ILocaleFileFormat> _formats = [with(StringComparer.OrdinalIgnoreCase)];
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
    public static RunLocalizations Resolve(
        Func<LoadedProject, ILocaleFileFormat> formatOf,
        IReadOnlyList<LoadedProject> projects,
        Func<string, IReadOnlyList<string>> localizationFilesOf,
        IReadOnlyList<LocalePack> packs,
        IReadOnlyList<BuiltAssembly> builtAssemblies,
        string? namesExtension = null)
    {
        ArgumentNullException.ThrowIfNull(formatOf);
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(localizationFilesOf);
        ArgumentNullException.ThrowIfNull(packs);
        ArgumentNullException.ThrowIfNull(builtAssemblies);

        var run = new RunLocalizations { _namesExtension = namesExtension };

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

        return run;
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
