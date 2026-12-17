namespace Forma.Locali.Linting;

using System.Collections.Frozen;

using Forma.Locali.Diagnostics;
using Forma.Locali.Formats;
using Forma.Locali.Projects;
using Forma.Locali.Sources;

/// <summary>The formats the run reads a project's files and lookups through, with the applications whose runtime reads them so.</summary>
/// <param name="Formats">The formats.</param>
/// <param name="Applications">The paths of the applications whose runtime reads the project through the formats, none for a library's own reading.</param>
internal sealed record ProjectReading(ProjectFormats Formats, IReadOnlyList<string> Applications)
{
    /// <summary>The paths of the locale packs of the run the applications reference that their builds don't record, which their runtime never reads.</summary>
    public IReadOnlySet<string> UnrecordedPacks { get; init; } = FrozenSet<string>.Empty;
}

/// <summary>The formats the run reads through together, the projects it reads in them, and every project of the run they reach.</summary>
/// <param name="Formats">The formats.</param>
/// <param name="Projects">The paths of the projects whose files and lookups the run reads through the formats, each with the applications reading it so.</param>
/// <param name="Reach">The paths of those projects and of every project of the run they reference, directly or through another, but the packs in <paramref name="UnrecordedPacks"/>.</param>
/// <param name="UnrecordedPacks">The paths of the locale packs of the run the reading's applications reference that their builds don't record, which their runtime never reads.</param>
internal sealed record FormatReading(ProjectFormats Formats, IReadOnlyDictionary<string, IReadOnlyList<string>> Projects, IReadOnlySet<string> Reach, IReadOnlySet<string> UnrecordedPacks);

