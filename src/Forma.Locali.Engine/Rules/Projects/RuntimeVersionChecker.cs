namespace Forma.Locali.Rules.Projects;

using Forma.Locali.Cli;
using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

using Microsoft.Extensions.Options;

/// <summary>Checks, where the run requires the match, that a project taking the runtime's localization core as a package takes the version Locali targets.</summary>
/// <param name="releases">The earlier releases of Locali, which the message names one targeting the project's version from.</param>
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
            || RuntimeCompatibility.Of(context.Project) is not { Status: RuntimeCompatibilityStatus.Mismatched, Version: { } version })
        {
            return;
        }

        var remedy = _releases.FindTargeting(new Dictionary<string, string> { [LocalizationRuntime.PackageId] = version }) is { } release
            ? $"Locali '{release}' targets '{version}'"
            : $"take the release of Locali that targets '{version}', or the runtime's '{LocalizationRuntime.Version}'";

        context.Report(
            Code,
            context.Project.Path,
            $"The project takes '{version}' of Forma's localization runtime while Locali reads files and lookups as '{LocalizationRuntime.Version}' does, so what it reports may not be what the project's runtime does; {remedy}.");
    }
}
