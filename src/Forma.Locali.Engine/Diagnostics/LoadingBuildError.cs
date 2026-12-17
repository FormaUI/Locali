namespace Forma.Locali.Diagnostics;

/// <summary>A project whose loading build reported an error, with the first error it reported.</summary>
/// <param name="Project">The project, by full path.</param>
/// <param name="Error">The first error the build loading the project reported.</param>
public sealed record LoadingBuildError(string Project, string Error);
