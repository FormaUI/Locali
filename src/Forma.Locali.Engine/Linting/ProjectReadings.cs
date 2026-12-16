namespace Forma.Locali.Linting;

using Forma.Locali.Diagnostics;
using Forma.Locali.Formats;
using Forma.Locali.Projects;
using Forma.Locali.Sources;

/// <summary>A format the run reads a project's files and lookups through, with the applications whose runtime reads them so.</summary>
/// <param name="Format">The format.</param>
/// <param name="Applications">The paths of the applications whose runtime reads the project through the format, none for a library's own reading.</param>
internal sealed record ProjectReading(ProjectFormat Format, IReadOnlyList<string> Applications);

/// <summary>A format the run reads through, the projects it reads in it, and every project of the run they reach.</summary>
/// <param name="Format">The format.</param>
/// <param name="Projects">The paths of the projects whose files and lookups the run reads through the format, each with the applications reading it so.</param>
/// <param name="Reach">The paths of those projects and of every project of the run they reference, directly or through another.</param>
internal sealed record FormatReading(ProjectFormat Format, IReadOnlyDictionary<string, IReadOnlyList<string>> Projects, IReadOnlySet<string> Reach);

/// <summary>The readings of each project of a run.</summary>
/// <remarks>
/// An application of the run, test projects aside, reads every project it references, directly or through another, through its own
/// format, as its runtime does. An application, and a project no application of the run references, is read through its own format.
/// Formats are one reading where the run reads through the same loaded format, and a finding of several readings is reported once,
/// naming the applications of the readings it holds in where it holds in only some.
/// </remarks>
internal sealed class ProjectReadings
{
    private readonly Dictionary<string, IReadOnlyList<ProjectReading>> _byProject;

    private ProjectReadings(Dictionary<string, IReadOnlyList<ProjectReading>> byProject, Dictionary<string, string[]> references)
    {
        _byProject = byProject;
        Formats =
        [
            .. byProject
                .SelectMany(pair => pair.Value.Select(reading => (Project: pair.Key, Reading: reading)))
                .GroupBy(entry => KeyOf(entry.Reading.Format))
                .Select(group =>
                {
                    var projects = group.ToDictionary(entry => entry.Project, entry => entry.Reading.Applications, StringComparer.OrdinalIgnoreCase);

                    return new FormatReading(group.First().Reading.Format, projects, Reach(references, projects.Keys));
                }),
        ];
    }

    /// <summary>Every format the run reads through, each once.</summary>
    public IReadOnlyList<FormatReading> Formats { get; }

    /// <summary>Finds the readings of each project of a run.</summary>
    /// <param name="projects">Every project the run loaded.</param>
    /// <param name="formats">The format each project reads its files through, by the project's full path.</param>
    public static ProjectReadings Of(IReadOnlyList<LoadedProject> projects, IReadOnlyDictionary<string, ProjectFormat> formats)
    {
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(formats);

        var byPath = projects
            .GroupBy(project => Path.GetFullPath(project.Path), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);
        var byAssembly = projects
            .Where(project => project.Compilation?.AssemblyName is { Length: > 0 })
            .ToLookup(project => project.Compilation!.AssemblyName!, project => Path.GetFullPath(project.Path), StringComparer.Ordinal);
        var references = byPath.ToDictionary(
            pair => pair.Key,
            pair => pair.Value
                .SelectMany(project => project.Compilation?.ReferencedAssemblyNames.Select(identity => identity.Name) ?? [])
                .SelectMany(name => byAssembly[name])
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            StringComparer.OrdinalIgnoreCase);

        var applications = byPath.Where(pair => pair.Value.Any(IsApplication)).Select(pair => pair.Key).Order(StringComparer.Ordinal).ToArray();
        var hosts = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var application in applications)
        {
            foreach (var reached in Reach(references, [application]).Where(path => !path.Equals(application, StringComparison.OrdinalIgnoreCase)))
            {
                if (!hosts.TryGetValue(reached, out var readers))
                {
                    hosts[reached] = readers = [];
                }

                readers.Add(application);
            }
        }

