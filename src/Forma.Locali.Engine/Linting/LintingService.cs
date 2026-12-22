namespace Forma.Locali.Linting;

using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;

using Forma.Framework.Localization.Files;
using Forma.Locali.Cli;
using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Flow;
using Forma.Locali.Formats;
using Forma.Locali.Projects;
using Forma.Locali.Sources;

using Microsoft.Extensions.Options;

/// <summary>Lints the localization files and the source callsites the target names.</summary>
/// <param name="options">What the command line asked for.</param>
/// <param name="resolver">Turns the path into a file set.</param>
/// <param name="loader">Loads the projects the source files belong to.</param>
/// <param name="localizationFileLinter">Checks one localization file.</param>
/// <param name="sourcesLinter">Checks the keys written at callsites.</param>
/// <param name="projectLinter">Checks a project's locale files read whole.</param>
/// <param name="lintingConfiguration">The one <c>.locali.json</c> the run applies.</param>
/// <param name="localeFormats">Resolves the formats each project's build gives, and carries the one the tool reads every other file through.</param>
/// <param name="localeBackends">Loads each format a project reads its files through where the tool doesn't carry it.</param>
/// <param name="releases">The releases of Locali, which name the one targeting the versions a project takes.</param>
public sealed class LintingService(
    IOptions<LinterOptions> options,
    ILintingTargetResolver resolver,
    IProjectLoader loader,
    ILocalizationFileLinter localizationFileLinter,
    ISourceLinter sourcesLinter,
    IProjectLinter projectLinter,
    ILintingConfiguration lintingConfiguration,
    ILocaleFormats localeFormats,
    ILocaleBackends localeBackends,
    LocaliReleases releases) : ILintingService
{
    private static readonly IReadOnlySet<LintingCode> NoConfigIgnores = new HashSet<LintingCode>();

    private readonly LinterOptions _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    private readonly ILintingTargetResolver _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
    private readonly IProjectLoader _loader = loader ?? throw new ArgumentNullException(nameof(loader));
    private readonly ILocalizationFileLinter _linter = localizationFileLinter ?? throw new ArgumentNullException(nameof(localizationFileLinter));
    private readonly ISourceLinter _sources = sourcesLinter ?? throw new ArgumentNullException(nameof(sourcesLinter));
    private readonly IProjectLinter _projects = projectLinter ?? throw new ArgumentNullException(nameof(projectLinter));
    private readonly ILintingConfiguration _lintingConfiguration = lintingConfiguration ?? throw new ArgumentNullException(nameof(lintingConfiguration));
    private readonly ILocaleFormats _localeFormats = localeFormats ?? throw new ArgumentNullException(nameof(localeFormats));
    private readonly ILocaleBackends _localeBackends = localeBackends ?? throw new ArgumentNullException(nameof(localeBackends));
    private readonly ILocaleFormat _localeFormat = localeFormats.BuiltIn;
    private readonly LocaliReleases _releases = releases ?? throw new ArgumentNullException(nameof(releases));

    /// <inheritdoc />
    public async ValueTask<LintingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var found = _resolver.Resolve(_options.Path);

        // A project compiles whole because binding needs it, but only the named files are reported on.
        var wanted = found.SourceFiles.Select(Path.GetFullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var linted = await LoadAndLintSourcesAsync(found, wanted, cancellationToken).ConfigureAwait(false);

        var diagnostics = new ConcurrentBag<LintingDiagnostic>();

        // Each project reads its files through the formats its build gives, which only its loaded build shows.
        var resolved = linted
            .GroupBy(entry => Path.GetFullPath(entry.Project.Path), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => (group.First().Project, Formats: _localeFormats.Resolve(group.First().Project)), StringComparer.OrdinalIgnoreCase);

        // A format beside the tool's reads files of its own extension, which the path is read again for, the projects loaded staying the
        // ones the run loads; a format the run doesn't load still says which files are certainly its project's.
        string[] otherExtensions =
        [
            .. resolved.Values
                .SelectMany(entry => entry.Formats.Extensions ?? [])
                .Where(extension => !extension.Equals(_localeFormat.RuntimeFormat.Extension, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
        if (otherExtensions.Length > 0)
        {
            found = _resolver.Resolve(_options.Path, otherExtensions) with { Projects = found.Projects, SourceFiles = found.SourceFiles };
        }

        // A format the tool doesn't carry is loaded where a file needs it: one of the project's own, or one a project of the run it references
        // hands it, which it reads through its formats.
        var ownFiles = found.ProjectsByFile
            .Select(pair => (File: pair.Key, Project: Path.GetFullPath(pair.Value)))
            .Concat(linted.SelectMany(entry => (entry.Project.EmbeddedResourceNames?.Keys ?? []).Where(Path.IsPathFullyQualified).Select(file => (File: file, Project: Path.GetFullPath(entry.Project.Path)))))
            .ToLookup(pair => pair.Project, pair => pair.File, StringComparer.OrdinalIgnoreCase);
        var reach = ProjectReadings.ReachOf([.. linted.Select(entry => entry.Project)]);
        var delivery = new LocaleFileDelivery(resolved.ToDictionary(pair => pair.Key, pair => pair.Value.Formats, StringComparer.OrdinalIgnoreCase), linted.Select(entry => entry.Project));

        bool IsNeeded(LoadedProject project, string extension)
        {
            return reach[Path.GetFullPath(project.Path)].SelectMany(path => ownFiles[path].Where(file => delivery.Delivers(path, file) == true)).Any(file => Path.GetFileName(file).EndsWith(extension, StringComparison.OrdinalIgnoreCase));
        }

        var formats = resolved.ToDictionary(pair => pair.Key, pair => _localeBackends.Load(pair.Value.Project, pair.Value.Formats, extension => IsNeeded(pair.Value.Project, extension)), StringComparer.OrdinalIgnoreCase);

        // A solution or a project is read as the projects the run loaded, so a folder beside them that none of them owns goes unread.
        var target = found.IsBoundToProjects ? found.Within(ProjectPaths(linted), BuiltFiles(linted)) : found;

        foreach (var diagnostic in formats.Values.SelectMany(projectFormats => projectFormats.Diagnostics))
        {
            diagnostics.Add(diagnostic);
        }

        // A project reads the files beneath its folder and each file it embeds from elsewhere.
        var embedders = linted
            .SelectMany(entry => (entry.Project.EmbeddedResourceNames?.Keys ?? [])
                .Where(Path.IsPathFullyQualified)
                .Select(file => (File: Path.GetFullPath(file), Project: Path.GetFullPath(entry.Project.Path))))
            .ToLookup(pair => pair.File, pair => pair.Project, StringComparer.OrdinalIgnoreCase);

        // A project is read as each application of the run referencing it reads it, and on its own where none does.
        var readings = ProjectReadings.Of([.. linted.Select(entry => entry.Project)], formats);

        // A file is read in each reading of a project owning it whose build hands it to that reading, through the format its extension names
        // where the reading knows its formats and reads that one, and not at all otherwise; the runtime's config file, and a file of the
        // tool's extension no loaded project owns, are read once through the tool's.
        (IReadOnlyList<ProjectReading> Readings, IReadOnlyList<ILocaleFormat?> Formats) ReadingsOf(string file)
        {
            if (IsLocaleConfig(file))
            {
                return ([], [_localeFormat]);
            }

            var fullPath = Path.GetFullPath(file);
            string[] owners = [.. (found.ProjectsByFile.TryGetValue(fullPath, out var owner) ? embedders[fullPath].Append(owner) : embedders[fullPath]).Select(Path.GetFullPath)];
            string[] deliverers = [.. owners.Where(path => delivery.Delivers(path, file) == true)];
            if (owners.Length > 0 && deliverers.Length == 0)
            {
                return ([], [null]);
            }

            var fileReadings = readings.OfFile(deliverers);

            if (fileReadings.Count == 0)
            {
                return ([], [file.EndsWith(_localeFormat.RuntimeFormat.Extension, StringComparison.OrdinalIgnoreCase) ? _localeFormat : null]);
            }

            return (fileReadings, [.. fileReadings.Select(reading => reading.Formats.IsKnown ? reading.Formats.FormatOf(file)?.Format : null)]);
        }

        // Each file is read independently, so they overlap rather than queueing behind one another.
        await Parallel.ForEachAsync(
            target.LocalizationFiles,
            cancellationToken,
            async (file, token) =>
            {
                var (fileReadings, fileFormats) = ReadingsOf(file);
                var findings = new List<IReadOnlyList<LintingDiagnostic>>();
                foreach (var format in fileFormats)
                {
                    findings.Add(format is null ? [] : await _linter.LintAsync(file, format, token).ConfigureAwait(false));
                }

                foreach (var diagnostic in ProjectReadings.Merge(fileReadings, findings))
                {
                    diagnostics.Add(diagnostic);
                }
            }).ConfigureAwait(false);

        // A project on another version of the runtime, or one whose version cannot be read, may define what Locali's runtime does not.
        RuntimeCompatibility[] compatibility =
        [
            .. linted
                .Select(entry => RuntimeCompatibility.Of(entry.Project))
                .OfType<RuntimeCompatibility>()
                .Select(entry => entry is { Analysis: RuntimeAnalysis.Partial, Versions: { Count: > 0 } versions } ? entry with { LocaliRelease = _releases.FindTargeting(versions) } : entry)
                .OrderBy(entry => entry.Project, StringComparer.Ordinal),
        ];
        var partial = compatibility
            .Where(entry => entry.Analysis == RuntimeAnalysis.Partial)
            .ToDictionary(entry => Path.GetFullPath(entry.Project), entry => entry.Project, StringComparer.OrdinalIgnoreCase);

        // A locale file is read by each project owning it, and any other file by the nearest project above it.
        var readers = target.LocalizationFilesByProject
            .SelectMany(pair => pair.Value.Select(file => (File: Path.GetFullPath(file), Project: pair.Key)))
            .GroupBy(pair => pair.File, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<string>)[.. group.Select(pair => pair.Project)], StringComparer.OrdinalIgnoreCase);

        IReadOnlyList<string> ReadersOf(string path)
        {
            var fullPath = Path.GetFullPath(path);

            return readers.TryGetValue(fullPath, out var projects) ? projects
                : found.ProjectsByFile.TryGetValue(fullPath, out var project) ? [project]
                : [];
        }

        var holding = diagnostics.Where(diagnostic => diagnostic.IsUnrecognized).SelectMany(diagnostic => ReadersOf(diagnostic.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var (projectDiagnostics, coverage, formatReports) = LintProjects(target, wanted, linted, formats, delivery, readings, partial.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase), holding, ReadersOf, cancellationToken);

        // The linting configuration is asked about every file beneath the path, even one with nothing to report or one the run
        // leaves unread, such as another solution's in the same folder, so a glob matching only those is not mistaken for one
        // matching nothing at all.
        var configIgnores = found.LocalizationFiles
            .Concat(found.SourceFiles)
            .ToDictionary(Path.GetFullPath, _lintingConfiguration.GetIgnoredCodes, StringComparer.OrdinalIgnoreCase);

        // The localeSources lines are asked about each locale file of a project the run leaves unloaded too, such as another
        // solution's in the same folder, so a line governing only those is not mistaken for one governing nothing.
        foreach (var file in found.LocalizationFiles.Select(Path.GetFullPath).Except(target.LocalizationFiles.Select(Path.GetFullPath), StringComparer.OrdinalIgnoreCase))
        {
            if (found.ProjectsByFile.TryGetValue(file, out var project)
                && LocalizationFileName.ReadInProject(file, project, ExtensionOf(file, [_localeFormat.RuntimeFormat.Extension, .. otherExtensions]), RuntimeConfigFile.ReadLocalesDir(project)) is not null)
            {
                _ = _lintingConfiguration.GetLocaleSources(file);
            }
        }

        foreach (var diagnostic in _lintingConfiguration.GetDiagnostics())
        {
            diagnostics.Add(diagnostic);
        }

        // The run reads one configuration, so another beneath the path it was given applies to nothing and is told so.
        foreach (var file in target.ConfigurationFiles)
        {
            if (!Path.GetFullPath(file).Equals(_lintingConfiguration.FilePath, StringComparison.OrdinalIgnoreCase))
            {
                diagnostics.Add(new LintingDiagnostic(
                    file,
                    1,
                    1,
                    LintingCodes.UnreadConfiguration.DefaultSeverity,
                    LintingCodes.UnreadConfiguration,
                    _lintingConfiguration.FilePath is { } read
                        ? $"The run reads '{read}' and no other {LintingConfiguration.FileName}, so nothing in this file applies."
                        : $"The run reads the {LintingConfiguration.FileName} nearest above the path it was given, and none sits there, so nothing in this file applies."));
            }
        }

        // A file a loaded backend throws reading is reported once, where inspecting it didn't throw as well.
        var unusableFiles = diagnostics.Where(diagnostic => diagnostic.Code == LintingCodes.UnusableLocaleFormat).Select(diagnostic => diagnostic.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var backend in formats.Values.SelectMany(projectFormats => projectFormats.Readable).Select(format => format.RuntimeFormat).OfType<LocaleBackendFormat>().Distinct())
        {
            foreach (var (file, (problem, _)) in backend.ReadFailures)
            {
                if (unusableFiles.Add(file) && backend.Diagnose(file, problem) is { } diagnostic)
                {
                    diagnostics.Add(diagnostic);
                }
            }
        }

        (LintingDiagnostic Diagnostic, string? Project)[] all = [.. diagnostics.Select(Unowned), .. projectDiagnostics];

        bool IsIgnored(LintingDiagnostic diagnostic)
        {
            return configIgnores.GetValueOrDefault(Path.GetFullPath(diagnostic.Path), NoConfigIgnores).Contains(diagnostic.Code);
        }

        bool IsLeftOut(LintingDiagnostic diagnostic)
        {
            return IsIgnored(diagnostic) || diagnostic.Severity < _options.MinimumSeverity;
        }

        // What the linting configuration leaves out never reaches the result, whatever the severity. A finding resting on what Locali's
        // runtime does not define is inconclusive where every project reading it may define it, and one saying something is missing that an
        // unread file may supply is inconclusive in the project it was found for; each is listed under its projects rather than reported.
        var reported = new List<LintingDiagnostic>();
        var inconclusiveFindings = new List<InconclusiveFinding>();
        foreach (var (diagnostic, project) in all.Where(entry => !IsLeftOut(entry.Diagnostic)))
        {
            IReadOnlyList<string> owners = project is { } owner ? [owner] : ReadersOf(diagnostic.Path);
            if (diagnostic.IsUnrecognized && owners.Count > 0 && owners.All(partial.ContainsKey))
            {
                inconclusiveFindings.AddRange(owners.Select(reader => new InconclusiveFinding(partial[reader], diagnostic)));
            }
            else if (diagnostic.RestsOnUnreadFiles && owners.Count > 0)
            {
                inconclusiveFindings.AddRange(owners.Select(reader => new InconclusiveFinding(reader, diagnostic) { Reason = InconclusiveReason.UnreadFiles }));
            }
            else
            {
                reported.Add(diagnostic);
            }
        }

        // What was left out is still counted per rule, whether the severity or the linting configuration is why.
        var leftOut = all.Select(entry => entry.Diagnostic).Where(IsLeftOut).ToArray();

        SuppressedRule[] suppressed =
        [
            .. leftOut
                .GroupBy(diagnostic => diagnostic.Code)
                .Select(rule => new SuppressedRule(rule.Key, rule.Count()))
                .OrderBy(rule => rule.Code.Id, StringComparer.Ordinal),
        ];

        LintingDiagnostic[] ordered =
        [
            .. reported
                .OrderBy(diagnostic => diagnostic.Path, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Line)
                .ThenBy(diagnostic => diagnostic.Column),
        ];

        return new LintingResult(ordered, target.FileCount, suppressed, leftOut.Count(IsIgnored))
        {
            Coverage = coverage,
            ReferencesReadFromBuiltAssembly = ReferencedProjects(linted, project => project.ReferencesReadFromBuiltAssembly),
            ReferencesCompiledFromSource = ReferencedProjects(linted, project => project.ReferencesCompiledFromSource),
            ProjectsWithUnreadCode =
            [
                .. linted
                    .Where(entry => entry.Project.Compilation is null)
                    .Select(entry => Path.GetFullPath(entry.Project.Path))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Order(StringComparer.Ordinal),
            ],
            LoadingBuildErrors =
            [
                .. linted
                    .Where(entry => entry.Project.IsRestored)
                    .Select(entry => entry.Project.BuildError is { } error ? new LoadingBuildError(Path.GetFullPath(entry.Project.Path), error) : null)
                    .OfType<LoadingBuildError>()
                    .DistinctBy(error => error.Project, StringComparer.OrdinalIgnoreCase)
                    .OrderBy(error => error.Project, StringComparer.Ordinal),
            ],
            RuntimeCompatibility = compatibility,
            Formats = [.. formatReports.OrderBy(report => report.Project, StringComparer.Ordinal).ThenBy(report => string.Join('|', report.Applications), StringComparer.Ordinal)],
            Obsolete = _lintingConfiguration.GetObsoleteNotices(),
            Inconclusive =
            [
                .. inconclusiveFindings
                    .OrderBy(finding => finding.Project, StringComparer.Ordinal)
                    .ThenBy(finding => finding.Diagnostic.Path, StringComparer.Ordinal)
                    .ThenBy(finding => finding.Diagnostic.Line)
                    .ThenBy(finding => finding.Diagnostic.Column),
            ],
        };
    }

    private static (LintingDiagnostic Diagnostic, string? Project) Unowned(LintingDiagnostic diagnostic)
        => (diagnostic, null);

    private static bool IsLocaleConfig(string file)
        => Path.GetFileName(file).Equals(LocaleConfig.FileName, StringComparison.OrdinalIgnoreCase);

    // The extensions a project's locale files may have: the ones its formats read, or, where the run can't tell its formats, that of each
    // file it embeds.
    private static IReadOnlyList<string> ExtensionsOf(ProjectFormats formats, LoadedProject project)
        => formats.Extensions ?? EmbeddedExtensions(project);

    // The longest of the extensions a file's name ends with, the one its name is read by, or its own where none is given.
    private static string ExtensionOf(string file, IReadOnlyList<string>? extensions)
        => extensions?.Where(extension => Path.GetFileName(file).EndsWith(extension, StringComparison.OrdinalIgnoreCase)).MaxBy(extension => extension.Length)
            ?? Path.GetExtension(file);

    // The extension of each file a project embeds.
    private static IReadOnlyList<string> EmbeddedExtensions(LoadedProject project)
        => [.. (project.EmbeddedResourceNames?.Values ?? []).Select(Path.GetExtension).OfType<string>().Where(extension => extension.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];

    // Asks the localeSources lines about each file that may be one of a project's locale files in a reading without certainly being one, as
    // one the reading's formats may read or one its build may hand the reading, where the locale sources rule would ask: at the file, or,
    // in a pack, where it stands in each project its name may localize.
    private void AskLocaleSources(LoadedProject project, ProjectFormats formats, LocaleFileDelivery delivery, IReadOnlyList<string> files, LoadedProjects projects)
    {
        string[] uncertain =
        [
            .. files
                .Select(Path.GetFullPath)
                .Where(file => !IsLocaleConfig(file) && formats.MayBeLocaleFile(file) && delivery.Delivers(project.Path, file) != false && !(formats.IsLocaleFile(file) && delivery.Delivers(project.Path, file) == true)),
        ];
        if (uncertain.Length == 0)
        {
            return;
        }

        var localesDir = project.IsLocalePack ? LocaleConfig.DefaultLocalesDir : RuntimeConfigFile.ReadLocalesDir(project.Path);
        var standIns = LocalePackFiles.FilesNaming(project, ExtensionsOf(formats, project), projects)
            .ToLookup(named => named.Path, named => LocalePackFiles.StandIn(project, named.Project, named.AssemblyName, named.Path), StringComparer.OrdinalIgnoreCase);

        foreach (var file in uncertain)
        {
            if (LocalizationFileName.ReadInProject(file, project.Path, ExtensionOf(file, formats.Extensions), localesDir) is null)
            {
                continue;
            }

            IEnumerable<string> places = standIns.Contains(file) ? standIns[file] : [file];
            foreach (var place in places)
            {
                _ = _lintingConfiguration.GetLocaleSources(place);
            }
        }
    }

    // A pack with its files' names and the projects they localize, and none of their entries.
    private static LocalePack WithoutEntries(LocalePack pack)
        => new(pack.Project, [.. pack.Assemblies.Select(assembly => assembly with { Files = [] })], pack.FileNames, pack.IsEveryAssemblyKnown);

    private static string[] ReferencedProjects(List<(LoadedProject Project, SourceLintResult Sources)> linted, Func<LoadedProject, IReadOnlyList<string>> referencesOf)
        => [.. linted.SelectMany(entry => referencesOf(entry.Project)).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal)];

    // Each project's callsites are linted as soon as it is loaded, while the loader builds the next one.
    private async ValueTask<List<(LoadedProject Project, SourceLintResult Sources)>> LoadAndLintSourcesAsync(LintingTarget target, HashSet<string> wanted, CancellationToken cancellationToken)
    {
        var linted = new List<(LoadedProject Project, SourceLintResult Sources)>();
        if (target.Projects.Count == 0)
        {
            return linted;
        }

        await foreach (var project in _loader.LoadAsync(target.Projects, cancellationToken).ConfigureAwait(false))
        {
            linted.Add((project, _sources.Lint(project, wanted, cancellationToken)));
        }

        return linted;
    }

    private static HashSet<string> ProjectPaths(List<(LoadedProject Project, SourceLintResult Sources)> linted)
        => linted.Select(entry => Path.GetFullPath(entry.Project.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);

    // A project may compile or embed a file from outside its own folder, which is as much the run's as one beneath it.
    private static HashSet<string> BuiltFiles(List<(LoadedProject Project, SourceLintResult Sources)> linted)
        => linted
            .SelectMany(entry => (entry.Project.Compilation?.SyntaxTrees.Select(tree => tree.FilePath) ?? [])
                .Concat(entry.Project.EmbeddedResourceNames?.Keys ?? []))
            .Where(Path.IsPathFullyQualified)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // Each finding comes with the project it was found for, where it is one project's rather than its file's.
    private (IReadOnlyList<(LintingDiagnostic Diagnostic, string? Project)> Diagnostics, LookupCoverage Coverage, IReadOnlyList<FormatReport> Formats) LintProjects(
        LintingTarget target,
        HashSet<string> wanted,
        List<(LoadedProject Project, SourceLintResult Sources)> linted,
        IReadOnlyDictionary<string, ProjectFormats> formats,
        LocaleFileDelivery delivery,
        ProjectReadings readings,
        HashSet<string> partial,
        HashSet<string> holding,
        Func<string, IReadOnlyList<string>> readersOf,
        CancellationToken cancellationToken)
    {
        if (target.Projects.Count == 0)
        {
            return ([], LookupCoverage.None, []);
        }

        var diagnostics = new List<(LintingDiagnostic Diagnostic, string? Project)>();

        // The project rules wait for every project, since a locale pack's folders are resolved against the whole run and read for the projects they name.
        var projects = new LoadedProjects([.. linted.Select(entry => entry.Project)], target.IsSolution);
        var builtAssemblies = BuiltAssemblies.ResolveAll(projects);
        var reach = ProjectReadings.ReachOf(projects.All);

        // A file that may be one of its project's locale files, where the run can't tell the format reading it, is asked about as the locale
        // sources rule asks about a locale file, so a localeSources line governing only such files is not mistaken for one governing nothing.
        foreach (var project in projects.All)
        {
            foreach (var reading in readings.Of(project.Path))
            {
                AskLocaleSources(project, reading.Formats, delivery, target.LocalizationFilesOf(project.Path), projects);
            }
        }

        // A lookup's locale is followed across the projects of the run, so its types wait for every project as well, with the hints
        // each project carries and those of each package the run's projects restored, found where they restored it.
        var hints = _lintingConfiguration.ReadHints(Libraries(projects.All));
        var flow = new LocaleFlow(projects.All, hints.LocaleMembers, hints.LocaleKeys);

        // A call to a method a hint states looks a parameter up as a key, which no project of the run builds, is a lookup of its key.
        if (!flow.KeyedMethods.IsEmpty)
        {
            for (var index = 0; index < linted.Count; index++)
            {
                var (project, sources) = linted[index];
                var keyed = _sources.LintKeyed(project, wanted, flow.KeyedMethods, cancellationToken);
                linted[index] = (project, new SourceLintResult([.. sources.Diagnostics, .. keyed.Diagnostics], [.. sources.Callsites, .. keyed.Callsites])
                {
                    ForwardedKeys = [.. sources.ForwardedKeys, .. keyed.ForwardedKeys],
                    UnreadKeys = [.. sources.UnreadKeys, .. keyed.UnreadKeys],
                    UncompiledLookups = [.. sources.UncompiledLookups, .. keyed.UncompiledLookups],
                    UnreadStringLocalizerKeys = [.. sources.UnreadStringLocalizerKeys, .. keyed.UnreadStringLocalizerKeys],
                });
            }
        }

        // A key passed through a parameter is checked at each call writing it, in the project holding the call, and is counted unchecked
        // where a call writes it otherwise.
        var forwarded = flow.Forward([.. linted.SelectMany(entry => entry.Sources.ForwardedKeys.Select(key => (entry.Project, key)))]);
        IReadOnlyList<LocalizerLookup> Forwarded(LoadedProject project)
        {
            return [.. forwarded.ByProject.GetValueOrDefault(project.Path, []).Where(site => wanted.Contains(site.Key.Location.Path))];
        }

        var forwardedDiagnostics = _sources.Lint([.. linted.SelectMany(entry => Forwarded(entry.Project))]);
        diagnostics.AddRange(forwardedDiagnostics.Select(Unowned));

        // A project rule reads the project's files and lookups together, so in a project on another version, a construct Locali's
        // runtime does not define anywhere among them leaves what the rule finds resting on it.
        holding.UnionWith(forwardedDiagnostics.Where(diagnostic => diagnostic.IsUnrecognized).SelectMany(diagnostic => readersOf(diagnostic.Path)));
        holding.UnionWith(linted.Where(entry => entry.Sources.Diagnostics.Any(diagnostic => diagnostic.IsUnrecognized)).Select(entry => Path.GetFullPath(entry.Project.Path)));

        var checkedProjects = new List<(LoadedProject Project, string Path, IReadOnlyList<LocalizerLookup> Callsites)>();
        foreach (var (project, sources) in linted)
        {
            var projectPath = Path.GetFullPath(project.Path);
            checkedProjects.Add((project, projectPath, [.. flow.Resolve(project, sources.Callsites), .. Forwarded(project)]));
            diagnostics.AddRange(sources.Diagnostics.Select(diagnostic => (diagnostic, (string?)projectPath)));
        }

        // Each project is checked in each of its readings, through formats the run reads every project its readers reach through, and its
        // lookups count as checked against the entries every reading read for them.
        var readingsFound = checkedProjects.Select(_ => new List<ProjectReading>()).ToArray();
        var findings = checkedProjects.Select(_ => new List<IReadOnlyList<LintingDiagnostic>>()).ToArray();
        var checkedAgainst = checkedProjects.Select(_ => new List<RunLocalizations>()).ToArray();
        var formatReports = new List<FormatReport>();
        foreach (var reading in readings.Formats.OrderBy(reading => reading.Formats.Readable.Count == 0))
        {
            var (packs, localizations, packFilesOutOfReach) = Read(reading, readings, delivery, target, projects, builtAssemblies);
            var readingReports = new List<FormatReport>();
            for (var index = 0; index < checkedProjects.Count; index++)
            {
                var (project, projectPath, callsites) = checkedProjects[index];
                if (!reading.Projects.TryGetValue(projectPath, out var applications))
                {
                    continue;
                }

                var restsOnUnrecognized = partial.Contains(projectPath) && holding.Contains(projectPath);
                readingsFound[index].Add(new ProjectReading(reading.Formats, applications) { UnrecordedPacks = reading.UnrecordedPacks });
                readingReports.AddRange(ReportFormats(reading.Formats, delivery, project, applications, target, projects, packFilesOutOfReach));
                findings[index].Add(_projects.Lint(project, LocaleFilesOf(target, reading.Formats, delivery, project.Path), callsites, packs, localizations, restsOnUnrecognized, formats.GetValueOrDefault(projectPath), target.LocalizationFilesOf(project.Path), projects.All));
                checkedAgainst[index].Add(localizations);
            }

            // A format the run can't use is a notice only where the reading leaves a file unread for it, of the project or of one it reaches.
            formatReports.AddRange(readingReports.Select(report => report.IsNotice && !readingReports.Exists(other => other.Extension == report.Extension && other.UnreadFiles.Count > 0 && reach[report.Project].Contains(other.Project)) ? report with { IsNotice = false } : report));
        }

        for (var index = 0; index < checkedProjects.Count; index++)
        {
            var projectPath = checkedProjects[index].Path;
            diagnostics.AddRange(ProjectReadings.Merge(readingsFound[index], findings[index]).Select(diagnostic => (diagnostic, (string?)projectPath)));
        }

        diagnostics.AddRange(hints.Diagnostics.Select(Unowned));
        diagnostics.AddRange(flow.GetDiagnostics().Select(Unowned));

        // A lookup through Microsoft's localizer counts where an application running it may have Forma's adapter answer it, and is
        // unchecked for that alone where the run can't tell whether one does.
        (bool? Answers, string? Unknown)[] answers =
        [
            .. linted.Select(entry => entry.Sources.Callsites.Any(lookup => lookup.UsesStringLocalizer) || entry.Sources.UnreadStringLocalizerKeys.Count > 0 || entry.Sources.UncompiledLookups.Any(lookup => lookup.UsesStringLocalizer)
                ? (flow.AdapterAnswersStringLocalizer(entry.Project), flow.AdapterAnswerUnknown(entry.Project))
                : (false, null)),
        ];
        var coverage = LookupCoverages.Of(
            [.. checkedProjects.SelectMany((entry, index) => entry.Callsites.Select(lookup => (lookup, (IReadOnlyList<RunLocalizations>)checkedAgainst[index], entry.Project.Compilation?.AssemblyName)))],
            [.. linted.SelectMany((entry, index) => answers[index].Answers == true ? [.. entry.Sources.UnreadKeys, .. entry.Sources.UnreadStringLocalizerKeys] : entry.Sources.UnreadKeys)],
            [.. forwarded.Unforwarded.Where(key => wanted.Contains(key.Key.Path))],
            [.. linted.SelectMany((entry, index) => entry.Sources.UncompiledLookups.Where(lookup => !lookup.UsesStringLocalizer || answers[index].Answers != false))],
            [.. linted.SelectMany((entry, index) => answers[index].Unknown is { } why
                ? entry.Sources.Callsites.Where(lookup => lookup.UsesStringLocalizer).Select(lookup => lookup.Key.Location).Concat(entry.Sources.UnreadStringLocalizerKeys).Select(key => (key, why))
                : [])]);

        return (diagnostics, coverage, formatReports);
    }

    // How the run read a project's locale files in one of its readings, one report for each of the reading's formats, or one where the run
    // can't tell them: every file of a format the run reads read but those it failed on and those the run can't tell the project's build
    // hands the reading, every file of another format unread, and each file of a pack the reading doesn't reach that names the project's
    // assembly unread, in the report of the format that would read it.
    private static IEnumerable<FormatReport> ReportFormats(
        ProjectFormats reading,
        LocaleFileDelivery delivery,
        LoadedProject project,
        IReadOnlyList<string> applications,
        LintingTarget target,
        LoadedProjects projects,
        IReadOnlyList<(UnreadLocaleFile File, string Pack, bool IsUnrecorded)> packFilesOutOfReach)
    {
        var projectPath = Path.GetFullPath(project.Path);
        var isOwn = applications.Count == 0 || applications.Contains(projectPath, StringComparer.OrdinalIgnoreCase);
        var reader = isOwn ? project : projects.All.FirstOrDefault(candidate => Path.GetFullPath(candidate.Path).Equals(applications[0], StringComparison.OrdinalIgnoreCase)) ?? project;
        var assemblyName = project.AssemblyName;
        UnreadFile[] packFiles = [.. packFilesOutOfReach
            .Where(named => named.File.AssemblyName == assemblyName)
            .Select(named => new UnreadFile(
                named.File.Path,
                named.IsUnrecorded
                    ? $"'{Path.GetFileName(reader.Path)}' reaches its pack, '{named.Pack}', which its build doesn't record, so its runtime never reads it"
                    : $"'{Path.GetFileName(reader.Path)}' doesn't reference its pack, '{named.Pack}', which may keep entries for '{assemblyName}'"))];
        string[] files = [.. MayBeLocaleFilesOf(target, reading, delivery, project.Path).Select(Path.GetFullPath)];
        var undelivered = files.Where(file => delivery.Delivers(projectPath, file) is null).ToHashSet(StringComparer.OrdinalIgnoreCase);

        string UnreadReason(string problem)
        {
            return isOwn ? problem : $"'{Path.GetFileName(reader.Path)}' reads it, and {problem}";
        }

        if (!reading.IsKnown)
        {
            var problem = reading.Problem ?? "the run can't tell the formats its project reads them through";

            yield return new FormatReport(projectPath, applications, null, null, null, null, false, ProjectFormatStatus.Unseen, problem, [], [.. files.Select(file => new UnreadFile(file, UnreadReason(problem))), .. packFiles])
            {
                IsNotice = isOwn && project.IsRestored,
            };

            yield break;
        }

        foreach (var format in reading.Formats)
        {
            string[] formatFiles = [.. files.Where(file => reading.FormatOf(file) == format)];
            UnreadFile[] formatPackFiles = [.. packFiles.Where(file => reading.FormatOf(file.Path) == format)];
            var readFailures = (format.Format?.RuntimeFormat as LocaleBackendFormat)?.ReadFailures ?? new Dictionary<string, (string Problem, string CultureName)>();
            var problem = format.Problem ?? (format.Status == ProjectFormatStatus.NotCarried
                ? $"the run loads '{format.Identity}' only for a file that needs it, and no file the reading reaches does"
                : $"the run can't read '{format.Identity}', the format reading them");

            yield return new FormatReport(
                projectPath,
                applications,
                format.Identity,
                format.Extension,
                ResolvedVersionOf(reader, format.Identity),
                format.Format?.RuntimeFormat is { } runtimeFormat ? VersionOf((runtimeFormat as LocaleBackendFormat)?.BackendType.Assembly ?? runtimeFormat.GetType().Assembly) : null,
                format.IsBuiltIn,
                format.Status,
                format.Format is null ? problem : null,
                format.Format is null ? [] : [.. formatFiles.Where(file => !readFailures.ContainsKey(file) && !undelivered.Contains(file))],
                format.Format is null
                    ? [.. formatFiles.Select(file => new UnreadFile(file, UnreadReason(undelivered.Contains(file) ? delivery.ProblemOf(projectPath, file) : problem))), .. formatPackFiles]
                    :
                    [
                        .. formatFiles.Where(undelivered.Contains).Select(file => new UnreadFile(file, UnreadReason(delivery.ProblemOf(projectPath, file)))),
                        .. formatFiles.Where(file => readFailures.ContainsKey(file) && !undelivered.Contains(file)).Select(file => new UnreadFile(file, $"'{format.Identity}', the format reading it, fails: {readFailures[file].Problem}")),
                        .. formatPackFiles,
                    ])
            {
                IsNotice = format.Format is null && format.Diagnostics.Count == 0 && isOwn && project.IsRestored,
            };
        }

        // A file of a pack the reading doesn't reach that no format of the reading reads, as where its applications record none, is
        // still unread, since code may give them a format that reads it, so a report of no format lists it.
        UnreadFile[] unformattedPackFiles = [.. packFiles.Where(file => reading.FormatOf(file.Path) is null)];
        if (unformattedPackFiles.Length > 0)
        {
            yield return new FormatReport(projectPath, applications, null, null, null, null, false, ProjectFormatStatus.Unavailable, "no format the reading's applications record reads them", [], unformattedPackFiles);
        }
    }

    // The version of the assembly a project's compilation references under the name, as its informational version gives it.
    private static string? ResolvedVersionOf(LoadedProject project, LocaleFormatIdentity identity)
        => (project.Compilation ?? project.ReferenceCompilation)?.SourceModule.ReferencedAssemblySymbols.FirstOrDefault(assembly => assembly.Name.Equals(identity.AssemblyName, StringComparison.Ordinal)) is { } referenced
            ? referenced.GetAttributes().FirstOrDefault(attribute => attribute.AttributeClass?.ToDisplayString() == typeof(AssemblyInformationalVersionAttribute).FullName) is { ConstructorArguments: [{ Value: string informational }] }
                ? informational.Split('+')[0]
                : referenced.Identity.Version.ToString()
            : null;

    // The version of an assembly the run loaded, as its informational version gives it.
    private static string? VersionOf(Assembly assembly)
        => assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? assembly.GetName().Version?.ToString();

    // A project's locale files in a reading are those certainly its to the reading's formats that its own build certainly hands the reading,
    // whether or not the run reads those formats, since a rule over their names holds whatever the format; the runtime's config file is the
    // project's whatever the format.
    private static IReadOnlyList<string> LocaleFilesOf(LintingTarget target, ProjectFormats reading, LocaleFileDelivery delivery, string projectPath)
        => [.. target.LocalizationFilesOf(projectPath).Where(file => IsLocaleConfig(file) || (reading.IsLocaleFile(file) && delivery.Delivers(projectPath, file) == true))];

    // The files that may be a project's locale files in a reading: those the reading's formats may read that its own build may hand it.
    private static IEnumerable<string> MayBeLocaleFilesOf(LintingTarget target, ProjectFormats reading, LocaleFileDelivery delivery, string projectPath)
        => target.LocalizationFilesOf(projectPath).Where(file => !IsLocaleConfig(file) && reading.MayBeLocaleFile(file) && delivery.Delivers(projectPath, file) != false);

    // The locale packs and localizations of a reading, every project it reaches read through its formats.
    private (LocalePack[] Packs, RunLocalizations Localizations, IReadOnlyList<(UnreadLocaleFile File, string Pack, bool IsUnrecorded)> PackFilesOutOfReach) Read(
        FormatReading reading,
        ProjectReadings readings,
        LocaleFileDelivery delivery,
        LintingTarget target,
        LoadedProjects projects,
        IReadOnlyList<BuiltAssembly> builtAssemblies)
    {
        // A pack the reading doesn't reach is read as its own readings read it.
        ProjectFormats FormatsOf(string projectPath)
        {
            return reading.Reach.Contains(Path.GetFullPath(projectPath)) ? reading.Formats : readings.Of(projectPath) is [var own, ..] ? own.Formats : reading.Formats;
        }

        // A project whose formats the run can't tell has the names of its files read through the tool's.
        IReadOnlyList<ILocaleFileFormat> RuntimeFormatsOf(LoadedProject project)
        {
            var projectFormats = FormatsOf(project.Path);

            return projectFormats.IsKnown ? [.. projectFormats.Readable.Select(format => format.RuntimeFormat)] : [_localeFormat.RuntimeFormat];
        }

        IReadOnlyList<string> FilesOf(string projectPath)
        {
            return LocaleFilesOf(target, FormatsOf(projectPath), delivery, projectPath);
        }

        var resolvedPacks = LocalePackFiles.ResolveAll(RuntimeFormatsOf, projects, FilesOf);

        // A file a backend of the reading throws reading may hold any entry, as a file of a format the run doesn't read may.
        LocaleBackendFormat[] backends = [.. reading.Formats.Readable.Select(format => format.RuntimeFormat).OfType<LocaleBackendFormat>()];
        string[] unreadExtensions = [.. reading.Formats.Formats.Where(format => format.Format is null).Select(format => format.Extension)];

        (string Problem, string CultureName)? ReadFailureOf(string file)
        {
            return backends.Select(backend => backend.ReadFailures.TryGetValue(file, out var failure) ? failure : ((string Problem, string CultureName)?)null).FirstOrDefault(failure => failure is not null);
        }

        // A reading whose formats the run can't tell, or that reads through none of the formats it loaded, reads none of the files of the
        // projects it reaches, and no reading reads the files of a project whose own build can't say its formats. A pack the reading doesn't reach is read in other readings alone, so its embedded files are unread here, each
        // for the project it names, any of them where the reading doesn't reach it. Each name still answers to the rules over names.
        var readsNone = !reading.Formats.IsKnown || (reading.Formats.Readable.Count == 0 && reading.Formats.Formats.Any(format => format.Status != ProjectFormatStatus.NotCarried));
        HashSet<string> unread = [with(StringComparer.OrdinalIgnoreCase), .. reading.Reach.Where(path => readsNone || delivery.IsUnknown(path))];

        // A project lying beyond the folder or the one file the run reads, or one whose project file the run excludes and none of whose
        // files it walks, keeps its locale files from the run, whether the run loaded it or reads the assembly its build wrote, so the run
        // can't tell the entries of its types unless a project of the run builds the same assembly. One owning no file the run walks is
        // left out of the reading, so no rule reads its types' entries as empty, and a pack lying beyond the run is unread in it.
        var owning = target.ProjectsByFile.Values.Select(Path.GetFullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        bool IsBeyondRun(string projectPath)
        {
            var fullPath = Path.GetFullPath(projectPath);

            return !target.IsBeneathFolder(fullPath) || (_lintingConfiguration.IsExcluded(fullPath) && !owning.Contains(fullPath));
        }

        LocalePack[] unreadPacks =
        [
            .. resolvedPacks.Where(pack => unread.Contains(Path.GetFullPath(pack.Project.Path)) || !reading.Reach.Contains(Path.GetFullPath(pack.Project.Path)) || IsBeyondRun(pack.Project.Path)),
        ];
        LocalePack[] packs = [.. resolvedPacks.Select(pack => unreadPacks.Contains(pack) ? WithoutEntries(pack) : pack)];

        LoadedProject[] reaching = [.. projects.All.Where(project => reading.Reach.Contains(Path.GetFullPath(project.Path)))];
        var builtInRun = projects.All.Select(project => project.AssemblyName).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var readInRun = reaching.Where(project => !IsBeyondRun(project.Path)).Select(project => project.AssemblyName).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var unreadProjects = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var project in reaching.Where(project => project.AssemblyName is { Length: > 0 } name && !readInRun.Contains(name) && IsBeyondRun(project.Path)))
        {
            unreadProjects.TryAdd(project.AssemblyName!, Path.GetFullPath(project.Path));
        }

        foreach (var (assemblyName, referenced) in reaching.SelectMany(project => project.ReferencedProjects).Where(pair => !builtInRun.Contains(pair.Key) && IsBeyondRun(pair.Value)))
        {
            unreadProjects.TryAdd(assemblyName, referenced);
        }

        LoadedProject[] reached = [.. reaching.Where(project => !unread.Contains(Path.GetFullPath(project.Path)) && (owning.Contains(Path.GetFullPath(project.Path)) || !IsBeyondRun(project.Path)))];

        (UnreadLocaleFile File, LocalePack Pack)[] unreadPackFiles =
        [
            .. unreadPacks.SelectMany(pack => LocalePackFiles
                .FilesNaming(pack.Project, reading.Reach.Contains(Path.GetFullPath(pack.Project.Path)) ? ExtensionsOf(reading.Formats, pack.Project) : EmbeddedExtensions(pack.Project), projects)
                .Select(named => (new UnreadLocaleFile(Path.GetFullPath(named.Path), named.AssemblyName, CultureInfo.GetCultureInfo(named.Culture)), pack))),
        ];

        // A file a backend of the reading throws reading, a file of a format the run can't read, and a file the run can't tell its project's
        // build hands the reading, is unread as well, for its own project or for the project a pack's file names, and a backend has thrown on
        // each only once the reading has read them all. A file of a pack the reading's applications leave unrecorded answers nothing, since
        // their runtime never reads the pack.
        IReadOnlyList<UnreadLocaleFile> UnreadFiles()
        {
            var files = new List<UnreadLocaleFile>(unreadPackFiles.Where(named => !reading.UnrecordedPacks.Contains(Path.GetFullPath(named.Pack.Project.Path))).Select(named => named.File));
            foreach (var pack in resolvedPacks.Where(pack => !unreadPacks.Contains(pack)))
            {
                files.AddRange(pack.FileNames
                    .Where(pair => ReadFailureOf(Path.GetFullPath(pair.Key)) is not null && pair.Value.AssemblyName is not null)
                    .Select(pair => new UnreadLocaleFile(Path.GetFullPath(pair.Key), pair.Value.AssemblyName!, CultureInfo.GetCultureInfo(pair.Value.FileName.Culture))));
                files.AddRange(LocalePackFiles.FilesNaming(pack.Project, unreadExtensions, projects)
                    .Where(named => delivery.Delivers(pack.Project.Path, named.Path) != false)
                    .Select(named => new UnreadLocaleFile(Path.GetFullPath(named.Path), named.AssemblyName, CultureInfo.GetCultureInfo(named.Culture))));
            }

            foreach (var project in reached.Where(project => !project.IsLocalePack && project.AssemblyName is { Length: > 0 }))
            {
                var localesDir = RuntimeConfigFile.ReadLocalesDir(project.Path);
                foreach (var file in MayBeLocaleFilesOf(target, FormatsOf(project.Path), delivery, project.Path).Select(Path.GetFullPath))
                {
                    var culture = ReadFailureOf(file)?.CultureName
                        ?? (reading.Formats.FormatOf(file) is { } format && (format.Format is null || delivery.Delivers(project.Path, file) is null) ? LocalizationFileName.ReadInProject(file, project.Path, format.Extension, localesDir)?.Culture : null);
                    if (culture is not null)
                    {
                        files.Add(new UnreadLocaleFile(file, project.AssemblyName!, CultureInfo.GetCultureInfo(culture)));
                    }
                }
            }

            return files;
        }

        // A type's entries are read from its own assembly's project, so every project the reading reaches is resolved before any rule reads them.
        var localizations = RunLocalizations.Resolve(
            RuntimeFormatsOf,
            reached,
            FilesOf,
            packs,
            builtAssemblies,
            unreadExtensions,
            UnreadFiles,
            [.. projects.All.Where(project => unread.Contains(Path.GetFullPath(project.Path))).Select(project => project.AssemblyName).OfType<string>()],
            unreadProjects);

        // A pack out of the reading's reach is unread in it whatever its format, while one the reading reaches lists its own files.
        return (
            packs,
            localizations,
            [
                .. unreadPackFiles
                    .Where(named => !reading.Reach.Contains(Path.GetFullPath(named.Pack.Project.Path)))
                    .Select(named => (named.File, Path.GetFileName(named.Pack.Project.Path), reading.UnrecordedPacks.Contains(Path.GetFullPath(named.Pack.Project.Path)))),
            ]);
    }

    // Each project's folder and each restored package's root, once, with the assemblies the library there builds or ships.
    private static HintsFolder[] Libraries(IReadOnlyList<LoadedProject> projects)
    {
        var projectFolders = projects
            .GroupBy(project => Path.GetDirectoryName(Path.GetFullPath(project.Path))!, StringComparer.OrdinalIgnoreCase)
            .Select(folder => new HintsFolder(
                folder.Key,
                [.. folder.Select(project => project.AssemblyName ?? Path.GetFileNameWithoutExtension(project.Path)).Distinct(StringComparer.Ordinal)],
                IsPackage: false));
        var packageRoots = projects
            .SelectMany(project => project.Packages)
            .GroupBy(package => Path.GetFullPath(package.Root), StringComparer.OrdinalIgnoreCase)
            .Select(root => new HintsFolder(root.Key, [.. root.SelectMany(package => package.Assemblies).Distinct(StringComparer.Ordinal)], IsPackage: true));

        return [.. projectFolders, .. packageRoots];
    }
}
