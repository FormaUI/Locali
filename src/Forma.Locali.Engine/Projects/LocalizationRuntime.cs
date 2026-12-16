namespace Forma.Locali.Projects;

using System.Globalization;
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

    /// <summary>Whether a version of the core is one whose runtime reads JSON alone, as every version before builds recorded formats did: <c>1.0.0-preview.31</c> or earlier; null where the version can't be read.</summary>
    /// <param name="version">The version, build metadata after a <c>+</c> ignored, or null.</param>
    public static bool? ReadsJsonAlone(string? version)
        => ReadVersion(version) is { } read && Compare(read, FirstRecordingFormats) is { } order ? order < 0 : null;

    // The first version of the core whose application's build records the formats its runtime reads.
    private const string FirstRecordingFormats = "1.0.0-preview.32";

    // Orders two versions by semantic versioning's precedence, or null where either isn't one.
    private static int? Compare(string left, string right)
    {
        if (Parse(left) is not var (leftRelease, leftPrerelease) || Parse(right) is not var (rightRelease, rightPrerelease))
        {
            return null;
        }

        for (var index = 0; index < 3; index++)
        {
            if (leftRelease[index].CompareTo(rightRelease[index]) is var order and not 0)
            {
                return order;
            }
        }

        // A release follows every prerelease of its version.
        if (leftPrerelease.Length == 0 || rightPrerelease.Length == 0)
        {
            return rightPrerelease.Length.CompareTo(leftPrerelease.Length) is var order and not 0 ? Math.Sign(order) : 0;
        }

        for (var index = 0; index < Math.Min(leftPrerelease.Length, rightPrerelease.Length); index++)
        {
            var (leftPart, rightPart) = (leftPrerelease[index], rightPrerelease[index]);
            var order = (IsNumber(leftPart, out var leftNumber), IsNumber(rightPart, out var rightNumber)) switch
            {
                (true, true) => leftNumber.CompareTo(rightNumber),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.CompareOrdinal(leftPart, rightPart),
            };

            if (order != 0)
            {
                return Math.Sign(order);
            }
        }

        return leftPrerelease.Length.CompareTo(rightPrerelease.Length);
    }

    private static (ulong[] Release, string[] Prerelease)? Parse(string version)
    {
        var dash = version.IndexOf('-', StringComparison.Ordinal);
        var release = (dash < 0 ? version : version[..dash]).Split('.');
        if (release.Length != 3)
        {
            return null;
        }

        var numbers = new ulong[3];
        for (var index = 0; index < 3; index++)
        {
            if (!IsNumber(release[index], out numbers[index]))
            {
                return null;
            }
        }

        return (numbers, dash < 0 ? [] : version[(dash + 1)..].Split('.'));
    }

    private static bool IsNumber(string part, out ulong number)
        => ulong.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
