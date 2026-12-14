namespace Forma.Locali.Projects;

/// <summary>The runtime's localization core a project compiles against, as its build resolved it.</summary>
/// <param name="Source">How the project reaches it.</param>
/// <param name="Version">The version the package carries, or the project or the assembly declares, or null where none can be read.</param>
public sealed record LocalizationRuntimeReference(LocalizationRuntimeSource Source, string? Version);
