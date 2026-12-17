namespace Forma.Locali.Rules.Projects;

using Forma.Locali.Projects;

/// <summary>Whether a build other than a file's project's may hand the file to an application.</summary>
internal static class LocaleFileHandover
{
    private static readonly string[] ProjectExtensions = [".csproj", ".vbproj", ".fsproj"];

    /// <summary>Whether another project of the run hands the file over, or one the run can't tell may.</summary>
    /// <remarks>A project of the run whose items the run didn't read may hand the file over where its folder holds it, and so may a project file the run didn't load in the project's folder or one above it.</remarks>
    /// <param name="context">The project being checked, with every project of the run.</param>
    /// <param name="fullPath">The file, by full path.</param>
    /// <param name="handsOver">Whether a project of the run whose items the run read hands the file over.</param>
    public static bool MayBeTakenElsewhere(ProjectContext context, string fullPath, Func<LoadedProject, string, bool> handsOver)
    {
        var projectPath = Path.GetFullPath(context.Project.Path);
        HashSet<string> loaded = [with(StringComparer.OrdinalIgnoreCase), projectPath, .. context.Projects.Select(other => Path.GetFullPath(other.Path))];

        foreach (var other in context.Projects.Where(other => !Path.GetFullPath(other.Path).Equals(projectPath, StringComparison.OrdinalIgnoreCase)))
        {
            if (handsOver(other, fullPath))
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
        for (var folder = Path.GetDirectoryName(projectPath); folder is not null; folder = Path.GetDirectoryName(folder))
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
