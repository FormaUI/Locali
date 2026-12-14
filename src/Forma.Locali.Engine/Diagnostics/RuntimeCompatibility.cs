namespace Forma.Locali.Diagnostics;

using Forma.Locali.Projects;

/// <summary>The runtime's localization core a project of the run compiles against, and how it stands to the one Locali targets.</summary>
/// <param name="Project">The project, by path.</param>
/// <param name="Source">How the project reaches the core.</param>
/// <param name="Version">The version the project resolves, or null where none can be read.</param>
/// <param name="Status">How the core stands to the one Locali targets.</param>
public sealed record RuntimeCompatibility(string Project, LocalizationRuntimeSource Source, string? Version, RuntimeCompatibilityStatus Status)
{
    /// <summary>How a project's core stands to the one Locali targets, or null where the project compiles against none.</summary>
    /// <param name="project">The project, as the run loaded it.</param>
    public static RuntimeCompatibility? Of(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        if (project.LocalizationRuntime is not { } runtime)
        {
            return null;
        }

        var status = runtime.Source != LocalizationRuntimeSource.Package
            ? RuntimeCompatibilityStatus.Unverified
            : runtime.Version is { } version && LocalizationRuntime.IsTargeted(version) ? RuntimeCompatibilityStatus.Matched : RuntimeCompatibilityStatus.Mismatched;

        return new(project.Path, runtime.Source, runtime.Version, status);
    }
}
