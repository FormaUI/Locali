namespace Forma.Locali.Cli;

/// <summary>Turns what the command line named into the files a run reads.</summary>
public interface ILintingTargetResolver
{
    /// <summary>The files the path names, by extension, less the ones the run's configuration excludes.</summary>
    /// <param name="path">The file or directory the command line named.</param>
    LintingTarget Resolve(string path);

    /// <summary>The files the path names, by extension, reading a file of each extension given as a locale file beside the tool's format's, less the ones the run's configuration excludes.</summary>
    /// <param name="path">The file or directory the command line named.</param>
    /// <param name="localeExtensions">The extensions of the formats the run loaded beside the tool's.</param>
    LintingTarget Resolve(string path, IReadOnlyCollection<string> localeExtensions);
}
