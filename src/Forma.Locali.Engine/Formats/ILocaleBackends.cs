namespace Forma.Locali.Formats;

using Forma.Locali.Projects;

/// <summary>Loads the format a project reads its locale files through where the tool doesn't carry it.</summary>
public interface ILocaleBackends
{
    /// <summary>The project's format loaded where it is one the tool doesn't carry and the run can use, unavailable with what stops it where the run can't, and as chosen otherwise.</summary>
    /// <param name="project">The project, as the run loaded it.</param>
    /// <param name="chosen">The format the project reads its locale files through.</param>
    ProjectFormat Load(LoadedProject project, ProjectFormat chosen);
}