        var byProject = new Dictionary<string, IReadOnlyList<ProjectReading>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, own) in formats)
        {
            byProject[path] = applications.Contains(path, StringComparer.OrdinalIgnoreCase) ? [new ProjectReading(own, [path])]
                : hosts.TryGetValue(path, out var readers) ? [.. readers.GroupBy(reader => KeyOf(formats[reader])).Select(group => new ProjectReading(formats[group.First()], [.. group]))]
                : [new ProjectReading(own, [])];
        }

        return new ProjectReadings(byProject, references);
    }

    /// <summary>The readings of a project of the run, or none where the run didn't load it.</summary>
    /// <param name="projectPath">The project's path.</param>
    public IReadOnlyList<ProjectReading> Of(string projectPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(projectPath);

        return _byProject.GetValueOrDefault(Path.GetFullPath(projectPath), []);
    }

    /// <summary>The readings of a file owned by the projects given, each format once with the applications of every project reading it so.</summary>
    /// <param name="projectPaths">The paths of the projects owning the file.</param>
    public IReadOnlyList<ProjectReading> OfFile(IEnumerable<string> projectPaths)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);

        return
        [
            .. projectPaths
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .SelectMany(Of)
                .GroupBy(reading => KeyOf(reading.Format))
                .Select(group => new ProjectReading(group.First().Format, [.. group.SelectMany(reading => reading.Applications).Distinct(StringComparer.OrdinalIgnoreCase)])),
        ];
    }

    /// <summary>The findings of each reading of one file or project, each once, naming the applications of the readings it holds in where it holds in only some.</summary>
    /// <param name="readings">The readings.</param>
    /// <param name="findings">What each reading found, in the readings' order.</param>
    public static IReadOnlyList<LintingDiagnostic> Merge(IReadOnlyList<ProjectReading> readings, IReadOnlyList<IReadOnlyList<LintingDiagnostic>> findings)
    {
        ArgumentNullException.ThrowIfNull(readings);
        ArgumentNullException.ThrowIfNull(findings);

        if (findings.Count == 1)
        {
            return findings[0];
        }

        var holdingIn = new Dictionary<LintingDiagnostic, HashSet<int>>();
        var order = new List<LintingDiagnostic>();
        for (var index = 0; index < findings.Count; index++)
        {
            foreach (var diagnostic in findings[index])
            {
                if (!holdingIn.TryGetValue(diagnostic, out var indexes))
                {
                    holdingIn[diagnostic] = indexes = [];
                    order.Add(diagnostic);
                }

                indexes.Add(index);
            }
        }

        return
        [
            .. order.Select(diagnostic =>
            {
                string[] names = holdingIn[diagnostic].Count == findings.Count
                    ? []
                    : [.. holdingIn[diagnostic].SelectMany(index => readings[index].Applications).Select(Path.GetFileNameWithoutExtension).OfType<string>().Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

                return names.Length == 0 ? diagnostic : diagnostic with { Message = $"{diagnostic.Message} This holds for {string.Join(" and ", names.Select(name => $"'{name}'"))}." };
            }),
        ];
    }

    // One reading for each format the run loaded, and one for each project whose format it reads nothing through.
    private static object KeyOf(ProjectFormat format)
        => (object?)format.Format ?? format;

    // The runtime of an application runs it, so a test project, whose runner hosts it, speaks for no application.
    private static bool IsApplication(LoadedProject project)
        => !project.IsTestProject && project.Compilation is { } compilation && ProjectLocaleFiles.IsApplication(compilation);

    private static HashSet<string> Reach(Dictionary<string, string[]> references, IEnumerable<string> projects)
    {
        var reached = projects.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>(reached);
        while (pending.TryPop(out var project))
        {
            foreach (var referenced in references.GetValueOrDefault(project, []))
            {
                if (reached.Add(referenced))
                {
                    pending.Push(referenced);
                }
            }
        }

        return reached;
    }
}
