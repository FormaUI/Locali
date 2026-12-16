namespace Forma.Locali.Formats;

using Forma.Locali.Projects;

/// <summary>Loads the formats a project reads its locale files through where the tool doesn't carry them.</summary>
public interface ILocaleBackends
{
    /// <summary>The project's formats, each loaded where it is one the tool doesn't carry, the run can use, and a locale file of the run needs; unavailable with what stops it where the run can't use it; and as given otherwise.</summary>
    /// <param name="project">The project, as the run loaded it.</param>
    /// <param name="formats">The formats the project reads its locale files through.</param>
    /// <param name="isNeeded">Whether a locale file of the run ends with an extension, so a format of that extension is loaded.</param>
    ProjectFormats Load(LoadedProject project, ProjectFormats formats, Func<string, bool> isNeeded);
}
