namespace Forma.Locali.Diagnostics;

/// <summary>A finding a run holds inconclusive in a project on another version of the runtime, since it rests on what the runtime Locali targets does not define.</summary>
/// <param name="Project">The project, by path, whose runtime may define what the finding rests on.</param>
/// <param name="Diagnostic">The finding, as the run would have reported it.</param>
public sealed record InconclusiveFinding(string Project, LintingDiagnostic Diagnostic);
