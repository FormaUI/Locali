namespace Forma.Locali.Rules.Projects;

using System.Text.RegularExpressions;

using Forma.Framework.Localization.Files;
using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

/// <summary>Checks that a file of a format the run knows, carrying <c>$localization</c>, which the project's build would embed were the format one of its own, is read through one.</summary>
public sealed class LocaleFileWithoutFormatChecker : IProjectRuleChecker
{
    // Forma's JSON format, which the run knows whether or not a build of the run gives it, with the marker it declares.
    private static readonly KnownFormat Json = new(".json", new Regex("\"\\$localization\"\\s*:", RegexOptions.CultureInvariant), "Forma's JSON format", "Forma.Framework.Localization.Json");

    private static readonly string[] ProjectExtensions = [".csproj", ".vbproj", ".fsproj"];

    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.LocaleFileWithoutFormat;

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

        var missing = KnownFormats(context)
            .Where(known => !formats.Formats.Any(format => format.Extension.Equals(known.Extension, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        var projectFolder = Path.GetDirectoryName(Path.GetFullPath(project.Path))!;
        foreach (var file in context.ProjectFiles)
        {
            var fullPath = Path.GetFullPath(file);
            var candidates = missing.Where(known => fullPath.EndsWith(known.Extension, StringComparison.Ordinal)).ToList();
            if (candidates.Count == 0
                || Path.GetFileName(fullPath).Equals(LocaleConfig.FileName, StringComparison.OrdinalIgnoreCase)
                || embedded.ContainsKey(fullPath)
                || copied.Contains(fullPath)
                || !IsGlobbed(fullPath, projectFolder, localesDir, itemExcludes, folderExcludes)
                || MayBeTakenElsewhere(context, projectFolder, fullPath))
            {
                continue;
            }

            var text = File.ReadAllText(fullPath);
            if (candidates.FirstOrDefault(known => known.Marker.IsMatch(text)) is not { } format)
            {
                continue;
            }

            context.Report(
                Code,
                fullPath,
                $"This file carries $localization, and '{Path.GetFileName(project.Path)}' gives no format for '{format.Extension}' files, so its build embeds the file nowhere and no runtime reads it; {format.Name}, from {format.AssemblyName}, reads it.");
        }
    }

    // Forma's JSON format, then each format a build of the run gives with the marker and the assembly its item writes, the project's
    // own first and then in the ordinal order of the paths of the projects giving them, so a run names the same format however its loads
    // finished, each declaration once.
    private static List<KnownFormat> KnownFormats(ProjectContext context)
    {
        List<KnownFormat> known = [Json];
        foreach (var item in context.Projects.OrderBy(project => project.Path, StringComparer.Ordinal).Prepend(context.Project).SelectMany(project => project.LocaleFileFormats ?? []))
        {
            if (item is { Marker: { } marker, AssemblyFileName: { } assemblyFileName }
                && !known.Any(format => format.Extension.Equals(item.Extension, StringComparison.Ordinal) && format.Marker.ToString().Equals(marker, StringComparison.Ordinal)))
            {
                known.Add(new(item.Extension, new Regex(marker, RegexOptions.CultureInvariant), $"the format '{item.ImplementationType}'", Path.GetFileNameWithoutExtension(assemblyFileName)));
            }
        }

        return known;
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

    // A format the run knows: the extension its files end with, the marker its build finds their metadata entry by, how a message names
    // it, and the assembly implementing it.
    private sealed record KnownFormat(string Extension, Regex Marker, string Name, string AssemblyName);
}
