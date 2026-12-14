namespace Forma.Locali.Linting;

using System.Collections.Concurrent;

using Forma.Locali.Cli;
using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Flow;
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
/// <param name="localeFormat">Reads a locale pack's files as the runtime reads them.</param>
public sealed class LintingService(
    IOptions<LinterOptions> options,
    ILintingTargetResolver resolver,
    IProjectLoader loader,
    ILocalizationFileLinter localizationFileLinter,
    ISourceLinter sourcesLinter,
    IProjectLinter projectLinter,
    ILintingConfiguration lintingConfiguration,
    ILocaleFormat localeFormat) : ILintingService
{
    private static readonly IReadOnlySet<LintingCode> NoConfigIgnores = new HashSet<LintingCode>();

    private readonly LinterOptions _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    private readonly ILintingTargetResolver _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
    private readonly IProjectLoader _loader = loader ?? throw new ArgumentNullException(nameof(loader));
    private readonly ILocalizationFileLinter _linter = localizationFileLinter ?? throw new ArgumentNullException(nameof(localizationFileLinter));
    private readonly ISourceLinter _sources = sourcesLinter ?? throw new ArgumentNullException(nameof(sourcesLinter));
    private readonly IProjectLinter _projects = projectLinter ?? throw new ArgumentNullException(nameof(projectLinter));
    private readonly ILintingConfiguration _lintingConfiguration = lintingConfiguration ?? throw new ArgumentNullException(nameof(lintingConfiguration));
    private readonly ILocaleFormat _localeFormat = localeFormat ?? throw new ArgumentNullException(nameof(localeFormat));

    /// <inheritdoc />
    public async ValueTask<LintingResult> RunAsync(CancellationToken cancellationToken = default)
    {
        var found = _resolver.Resolve(_options.Path);

        // A project compiles whole because binding needs it, but only the named files are reported on.
        var wanted = found.SourceFiles.Select(Path.GetFullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var linted = await LoadAndLintSourcesAsync(found, wanted, cancellationToken).ConfigureAwait(false);

        // A solution or a project is read as the projects the run loaded, so a folder beside them that none of them owns goes unread.
        var target = found.IsBoundToProjects ? found.Within(ProjectPaths(linted), BuiltFiles(linted)) : found;
        var diagnostics = new ConcurrentBag<LintingDiagnostic>();

        // Each file is read independently, so they overlap rather than queueing behind one another.
        await Parallel.ForEachAsync(
            target.LocalizationFiles,
            cancellationToken,
            async (file, token) =>
            {
                foreach (var diagnostic in await _linter.LintAsync(file, token).ConfigureAwait(false))
                {
                    diagnostics.Add(diagnostic);
                }
            }).ConfigureAwait(false);

        var (projectDiagnostics, coverage) = LintProjects(target, wanted, linted, cancellationToken);
        foreach (var diagnostic in projectDiagnostics)
        {
            diagnostics.Add(diagnostic);
        }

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
                && LocalizationFileName.ReadInProject(file, project, _localeFormat.RuntimeFormat.Extension, RuntimeConfigFile.ReadLocalesDir(project)) is not null)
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

        var all = diagnostics.ToArray();

        bool IsIgnored(LintingDiagnostic diagnostic)
        {
            return configIgnores.GetValueOrDefault(Path.GetFullPath(diagnostic.Path), NoConfigIgnores).Contains(diagnostic.Code);
        }

        // What the linting configuration leaves out never reaches the result, whatever the severity.
        LintingDiagnostic[] reported =
        [
            .. all
                .Where(diagnostic => !IsIgnored(diagnostic) && diagnostic.Severity >= _options.MinimumSeverity)
                .OrderBy(diagnostic => diagnostic.Path, StringComparer.Ordinal)
                .ThenBy(diagnostic => diagnostic.Line)
                .ThenBy(diagnostic => diagnostic.Column),
        ];

        // What was left out is still counted per rule, whether the severity or the linting configuration is why.
        var leftOut = all.Where(diagnostic => IsIgnored(diagnostic) || diagnostic.Severity < _options.MinimumSeverity).ToArray();

        SuppressedRule[] suppressed =
        [
            .. leftOut
                .GroupBy(diagnostic => diagnostic.Code)
                .Select(rule => new SuppressedRule(rule.Key, rule.Count()))
                .OrderBy(rule => rule.Code.Id, StringComparer.Ordinal),
        ];

        return new LintingResult(reported, target.FileCount, suppressed, leftOut.Count(IsIgnored))
        {
            Coverage = coverage,
            ReferencesReadFromBuiltAssembly = ReferencedProjects(linted, project => project.ReferencesReadFromBuiltAssembly),
            ReferencesCompiledFromSource = ReferencedProjects(linted, project => project.ReferencesCompiledFromSource),
            RuntimeCompatibility =
            [
                .. linted
                    .Select(entry => RuntimeCompatibility.Of(entry.Project))
                    .OfType<RuntimeCompatibility>()
                    .OrderBy(compatibility => compatibility.Project, StringComparer.Ordinal),
            ],
        };
    }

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

    private (IReadOnlyList<LintingDiagnostic> Diagnostics, LookupCoverage Coverage) LintProjects(
        LintingTarget target,
        HashSet<string> wanted,
        List<(LoadedProject Project, SourceLintResult Sources)> linted,
        CancellationToken cancellationToken)
    {
        if (target.Projects.Count == 0)
        {
            return ([], LookupCoverage.None);
        }

        var diagnostics = new List<LintingDiagnostic>();

        // The project rules wait for every project, since a locale pack's folders are resolved against the whole run and read for the projects they name.
        var projects = new LoadedProjects([.. linted.Select(entry => entry.Project)], target.IsSolution);
        var packs = LocalePackFiles.ResolveAll(_localeFormat.RuntimeFormat, projects, target.LocalizationFilesOf);
        var builtAssemblies = BuiltAssemblies.ResolveAll(projects);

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
                });
            }
        }

        // A type's entries are read from its own assembly's project, so every project's files are resolved before any rule reads them.
        var localizations = RunLocalizations.Resolve(_localeFormat.RuntimeFormat, projects.All, target.LocalizationFilesOf, packs, builtAssemblies);

        // A key passed through a parameter is checked at each call writing it, in the project holding the call, and is counted unchecked
        // where a call writes it otherwise.
        var forwarded = flow.Forward([.. linted.SelectMany(entry => entry.Sources.ForwardedKeys.Select(key => (entry.Project, key)))]);
        IReadOnlyList<LocalizerLookup> Forwarded(LoadedProject project)
        {
            return [.. forwarded.ByProject.GetValueOrDefault(project.Path, []).Where(site => wanted.Contains(site.Key.Location.Path))];
        }

        diagnostics.AddRange(_sources.Lint([.. linted.SelectMany(entry => Forwarded(entry.Project))]));

        var resolved = new List<LocalizerLookup>();
        foreach (var (project, sources) in linted)
        {
            IReadOnlyList<LocalizerLookup> callsites = [.. flow.Resolve(project, sources.Callsites), .. Forwarded(project)];
            resolved.AddRange(callsites);
            diagnostics.AddRange(sources.Diagnostics);
            diagnostics.AddRange(_projects.Lint(project, target.LocalizationFilesOf(project.Path), callsites, packs, localizations));
        }

        diagnostics.AddRange(hints.Diagnostics);
        diagnostics.AddRange(flow.GetDiagnostics());

        var coverage = LookupCoverages.Of(
            resolved,
            [.. linted.SelectMany(entry => entry.Sources.UnreadKeys)],
            [.. forwarded.Unforwarded.Where(key => wanted.Contains(key.Key.Path))],
            localizations);

        return (diagnostics, coverage);
    }

    // Each project's folder and each restored package's root, once, with the assemblies the library there builds or ships.
    private static HintsFolder[] Libraries(IReadOnlyList<LoadedProject> projects)
    {
        var projectFolders = projects
            .GroupBy(project => Path.GetDirectoryName(Path.GetFullPath(project.Path))!, StringComparer.OrdinalIgnoreCase)
            .Select(folder => new HintsFolder(
                folder.Key,
                [.. folder.Select(project => project.Compilation?.AssemblyName ?? Path.GetFileNameWithoutExtension(project.Path)).Distinct(StringComparer.Ordinal)],
                IsPackage: false));
        var packageRoots = projects
            .SelectMany(project => project.Packages)
            .GroupBy(package => Path.GetFullPath(package.Root), StringComparer.OrdinalIgnoreCase)
            .Select(root => new HintsFolder(root.Key, [.. root.SelectMany(package => package.Assemblies).Distinct(StringComparer.Ordinal)], IsPackage: true));

        return [.. projectFolders, .. packageRoots];
    }
}
