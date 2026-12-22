namespace Forma.Locali.Diagnostics;

using Forma.Locali.Projects;

/// <summary>The runtime's localization core a project of the run compiles against, the other packages of the runtime Locali bundles it compiles against, and how they stand to the versions Locali targets.</summary>
/// <param name="Project">The project, by path.</param>
/// <param name="Source">How the project reaches the core.</param>
/// <param name="Version">The version of the core the project resolves, or null where none can be read.</param>
/// <param name="Status">How the packages stand to the versions Locali targets: mismatched where any is at another version, unverified where any can't be held to one, matched otherwise.</param>
public sealed record RuntimeCompatibility(string Project, LocalizationRuntimeSource Source, string? Version, RuntimeCompatibilityStatus Status)
{
    /// <summary>How far the run can analyse the project: fully where it takes each package at the version Locali targets, partially otherwise.</summary>
    public RuntimeAnalysis Analysis
        => Version is { } version && LocalizationRuntime.IsTargeted(LocalizationRuntime.PackageId, version) && Packages.All(package => package.IsTargeted)
            ? RuntimeAnalysis.Full
            : RuntimeAnalysis.Partial;

    /// <summary>Each package of the runtime Locali bundles that the project compiles against, the core first.</summary>
    public IReadOnlyList<RuntimePackageCompatibility> Packages { get; init; } = [];

    /// <summary>The version the project takes of each package, by package id, or null where any can't be read.</summary>
    public IReadOnlyDictionary<string, string>? Versions
        => Packages.Any(package => package.Version is null)
            ? null
            : Packages.ToDictionary(package => package.Package, package => package.Version!, StringComparer.OrdinalIgnoreCase);

    /// <summary>The latest release of Locali that targets each version the project takes, where it takes another than this release targets and a release Locali records targets them, or null.</summary>
    public string? LocaliRelease { get; init; }

    /// <summary>How a project's packages of the runtime stand to the versions Locali targets, or null where it compiles against no core.</summary>
    /// <param name="project">The project, as the run loaded it.</param>
    public static RuntimeCompatibility? Of(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        return project.LocalizationRuntime is { } runtime ? Of(project.Path, runtime, project.LocalizationPackages) : null;
    }

    /// <summary>How a project's packages of the runtime stand to the versions Locali targets.</summary>
    /// <param name="project">The project, by path.</param>
    /// <param name="runtime">The core, as the project's build resolved it.</param>
    /// <param name="packages">Each other package of the runtime Locali bundles that the project compiles against, by package id, as its build resolved it.</param>
    public static RuntimeCompatibility Of(string project, LocalizationRuntimeReference runtime, IReadOnlyDictionary<string, LocalizationRuntimeReference> packages)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(packages);

        RuntimePackageCompatibility[] compatibilities =
        [
            RuntimePackageCompatibility.Of(LocalizationRuntime.PackageId, runtime),
            .. LocalizationRuntime.Packages
                .Where(package => package.Id != LocalizationRuntime.PackageId && packages.ContainsKey(package.Id))
                .Select(package => RuntimePackageCompatibility.Of(package.Id, packages[package.Id])),
        ];

        var status = compatibilities.Any(package => package.Status == RuntimeCompatibilityStatus.Mismatched) ? RuntimeCompatibilityStatus.Mismatched
            : compatibilities.Any(package => package.Status == RuntimeCompatibilityStatus.Unverified) ? RuntimeCompatibilityStatus.Unverified
            : RuntimeCompatibilityStatus.Matched;

        return new(project, runtime.Source, runtime.Version, status) { Packages = compatibilities };
    }
}
