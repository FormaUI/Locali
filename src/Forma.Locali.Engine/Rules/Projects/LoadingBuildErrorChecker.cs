namespace Forma.Locali.Rules.Projects;

using Forma.Locali.Diagnostics;

/// <summary>Checks that the build loading a project reported no error and left out no reference, since the run reads the project only as far as its build got.</summary>
public sealed class LoadingBuildErrorChecker : IProjectRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.LoadingBuildError;

    /// <inheritdoc />
    public bool HoldsAcrossVersions
        => true;

    /// <inheritdoc />
    public void Check(ProjectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // A project loaded without its restore output fails its build for that, which LOC0216 reports.
        if (context.Project.BuildError is not { } error || !context.Project.IsRestored)
        {
            return;
        }

        context.Report(
            Code,
            context.Project.Path,
            $"The build loading the project reported '{error}', so the run read the project only as far as its build got, and what the build left out went unchecked.");
    }
}
