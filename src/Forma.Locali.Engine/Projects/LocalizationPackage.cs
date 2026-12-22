namespace Forma.Locali.Projects;

/// <summary>A package of Forma's localization runtime Locali bundles.</summary>
/// <param name="Id">The package's id.</param>
/// <param name="AssemblyFileName">The file name of the assembly it ships, which a project's reference to it carries.</param>
public sealed record LocalizationPackage(string Id, string AssemblyFileName);
