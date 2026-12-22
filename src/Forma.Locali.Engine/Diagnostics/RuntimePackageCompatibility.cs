namespace Forma.Locali.Diagnostics;

using Forma.Locali.Projects;

/// <summary>A package of the runtime Locali bundles that a project compiles against, and how it stands to the version Locali targets.</summary>
/// <param name="Package">The package's id.</param>
/// <param name="Source">How the project reaches it.</param>
/// <param name="Version">The version the project resolves, or null where none can be read.</param>
/// <param name="Status">How the package stands to the version Locali targets: matched or mismatched where the project takes it as a package whose version can be read, unverified otherwise.</param>
public sealed record RuntimePackageCompatibility(string Package, LocalizationRuntimeSource Source, string? Version, RuntimeCompatibilityStatus Status)
{
    /// <summary>Whether the project takes the version Locali targets, however it takes the package.</summary>
    public bool IsTargeted
        => Version is { } version && LocalizationRuntime.IsTargeted(Package, version);

    /// <summary>How a package a project compiles against stands to the version Locali targets.</summary>
    /// <param name="package">The package's id.</param>
    /// <param name="reference">The package as the project's build resolved it.</param>
    public static RuntimePackageCompatibility Of(string package, LocalizationRuntimeReference reference)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(reference);

        var status = reference is not { Source: LocalizationRuntimeSource.Package, Version: { } version }
            ? RuntimeCompatibilityStatus.Unverified
            : LocalizationRuntime.IsTargeted(package, version) ? RuntimeCompatibilityStatus.Matched : RuntimeCompatibilityStatus.Mismatched;

        return new(package, reference.Source, reference.Version, status);
    }
}
