namespace Forma.Locali.Rules.Projects;

using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;
using Forma.Locali.Sources;

/// <summary>Checks that an application's build records each locale pack the application references, which its runtime reads no other way.</summary>
public sealed class UnrecordedLocalePackChecker : IProjectRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.UnrecordedLocalePack;

    /// <inheritdoc />
    public bool HoldsAcrossVersions
        => true;

    /// <inheritdoc />
    public void Check(ProjectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var project = context.Project;
        if (project.IsTestProject || project.Compilation is not { } compilation || !ProjectLocaleFiles.IsApplication(compilation))
        {
            return;
        }

        foreach (var pack in ApplicationLocalePacks.UnreadBy(project, context.Projects))
        {
            context.Report(
                Code,
                project.Path,
                $"'{Path.GetFileName(project.Path)}' references the locale pack '{pack}', which its build doesn't record, so its runtime never reads the pack.");
        }
    }
}
