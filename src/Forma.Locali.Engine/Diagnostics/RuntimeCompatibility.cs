namespace Forma.Locali.Diagnostics;

using Forma.Locali.Projects;

/// <summary>The runtime's localization core a project of the run compiles against, and how it stands to the one Locali targets.</summary>
/// <param name="Project">The project, by path.</param>
/// <param name="Source">How the project reaches the core.</param>
/// <param name="Version">The version the project resolves, or null where none can be read.</param>
/// <param name="Status">How the core stands to the one Locali targets.</param>
public sealed record RuntimeCompatibility(string Project, LocalizationRuntimeSource Source, string? Version, RuntimeCompatibilityStatus Status)
{
    /// <summary>How far the run can analyse the project: fully where it takes the version Locali targets, partially otherwise.</summary>
    public RuntimeAnalysis Analysis
        => Version is { } version && LocalizationRuntime.IsTargeted(LocalizationRuntime.PackageId, version) ? RuntimeAnalysis.Full : RuntimeAnalysis.Partial;

    /// <summary>The latest release of Locali that targets the version the project takes, where it is another than this release targets and a release Locali records targets it, or null.</summary>
    public string? LocaliRelease { get; init; }

    /// <summary>How a project's core stands to the one Locali targets, or null where the project compiles against none.</summary>
    /// <param name="project">The project, as the run loaded it.</param>
    public static RuntimeCompatibility? Of(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        if (project.LocalizationRuntime is not { } runtime)
        {
            return null;
        }

        var status = runtime is not { Source: LocalizationRuntimeSource.Package, Version: { } version }
            ? RuntimeCompatibilityStatus.Unverified
            : LocalizationRuntime.IsTargeted(LocalizationRuntime.PackageId, version) ? RuntimeCompatibilityStatus.Matched : RuntimeCompatibilityStatus.Mismatched;

        return new(project.Path, runtime.Source, runtime.Version, status);
    }
}
