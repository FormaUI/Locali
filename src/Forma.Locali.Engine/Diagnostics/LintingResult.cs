namespace Forma.Locali.Diagnostics;

/// <summary>What a run looked at and what it found.</summary>
/// <param name="Diagnostics">Every diagnostic the run reports, ordered by file and then by position.</param>
/// <param name="FileCount">How many files the run read.</param>
/// <param name="Suppressed">What each rule contributed below the severity the run reports at, or that a file's own configuration left out, ordered by code.</param>
/// <param name="IgnoredCount">How many of the suppressed diagnostics the linting configuration left out, rather than the severity.</param>
public sealed record LintingResult(
    IReadOnlyList<LintingDiagnostic> Diagnostics,
    int FileCount,
    IReadOnlyList<SuppressedRule> Suppressed,
    int IgnoredCount)
{
    /// <summary>How far the run checked the lookups writing their keys in the files it linted.</summary>
    public LookupCoverage Coverage { get; init; } = LookupCoverage.None;

    /// <summary>Each referenced project, by path, the run read from the assembly its build wrote, its reference assembly missing.</summary>
    public IReadOnlyList<string> ReferencesReadFromBuiltAssembly { get; init; } = [];

    /// <summary>Each referenced project, by path, the run compiled from source, no assembly of its build being on disk.</summary>
    public IReadOnlyList<string> ReferencesCompiledFromSource { get; init; } = [];

    /// <summary>The runtime's localization core each project of the run compiles against and how it stands to the one Locali targets, ordered by project, a project compiling against none left out.</summary>
    public IReadOnlyList<RuntimeCompatibility> RuntimeCompatibility { get; init; } = [];

    /// <summary>How many diagnostics in total were left out, whether by severity or by a file's own configuration.</summary>
    public int SuppressedCount
        => Suppressed.Sum(rule => rule.Count);
}