/// <summary>The readings of each project of a run.</summary>
/// <remarks>
/// An application of the run, test projects aside, reads every project it references, directly or through another, through its own
/// formats, as its runtime does, but a locale pack its build doesn't record, which its runtime never reads. An application, and a project
/// no application of the run references, is read through its own formats. Projects share a reading where the run reads through the same
/// loaded formats and their applications leave the same packs unrecorded, and a finding of several readings is reported once,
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
                .GroupBy(entry => KeyOf(entry.Reading.Formats, entry.Reading.UnrecordedPacks))
                .Select(group =>
                {
                    var projects = group.ToDictionary(entry => entry.Project, entry => entry.Reading.Applications, StringComparer.OrdinalIgnoreCase);
                    var unrecorded = group.First().Reading.UnrecordedPacks;

                    return new FormatReading(group.First().Reading.Formats, projects, Reach(references, projects.Keys, unrecorded), unrecorded);
                }),
        ];
    }

    /// <summary>Every set of formats the run reads through, each once.</summary>
    public IReadOnlyList<FormatReading> Formats { get; }

    /// <summary>Finds the readings of each project of a run.</summary>
    /// <param name="projects">Every project the run loaded.</param>
    /// <param name="formats">The formats each project reads its files through, by the project's full path.</param>
    public static ProjectReadings Of(IReadOnlyList<LoadedProject> projects, IReadOnlyDictionary<string, ProjectFormats> formats)
    {
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(formats);

        var byPath = ByPath(projects);
        var references = ReferencesOf(byPath);

        var applications = byPath.Where(pair => pair.Value.Any(IsApplication)).Select(pair => pair.Key).Order(StringComparer.Ordinal).ToArray();
        var unrecorded = UnrecordedPacksOf(byPath, references, applications);
        var hosts = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var application in applications)
        {
            foreach (var reached in Reach(references, [application], unrecorded[application]).Where(path => !path.Equals(application, StringComparison.OrdinalIgnoreCase)))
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
            byProject[path] = applications.Contains(path, StringComparer.OrdinalIgnoreCase) ? [new ProjectReading(own, [path]) { UnrecordedPacks = unrecorded[path] }]
                : hosts.TryGetValue(path, out var readers) ? [.. readers.GroupBy(reader => KeyOf(formats[reader], unrecorded[reader])).Select(group => new ProjectReading(formats[group.First()], [.. group]) { UnrecordedPacks = unrecorded[group.First()] })]
                : [new ProjectReading(own, [])];
        }

        return new ProjectReadings(byProject, references);
    }

    /// <summary>Every project of a run each project reaches, by full path: itself and each project of the run it references, directly or through another.</summary>
    /// <param name="projects">Every project the run loaded.</param>
    public static IReadOnlyDictionary<string, IReadOnlySet<string>> ReachOf(IReadOnlyList<LoadedProject> projects)
    {
        ArgumentNullException.ThrowIfNull(projects);

        var references = ReferencesOf(ByPath(projects));

        return references.Keys.ToDictionary(path => path, path => (IReadOnlySet<string>)Reach(references, [path]), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The readings of a project of the run, or none where the run didn't load it.</summary>
    /// <param name="projectPath">The project's path.</param>
    public IReadOnlyList<ProjectReading> Of(string projectPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(projectPath);

        return _byProject.GetValueOrDefault(Path.GetFullPath(projectPath), []);
    }

    /// <summary>The readings of a file owned by the projects given, each set of formats once with the applications of every project reading it so.</summary>
    /// <param name="projectPaths">The paths of the projects owning the file.</param>
    public IReadOnlyList<ProjectReading> OfFile(IEnumerable<string> projectPaths)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);

        return
        [
            .. projectPaths
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .SelectMany(Of)
                .GroupBy(reading => KeyOf(reading.Formats, FrozenSet<string>.Empty))
                .Select(group => new ProjectReading(group.First().Formats, [.. group.SelectMany(reading => reading.Applications).Distinct(StringComparer.OrdinalIgnoreCase)])),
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

    // One reading for each set of formats the run loaded alike, a format it reads nothing through counting as itself, and one for each
    // reason it can't tell a project's formats, apart for each set of packs its applications leave unrecorded.
    private static ReadingKey KeyOf(ProjectFormats formats, IReadOnlySet<string> unrecordedPacks)
        => new(
            formats.IsKnown,
            formats.Problem,
            [.. formats.Formats.OrderBy(format => format.Extension, StringComparer.Ordinal).Select(format => (object?)format.Format ?? format)],
            string.Join('\n', unrecordedPacks.Select(path => path.ToUpperInvariant()).Order(StringComparer.Ordinal)));

    // Formats loaded alike are the same instances, and those the run reads nothing through are equal records.
    private sealed record ReadingKey(bool IsKnown, string? Problem, IReadOnlyList<object> Formats, string UnrecordedPacks)
    {
        public bool Equals(ReadingKey? other)
            => other is not null && IsKnown == other.IsKnown && Problem == other.Problem && Formats.SequenceEqual(other.Formats) && UnrecordedPacks == other.UnrecordedPacks;

        public override int GetHashCode()
            => Formats.Aggregate(HashCode.Combine(IsKnown, Problem, UnrecordedPacks), HashCode.Combine);
    }

    // The runtime of an application runs it, so a test project, whose runner hosts it, speaks for no application, and nor does a project
    // whose code the run doesn't compile, since the run can't place its own files.
    private static bool IsApplication(LoadedProject project)
        => !project.IsTestProject && project.Compilation is { } compilation && ProjectLocaleFiles.IsApplication(compilation);

    // The projects of the run by full path, those building one project file for several platforms together.
    private static Dictionary<string, LoadedProject[]> ByPath(IReadOnlyList<LoadedProject> projects)
        => projects.GroupBy(project => Path.GetFullPath(project.Path), StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);

    // The projects of the run each project references directly, by full path, a project whose code the run doesn't compile among them.
    private static Dictionary<string, string[]> ReferencesOf(Dictionary<string, LoadedProject[]> byPath)
    {
        var byAssembly = byPath.Values
            .SelectMany(projects => projects)
            .Where(project => (project.Compilation ?? project.ReferenceCompilation)?.AssemblyName is { Length: > 0 })
            .ToLookup(project => (project.Compilation ?? project.ReferenceCompilation)!.AssemblyName!, project => Path.GetFullPath(project.Path), StringComparer.Ordinal);

        return byPath.ToDictionary(
            pair => pair.Key,
            pair => pair.Value
                .SelectMany(project => (project.Compilation ?? project.ReferenceCompilation)?.ReferencedAssemblyNames.Select(identity => identity.Name) ?? [])
                .SelectMany(name => byAssembly[name])
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            StringComparer.OrdinalIgnoreCase);
    }

    // The locale packs of the run each application reaches that its runtime never reads, by the application's full path: none where its
    // runtime may read any.
    private static Dictionary<string, IReadOnlySet<string>> UnrecordedPacksOf(Dictionary<string, LoadedProject[]> byPath, Dictionary<string, string[]> references, string[] applications)
    {
        LoadedProject[] projects = [.. byPath.Values.SelectMany(group => group)];
        var packs = byPath.Where(pair => pair.Value.Any(project => project.IsLocalePack)).ToDictionary(pair => pair.Key, pair => ApplicationLocalePacks.NamesOfPacks(pair.Value), StringComparer.OrdinalIgnoreCase);

        IReadOnlySet<string> UnreadBy(string application)
        {
            var read = byPath[application].Where(IsApplication).Select(project => ApplicationLocalePacks.ReadBy(project, projects)).ToArray();
            if (read.Any(names => names is null))
            {
                return FrozenSet<string>.Empty;
            }

            return Reach(references, [application])
                .Where(path => packs.TryGetValue(path, out var names) && !names.Any(name => read.Any(set => set!.Contains(name))))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        return applications.ToDictionary(application => application, UnreadBy, StringComparer.OrdinalIgnoreCase);
    }

    private static HashSet<string> Reach(Dictionary<string, string[]> references, IEnumerable<string> projects, IReadOnlySet<string>? excluded = null)
    {
        var reached = projects.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>(reached);
        while (pending.TryPop(out var project))
        {
            foreach (var referenced in references.GetValueOrDefault(project, []))
            {
                if (excluded?.Contains(referenced) != true && reached.Add(referenced))
                {
                    pending.Push(referenced);
                }
            }
        }

        return reached;
    }
}
