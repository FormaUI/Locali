namespace Forma.Locali.Linting;

using Forma.Locali.Formats;
using Forma.Locali.Projects;

/// <summary>Which files each project's build hands an application reading the project through the application's formats.</summary>
/// <remarks>
/// A project's build embeds the files of its own formats, and each file it names as an embedded resource whatever its extension, as
/// written. A file it compiles into a binary resource, as the SDK compiles a RESX file, reaches no format, in the project or elsewhere. A file
/// it copies beside its output reaches the application's output, where the host's folder may read it as the host's own rather than the
/// project's, so the run can't tell how it is read; any other file of another format reaches no application. Where the project's build
/// can't say its formats, or the run didn't read its items, the run can't tell whether a file of another format reaches the application.
/// </remarks>
/// <param name="formats">The formats each project's own build gives, keyed by the project's full path.</param>
/// <param name="projects">The projects the run loaded.</param>
internal sealed class LocaleFileDelivery(IReadOnlyDictionary<string, ProjectFormats> formats, IEnumerable<LoadedProject> projects)
{
    private readonly IReadOnlyDictionary<string, ProjectFormats> _formats = formats ?? throw new ArgumentNullException(nameof(formats));
    private readonly Dictionary<string, LoadedProject> _projects = (projects ?? throw new ArgumentNullException(nameof(projects)))
        .DistinctBy(project => Path.GetFullPath(project.Path), StringComparer.OrdinalIgnoreCase)
        .ToDictionary(project => Path.GetFullPath(project.Path), StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the project's build hands the file to an application reading it, or null where the run can't tell; a project the run didn't load is taken to.</summary>
    /// <param name="projectPath">The project owning or embedding the file.</param>
    /// <param name="file">The file.</param>
    public bool? Delivers(string projectPath, string file)
    {
        var path = Path.GetFullPath(projectPath);
        var fullPath = Path.GetFullPath(file);
        _projects.TryGetValue(path, out var project);
        if (project?.CompiledResources?.Contains(fullPath) == true)
        {
            return false;
        }

        if (!_formats.TryGetValue(path, out var own))
        {
            return true;
        }

        if (!own.IsKnown)
        {
            return null;
        }

        if (own.IsLocaleFile(file))
        {
            return true;
        }

        if (project is null || project.EmbeddedResourceNames is not { } names || project.CopiedFiles is not { } copied)
        {
            return null;
        }

        return names.ContainsKey(fullPath) ? true : copied.Contains(fullPath) ? null : false;
    }

    /// <summary>Why the run can't tell whether the project's build hands the file to an application.</summary>
    /// <param name="projectPath">The project owning or embedding the file.</param>
    /// <param name="file">The file.</param>
    public string ProblemOf(string projectPath, string file)
    {
        var path = Path.GetFullPath(projectPath);
        if (_formats.TryGetValue(path, out var own) && own is { IsKnown: false, Problem: { } problem })
        {
            return problem;
        }

        return _projects.TryGetValue(path, out var project) && project.CopiedFiles?.Contains(Path.GetFullPath(file)) == true
            ? "its project's build copies it beside the application, where the host's folder may read it as the host's own, which the run doesn't model"
            : "the run didn't read its project's items, so it can't tell whether the build embeds this file";
    }

    /// <summary>Whether the project's own build can't say its formats, so the run reads none of its files in any reading.</summary>
    /// <param name="projectPath">The project.</param>
    public bool IsUnknown(string projectPath)
        => _formats.TryGetValue(Path.GetFullPath(projectPath), out var own) && !own.IsKnown;
}
