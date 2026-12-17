namespace Forma.Locali.Diagnostics;

/// <summary>A project whose loading build reported an error or left out a reference, with the first error, or else the first reference left out.</summary>
/// <param name="Project">The project, by full path.</param>
/// <param name="Error">The first error the build loading the project reported, or where it reported none, the warning with which it first left out a reference.</param>
public sealed record LoadingBuildError(string Project, string Error);
