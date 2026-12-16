namespace Forma.Locali.Formats;

using Forma.Locali.Documents;
using Forma.Locali.Projects;

/// <summary>The formats a run reads locale files through: the one the tool carries, and those each project's build gives.</summary>
public interface ILocaleFormats
{
    /// <summary>The format the tool carries, which reads a file no project owns and the files of a project whose runtime reads JSON alone.</summary>
    ILocaleFormat BuiltIn { get; }

    /// <summary>The formats a project reads its locale files through, from those its build gives, or why the run can't tell them.</summary>
    /// <param name="project">The project, loaded.</param>
    ProjectFormats Resolve(LoadedProject project);
}
