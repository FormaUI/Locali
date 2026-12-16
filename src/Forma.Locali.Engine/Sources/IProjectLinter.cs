namespace Forma.Locali.Sources;

using Forma.Locali.Diagnostics;
using Forma.Locali.Formats;
using Forma.Locali.Projects;

/// <summary>Checks a project's locale files read whole.</summary>
public interface IProjectLinter
{
    /// <summary>What every project rule reports over one project.</summary>
    /// <param name="project">The project to check.</param>
    /// <param name="localizationFiles">The locale files the project owns, which the target attributed.</param>
    /// <param name="callsites">The callsites the source pass found in the project.</param>
    /// <param name="packs">Every locale pack of the run.</param>
    /// <param name="run">The locale files of every project of the run, resolved once.</param>
    /// <param name="restsOnUnrecognized">Whether the project's files or lookups hold a construct the runtime Locali targets does not define, which the project's runtime may, so what a rule reading them finds rests on it.</param>
    /// <param name="formats">The formats the project's own build gives, or null where the run didn't resolve them.</param>
    /// <param name="projectFiles">Every file of the run the project owns that a format may read, a locale file or not.</param>
    /// <param name="projects">Every project the run loaded.</param>
    IReadOnlyList<LintingDiagnostic> Lint(LoadedProject project, IReadOnlyList<string> localizationFiles, IReadOnlyList<LocalizerLookup> callsites, IReadOnlyList<LocalePack> packs, RunLocalizations run, bool restsOnUnrecognized, ProjectFormats? formats, IReadOnlyList<string> projectFiles, IReadOnlyList<LoadedProject> projects);
}
