namespace Forma.Locali.Cli;

using Forma.Framework.Localization.Files;
using Forma.Locali.Configuration;
using Forma.Locali.Documents;

/// <summary>Reads a path as a solution, a project, a directory or a single file.</summary>
/// <param name="lintingConfiguration">Leaves out whatever the run's configuration excludes, from its <c>.locali.json</c> and its command line alike.</param>
/// <param name="localeFormat">Names the extension a locale file ends in.</param>
public sealed class LintingTargetResolver(ILintingConfiguration lintingConfiguration, ILocaleFormat localeFormat) : ILintingTargetResolver
{
    private static readonly string[] SourceExtensions = [".cs", ".vb", ".razor"];
    private static readonly string[] ProjectPatterns = ["*.csproj", "*.vbproj", "*.fsproj"];

    private readonly ILintingConfiguration _lintingConfiguration = lintingConfiguration ?? throw new ArgumentNullException(nameof(lintingConfiguration));
    private readonly ILocaleFormat _localeFormat = localeFormat ?? throw new ArgumentNullException(nameof(localeFormat));

    /// <inheritdoc />
    public LintingTarget Resolve(string path)
        => Resolve(path, []);

    /// <inheritdoc />
    public LintingTarget Resolve(string path, IReadOnlyCollection<string> localeExtensions)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(localeExtensions);

        string[] extensions = [_localeFormat.RuntimeFormat.Extension, .. localeExtensions];

        if (Directory.Exists(path))
        {
            return FromFiles(Walk(path, extensions), extensions) with { Folder = ScopeOf(path) };
        }

        if (!File.Exists(path))
        {
            return LintingTarget.Empty;
        }

        return Path.GetExtension(path).ToUpperInvariant() switch
        {
            ".SLN" or ".SLNX" => FromSolution(path, extensions),
            ".CSPROJ" or ".VBPROJ" or ".FSPROJ" => FromProject(path, extensions),
            _ => FromFiles([path], extensions),
        };
    }

    /// <summary>What a run given the path reads every file of: the folder it names, the folder a solution or a project sits in, or the one file.</summary>
    /// <param name="path">The path the run was given.</param>
    public static string ScopeOf(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

        return !Directory.Exists(full) && Path.GetExtension(full).ToUpperInvariant() is ".SLN" or ".SLNX" or ".CSPROJ" or ".VBPROJ" or ".FSPROJ"
            ? Path.GetDirectoryName(full)!
            : full;
    }

    /// <summary>The project a source file belongs to, or null when no project sits above it.</summary>
    /// <param name="file">The source file to place.</param>
    public static string? ProjectOf(string file)
    {
        ArgumentException.ThrowIfNullOrEmpty(file);

        for (var folder = Directory.GetParent(Path.GetFullPath(file)); folder is not null; folder = folder.Parent)
        {
            var project = ProjectPatterns.SelectMany(pattern => Directory.EnumerateFiles(folder.FullName, pattern)).FirstOrDefault();
            if (project is not null)
            {
                return project;
            }
        }

        return null;
    }

    // The build copies both locale files and generated code beside the binaries, where reading them would double every report.
    private static bool IsBuildOutput(string file)
        => file.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(static segment => segment is "bin" or "obj");

    private static IEnumerable<string> Walk(string folder, IReadOnlyCollection<string> extensions)
        => Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
            .Where(static file => !IsBuildOutput(file))
            .Where(file => IsLocalizationFile(file, extensions) || IsSourceFile(file) || IsConfigurationFile(file) || IsProjectFile(file) || IsInLocalesFolder(file));

    // The runtime's config file is read whatever the locale format; the linting configuration file may end like a locale file, but it is never one.
    private static bool IsLocalizationFile(string file, IReadOnlyCollection<string> extensions)
        => Path.GetFileName(file).Equals(LocaleConfig.FileName, StringComparison.OrdinalIgnoreCase)
            || (extensions.Any(extension => file.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) && !IsConfigurationFile(file));

    private static bool IsSourceFile(string file)
        => SourceExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);

    private static bool IsConfigurationFile(string file)
        => Path.GetFileName(file).Equals(LintingConfiguration.FileName, StringComparison.OrdinalIgnoreCase);

    private static bool IsProjectFile(string file)
        => Path.GetExtension(file).ToUpperInvariant() is ".CSPROJ" or ".VBPROJ" or ".FSPROJ";

    private static bool IsInLocalesFolder(string file)
        => file.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).SkipLast(1).Contains(LocaleConfig.DefaultLocalesDir, StringComparer.Ordinal);

    private LintingTarget FromFiles(IEnumerable<string> files, IReadOnlyCollection<string> extensions)
    {
        var localization = new List<string>();
        var sources = new List<string>();
        var projects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var owned = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var configurations = new List<string>();
        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var projectFiles = new List<string>();

        foreach (var file in files)
        {
            if (_lintingConfiguration.IsExcluded(file))
            {
                continue;
            }

            // A project file is listed for what the run can't load, such as another solution's project whose files the walk can't tell.
            if (IsProjectFile(file))
            {
                projectFiles.Add(Path.GetFullPath(file));
                continue;
            }

            // The nearest project above a file owns it, so a nested project keeps its own files.
            var project = ProjectOf(file) is { } nearest ? Path.GetFullPath(nearest) : null;
            if (project is not null)
            {
                owners[Path.GetFullPath(file)] = project;
            }

            // A configuration file is listed so the run can say which it does not read; one a fixture folder keeps is excluded like the fixtures around it.
            if (IsConfigurationFile(file))
            {
                configurations.Add(file);
                continue;
            }

            if (IsLocalizationFile(file, extensions))
            {
                localization.Add(file);

                if (project is not null)
                {
                    projects.Add(project);

                    if (!owned.TryGetValue(project, out var mine))
                    {
                        owned[project] = mine = [];
                    }

                    mine.Add(file);
                }
            }
            else if (IsSourceFile(file) || IsInLocalesFolder(file))
            {
                // A file of another extension in a folder of locale files may be one of a format only loading its project tells, as in a locale pack.
                if (IsSourceFile(file))
                {
                    sources.Add(file);
                }

                if (project is not null)
                {
                    projects.Add(project);
                }
            }
        }

        return new LintingTarget(
            [.. localization],
            [.. sources],
            [.. projects],
            owned.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<string>)pair.Value, StringComparer.OrdinalIgnoreCase),
            [.. configurations],
            owners)
        {
            ProjectFiles = [.. projectFiles],
        };
    }

    private LintingTarget FromProject(string project, IReadOnlyCollection<string> extensions)
    {
        var target = FromFiles(Walk(ScopeOf(project), extensions), extensions);

        return target with { Projects = [project], IsBoundToProjects = true, Folder = ScopeOf(project) };
    }

    private LintingTarget FromSolution(string solution, IReadOnlyCollection<string> extensions)
    {
        var target = FromFiles(Walk(ScopeOf(solution), extensions), extensions);

        return target with { Projects = [solution], IsSolution = true, IsBoundToProjects = true, Folder = ScopeOf(solution) };
    }
}
