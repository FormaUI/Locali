namespace Forma.Locali.Tests.Support.Reporting;

/// <summary>Builds what a run finds of a project's packages of the runtime, read off them as a run reads them.</summary>
public static class RuntimeCompatibilityTestFactory
{
    /// <summary>A project compiling against the core as given, and against each other package listed.</summary>
    /// <param name="project">The project, by path.</param>
    /// <param name="source">How the project reaches the core.</param>
    /// <param name="version">The version of the core it resolves, or null where none can be read.</param>
    /// <param name="packages">Each other package of the runtime it compiles against, by package id.</param>
    public static RuntimeCompatibility Of(string project, LocalizationRuntimeSource source, string? version, IReadOnlyDictionary<string, LocalizationRuntimeReference>? packages = null)
        => RuntimeCompatibility.Of(project, new(source, version), packages ?? new Dictionary<string, LocalizationRuntimeReference>());
}
