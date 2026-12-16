namespace Forma.Locali.Diagnostics;

/// <summary>A finding a run holds inconclusive, since what it rests on may be otherwise than the run could tell.</summary>
/// <param name="Project">The project, by path, that the finding is held inconclusive in: one whose runtime may define what the finding rests on, or the one it was found for where an unread file may supply what it finds missing.</param>
/// <param name="Diagnostic">The finding, as the run would have reported it.</param>
public sealed record InconclusiveFinding(string Project, LintingDiagnostic Diagnostic)
{
    /// <summary>Why the run holds the finding inconclusive.</summary>
    public InconclusiveReason Reason { get; init; } = InconclusiveReason.UndefinedByRuntime;
}
