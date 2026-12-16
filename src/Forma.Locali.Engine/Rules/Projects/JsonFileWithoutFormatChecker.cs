namespace Forma.Locali.Rules.Projects;

using System.Text.RegularExpressions;

using Forma.Framework.Localization.Files;
using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

/// <summary>Checks that a JSON file carrying <c>$localization</c>, which the project's build would embed were JSON one of its formats, is read through one.</summary>
public sealed class JsonFileWithoutFormatChecker : IProjectRuleChecker
{
    private const string JsonExtension = ".json";

    // The marker Forma's JSON format declares, which its build finds a JSON locale file's metadata entry by.
    private static readonly Regex JsonMarker = new("\"\\$localization\"\\s*:", RegexOptions.CultureInvariant);

    private static readonly string[] ProjectExtensions = [".csproj", ".vbproj", ".fsproj"];

    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.JsonFileWithoutFormat;

    /// <inheritdoc />
    public bool HoldsAcrossVersions
        => true;

    // Forma's build embeds each file of one of the project's formats that the format's marker finds the metadata entry in, beneath a
    // folder of locale files or among the project's default items, outside node_modules, unless an item embeds or copies it. A runtime
    // reading the formats its build records reads a file of no such format only where another build hands it over.
    /// <inheritdoc />
    public void Check(ProjectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var project = context.Project;
        if (project.IsTestProject
            || context.Formats is not { IsKnown: true } formats
            || formats.Formats.Any(format => format.Extension.Equals(JsonExtension, StringComparison.OrdinalIgnoreCase))
            || project.LocalizationRuntime is not { } runtime
            || LocalizationRuntime.ReadsJsonAlone(runtime.Version) == true
            || project.EmbeddedResourceNames is not { } embedded
            || project.CopiedFiles is not { } copied
            || project.DefaultItemExcludes is not { } itemExcludes
            || project.DefaultExcludesInProjectFolder is not { } folderExcludes
            || !itemExcludes.Concat(folderExcludes).All(MSBuildItemPattern.IsLiteral)
            || ReadLocalesDir(project) is not { } localesDir)
        {
            return;
        }

        var projectFolder = Path.GetDirectoryName(Path.GetFullPath(project.Path))!;
        foreach (var file in context.ProjectFiles)
        {
            var fullPath = Path.GetFullPath(file);
            if (!fullPath.EndsWith(JsonExtension, StringComparison.Ordinal)
                || Path.GetFileName(fullPath).Equals(LocaleConfig.FileName, StringComparison.OrdinalIgnoreCase)
                || embedded.ContainsKey(fullPath)
                || copied.Contains(fullPath)
                || !IsGlobbed(fullPath, projectFolder, localesDir, itemExcludes, folderExcludes)
                || MayBeTakenElsewhere(context, projectFolder, fullPath)
                || !JsonMarker.IsMatch(File.ReadAllText(fullPath)))
            {
                continue;
            }

            context.Report(
                Code,
                fullPath,
                $"This file carries $localization, and '{Path.GetFileName(project.Path)}' gives no format for '.json' files, so its build embeds the file nowhere and no runtime reads it; Forma's JSON format, from Forma.Framework.Localization.Json, reads it.");
        }
    }

    // A pack's build reads no config, and takes its files from .locales; a config that won't read leaves the folder the build reads unknown.
    private static string[]? ReadLocalesDir(LoadedProject project)
    {
        if (project.IsLocalePack)
        {
            return [LocaleConfig.DefaultLocalesDir];
        }

        return RuntimeConfigFile.TryReadLocalesDir(project.Path, out var localesDir)
            ? localesDir.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries)
            : null;
    }

    // Whether the build's globs for a format's files take the file: beneath the project's folder and outside node_modules, neither left
    // out of every default item, and beneath the folder of locale files at any depth or not left out of the project folder's own items.
    private static bool IsGlobbed(string fullPath, string projectFolder, string[] localesDir, IReadOnlyList<string> itemExcludes, IReadOnlyList<string> folderExcludes)
    {
        if (!fullPath.StartsWith(projectFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var folders = Path.GetRelativePath(projectFolder, fullPath).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[..^1];
        if (folders.Contains("node_modules", StringComparer.OrdinalIgnoreCase) || itemExcludes.Any(pattern => MSBuildItemPattern.Matches(pattern, projectFolder, fullPath)))
        {
            return false;
        }

        return IsBeneath(folders, localesDir) || !folderExcludes.Any(pattern => MSBuildItemPattern.Matches(pattern, projectFolder, fullPath));
    }

    private static bool IsBeneath(string[] folders, string[] localesDir)
        => localesDir.Length > 0
            && Enumerable.Range(0, Math.Max(0, folders.Length - localesDir.Length + 1))
                .Any(start => folders.AsSpan(start, localesDir.Length).SequenceEqual(localesDir));

    // Another project of the run hands the file to an application where it embeds or copies it, and one whose items the run didn't read
    // may where its folder holds the file, as may a project the run didn't load in the project's folder or one above it.
    private static bool MayBeTakenElsewhere(ProjectContext context, string projectFolder, string fullPath)
    {
        var projectPath = Path.GetFullPath(context.Project.Path);
        HashSet<string> loaded = [with(StringComparer.OrdinalIgnoreCase), projectPath, .. context.Projects.Select(other => Path.GetFullPath(other.Path))];

        foreach (var other in context.Projects.Where(other => !Path.GetFullPath(other.Path).Equals(projectPath, StringComparison.OrdinalIgnoreCase)))
        {
            if (other.EmbeddedResourceNames?.ContainsKey(fullPath) == true || other.CopiedFiles?.Contains(fullPath) == true)
            {
                return true;
            }

            var otherFolder = Path.GetDirectoryName(Path.GetFullPath(other.Path))! + Path.DirectorySeparatorChar;
            if ((other.EmbeddedResourceNames is null || other.CopiedFiles is null) && fullPath.StartsWith(otherFolder, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.None };
        for (var folder = projectFolder; folder is not null; folder = Path.GetDirectoryName(folder))
        {
            if (Directory.EnumerateFiles(folder, "*proj", options)
                .Any(file => ProjectExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase) && !loaded.Contains(Path.GetFullPath(file))))
            {
                return true;
            }
        }

        return false;
    }
}
