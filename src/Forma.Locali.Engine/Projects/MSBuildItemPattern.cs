namespace Forma.Locali.Projects;

using System.Text;
using System.Text.RegularExpressions;

/// <summary>Matches a file against an item pattern as MSBuild matches an include or an exclude: from the project's folder, <c>**</c> for any number of folders, <c>*</c> and <c>?</c> within a name.</summary>
/// <remarks>
/// The pattern's folders up to its first wildcard are a fixed path, relative to the project's folder unless rooted; the rest is matched
/// folder by folder, and a pattern ending in <c>**</c> matches every file beneath. Names are matched ignoring case, which takes in each
/// file a file system ignoring case would.
/// </remarks>
internal static class MSBuildItemPattern
{
    private static readonly char[] Wildcards = ['*', '?'];

    /// <summary>Whether the pattern is one MSBuild matches as written: no item, metadata or property is left in it to expand.</summary>
    /// <param name="pattern">The pattern.</param>
    public static bool IsLiteral(string pattern)
        => !pattern.Contains("@(", StringComparison.Ordinal) && !pattern.Contains("%(", StringComparison.Ordinal) && !pattern.Contains("$(", StringComparison.Ordinal);

    /// <summary>Whether the pattern matches the file.</summary>
    /// <param name="pattern">The pattern, as an item's include or exclude writes it.</param>
    /// <param name="projectFolder">The folder of the project the pattern is written in.</param>
    /// <param name="fullPath">The file's full path.</param>
    public static bool Matches(string pattern, string projectFolder, string fullPath)
    {
        var normalized = pattern.Trim().Replace('\\', '/');
        var wildcard = normalized.IndexOfAny(Wildcards);
        if (wildcard < 0)
        {
            return normalized.Length > 0 && Path.GetFullPath(Path.Combine(projectFolder, normalized)).Equals(fullPath, StringComparison.OrdinalIgnoreCase);
        }

        var split = normalized.AsSpan(0, wildcard).LastIndexOf('/');
        var fixedPart = split < 0 ? "." : normalized[..split];
        var baseFolder = Path.GetFullPath(Path.Combine(projectFolder, fixedPart.Length == 0 ? "/" : fixedPart)).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(baseFolder, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var segments = normalized[(split + 1)..].Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (segments is [.., "**"])
        {
            segments.Add("*");
        }

        var expression = new StringBuilder("^");
        for (var index = 0; index < segments.Count; index++)
        {
            var isLast = index == segments.Count - 1;
            expression.Append(segments[index] == "**" && !isLast ? "(?:[^/]+/)*" : Name(segments[index]) + (isLast ? string.Empty : "/"));
        }

        return Regex.IsMatch(fullPath[baseFolder.Length..].Replace('\\', '/'), expression.Append('$').ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string Name(string segment)
        => string.Concat(segment.Select(character => character switch
        {
            '*' => "[^/]*",
            '?' => "[^/]",
            _ => Regex.Escape(character.ToString()),
        }));
}
