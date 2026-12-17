namespace Forma.Locali.Rules.Projects;

using Forma.Framework.Localization.Files;
using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

/// <summary>Checks that a file of a format the run knows, carrying <c>$localization</c>, which the project's build would embed were the format one of its own, is read through one.</summary>
public sealed class LocaleFileWithoutFormatChecker : IProjectRuleChecker
{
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

        var missing = KnownLocaleFormat.Of(context)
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
                || LocaleFileHandover.MayBeTakenElsewhere(context, fullPath, HandsOver))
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

    // Another project of the run hands the file to an application where it embeds or copies it.
    private static bool HandsOver(LoadedProject other, string fullPath)
        => other.EmbeddedResourceNames?.ContainsKey(fullPath) == true || other.CopiedFiles?.Contains(fullPath) == true;
}
