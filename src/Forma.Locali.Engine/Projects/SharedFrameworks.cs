namespace Forma.Locali.Projects;

using System.Runtime.InteropServices;

/// <summary>The shared frameworks installed beside the runtime Locali runs on, from which an application runs a framework's assemblies.</summary>
public static class SharedFrameworks
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", ".."));

    /// <summary>The path of an assembly of a shared framework, in the installed version an application referencing the framework at the version given runs on, or null where none is installed.</summary>
    /// <param name="framework">The framework's name, as <c>Microsoft.AspNetCore.App</c>.</param>
    /// <param name="version">The version of the framework the application references.</param>
    /// <param name="fileName">The assembly's file name.</param>
    public static string? FindAssembly(string framework, string version, string fileName)
    {
        ArgumentException.ThrowIfNullOrEmpty(framework);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentException.ThrowIfNullOrEmpty(fileName);

        var frameworkFolder = Path.Combine(Root, framework);
        if (!Version.TryParse(ReleaseOf(version), out var referenced) || !Directory.Exists(frameworkFolder))
        {
            return null;
        }

        // The host rolls forward to the latest patch of the lowest minor version installed at or above the one referenced, within its
        // major version, a release before a preview of the same version.
        var folder = Directory.EnumerateDirectories(frameworkFolder)
            .Select(candidate => (Folder: candidate, Name: Path.GetFileName(candidate)))
            .Select(candidate => (candidate.Folder, Version: Version.TryParse(ReleaseOf(candidate.Name), out var installed) ? installed : null, IsRelease: !candidate.Name.Contains('-', StringComparison.Ordinal)))
            .Where(candidate => candidate.Version is { } installed && installed.Major == referenced.Major && installed >= referenced)
            .GroupBy(candidate => candidate.Version!.Minor)
            .MinBy(group => group.Key)?
            .OrderByDescending(candidate => candidate.Version)
            .ThenByDescending(candidate => candidate.IsRelease)
            .First()
            .Folder;
        if (folder is null)
        {
            return null;
        }

        var path = Path.Combine(folder, fileName);

        return File.Exists(path) ? path : null;
    }

    private static string ReleaseOf(string version)
        => version.Split('-', '+')[0];
}
