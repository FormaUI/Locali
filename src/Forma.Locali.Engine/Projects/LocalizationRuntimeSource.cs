namespace Forma.Locali.Projects;

/// <summary>How a project reaches the runtime's localization core.</summary>
public enum LocalizationRuntimeSource
{
    /// <summary>A package the restore resolved.</summary>
    Package,

    /// <summary>A project built from source.</summary>
    Project,

    /// <summary>An assembly the project names by its path.</summary>
    Assembly,
}
