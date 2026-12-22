namespace Forma.Locali.Rules.Projects;

using Forma.Locali.Cli;
using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

using Microsoft.Extensions.Options;

/// <summary>Checks, where the run requires the match, that a project takes each package of the runtime Locali bundles, as a package, at the version Locali targets.</summary>
/// <param name="releases">The releases of Locali, which the message names one targeting the project's versions from.</param>
/// <param name="options">What the command line asked for, which says whether the run requires the match.</param>
public sealed class RuntimeVersionChecker(LocaliReleases releases, IOptions<LinterOptions> options) : IProjectRuleChecker
{
    private readonly LocaliReleases _releases = releases ?? throw new ArgumentNullException(nameof(releases));
    private readonly LinterOptions _options = options?.Value ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.RuntimeVersionMismatch;

    /// <inheritdoc />
    public bool HoldsAcrossVersions
        => true;

    /// <inheritdoc />
    public void Check(ProjectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!_options.StrictRuntime
            || RuntimeCompatibility.Of(context.Project) is not { Status: RuntimeCompatibilityStatus.Mismatched } compatibility)
        {
            return;
        }

        // Each package at another version is reported, and a release targeting every version the project takes is named for each.
        var release = compatibility.Versions is { } versions ? _releases.FindTargeting(versions) : null;
        foreach (var package in compatibility.Packages.Where(package => package.Status == RuntimeCompatibilityStatus.Mismatched))
        {
            var target = LocalizationRuntime.TargetVersionOf(package.Package);
            var remedy = release is null
                ? $"take the release of Locali that targets the versions the project takes, or move the project to '{target}'"
                : $"Locali '{release}' targets the versions the project takes";

            context.Report(
                Code,
                context.Project.Path,
                $"The project takes '{package.Version}' of '{package.Package}' while Locali reads files and lookups as '{target}' of it does, so what it reports may not be what the project's runtime does; {remedy}.");
        }
    }
}
