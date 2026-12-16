namespace Forma.Locali.Formats;

using Forma.Locali.Documents;
using Forma.Locali.Projects;

/// <summary>The formats a run reads locale files through: the one the tool carries, and the one each project's build resolves.</summary>
public interface ILocaleFormats
{
    /// <summary>The format the tool carries, which reads a file no project owns and the files of a project resolving no format.</summary>
    ILocaleFormat BuiltIn { get; }

    /// <summary>Chooses the format a project reads its locale files through, from the formats its references declare and the run's configuration.</summary>
    /// <param name="project">The project, loaded.</param>
    ProjectFormat Choose(LoadedProject project);
}
