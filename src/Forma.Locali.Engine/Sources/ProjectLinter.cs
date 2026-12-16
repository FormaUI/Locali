namespace Forma.Locali.Sources;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;
using Forma.Locali.Formats;
using Forma.Locali.Projects;
using Forma.Locali.Rules;

/// <summary>Lets every project rule read a project's locale files, resolved once for the whole run.</summary>
/// <param name="checkers">The rules to run over each project.</param>
public sealed class ProjectLinter(IEnumerable<IProjectRuleChecker> checkers) : IProjectLinter
{
    private readonly IEnumerable<IProjectRuleChecker> _checkers = checkers ?? throw new ArgumentNullException(nameof(checkers));

    /// <inheritdoc />
    public IReadOnlyList<LintingDiagnostic> Lint(LoadedProject project, IReadOnlyList<string> localizationFiles, IReadOnlyList<LocalizerLookup> callsites, IReadOnlyList<LocalePack> packs, RunLocalizations run, bool restsOnUnrecognized, ProjectFormats? formats, IReadOnlyList<string> projectFiles, IReadOnlyList<LoadedProject> projects)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(localizationFiles);
        ArgumentNullException.ThrowIfNull(callsites);
        ArgumentNullException.ThrowIfNull(packs);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(projectFiles);
        ArgumentNullException.ThrowIfNull(projects);

        var context = new ProjectContext(
            project,
            localizationFiles,
            run.ForProject(project),
            callsites,
            packs.FirstOrDefault(pack => pack.Project == project),
            run,
            formats,
            projectFiles,
            projects);

        var found = new List<LintingDiagnostic>();
        var refusal = default(LocaleConfigException);

        foreach (var checker in _checkers)
        {
            var start = context.Reported.Count;
            try
            {
                checker.Check(context);
            }
            catch (LocaleConfigException exception)
            {
                refusal ??= exception;
            }

            var settles = restsOnUnrecognized && !checker.HoldsAcrossVersions;
            found.AddRange(context.Reported.Skip(start).Select(diagnostic => settles ? diagnostic with { IsUnrecognized = true } : diagnostic));
        }

        // The runtime refuses every lookup in an assembly whose embedded config it cannot place, so the refusal is reported once, at the project.
        return refusal is null
            ? found
            : [.. found, new LintingDiagnostic(project.Path, 1, 1, LintingCodes.MalformedLocaleConfig.DefaultSeverity, LintingCodes.MalformedLocaleConfig, refusal.Message)];
    }
}
