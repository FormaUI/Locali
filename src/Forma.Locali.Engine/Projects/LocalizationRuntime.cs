namespace Forma.Locali.Projects;

using System.Reflection;

using Forma.Framework.Localization.Files;

/// <summary>The runtime's localization core this build of Locali compiles against, which its rules mirror.</summary>
public static class LocalizationRuntime
{
    /// <summary>The file name of the core's assembly, which a project's reference to the core carries.</summary>
    public const string AssemblyFileName = "Forma.Framework.Localization.dll";

    /// <summary>The version of the core Locali targets, as the core's own assembly declares it.</summary>
    public static string Version { get; } = ReadVersion(typeof(LocaleFile).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion)
        ?? throw new InvalidOperationException($"'{AssemblyFileName}' declares no version, so Locali cannot say which runtime it targets.");

    /// <summary>Whether a version of the core is the one Locali targets.</summary>
    /// <param name="version">The version to compare, build metadata after a <c>+</c> ignored.</param>
    public static bool IsTargeted(string version)
    {
        ArgumentNullException.ThrowIfNull(version);

        return string.Equals(ReadVersion(version), Version, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A version as a package carries it, without the build metadata an assembly may add after a <c>+</c>, or null where there is none.</summary>
    /// <param name="version">The version as written, or null.</param>
    public static string? ReadVersion(string? version)
        => version?.Split('+')[0].Trim() is { Length: > 0 } read ? read : null;
}
