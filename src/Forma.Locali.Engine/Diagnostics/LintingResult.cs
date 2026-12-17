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

    /// <summary>Each project of the run, by path, whose code the run doesn't read, since Locali reads no code of its language or its build never reached its compiler, so none of its lookups is found or checked.</summary>
    public IReadOnlyList<string> ProjectsWithUnreadCode { get; init; } = [];

    /// <summary>Each project of the run whose loading build reported an error or left out a reference, with the first error or else the first reference left out, ordered by project, a project loaded without its restore output left to LOC0216.</summary>
    public IReadOnlyList<LoadingBuildError> LoadingBuildErrors { get; init; } = [];

    /// <summary>The runtime's localization core each project of the run compiles against and how it stands to the one Locali targets, ordered by project, a project compiling against none left out.</summary>
    public IReadOnlyList<RuntimeCompatibility> RuntimeCompatibility { get; init; } = [];

    /// <summary>Each finding the run holds inconclusive, with why, ordered by project and then by file and position: one resting on what the runtime Locali targets does not define, under each project on another version reading its file, and one saying something is missing that a locale file the run left unread may supply, under the project it was found for.</summary>
    public IReadOnlyList<InconclusiveFinding> Inconclusive { get; init; } = [];

    /// <summary>The format the run read each project's locale files through in each of its readings, or why it read none, with the files it read and left unread, ordered by project.</summary>
    public IReadOnlyList<FormatReport> Formats { get; init; } = [];

    /// <summary>Each place the linting configuration names something Locali has retired, ordered as the file writes them.</summary>
    public IReadOnlyList<ObsoleteNotice> Obsolete { get; init; } = [];

    /// <summary>How many diagnostics in total were left out, whether by severity or by a file's own configuration.</summary>
    public int SuppressedCount
        => Suppressed.Sum(rule => rule.Count);

    /// <summary>Each finding the run holds inconclusive, once however many projects read its file, ordered by file and then by position.</summary>
    public IReadOnlyList<LintingDiagnostic> InconclusiveFindings
        => [.. Inconclusive.Select(finding => finding.Diagnostic).Distinct().OrderBy(diagnostic => diagnostic.Path, StringComparer.Ordinal).ThenBy(diagnostic => diagnostic.Line).ThenBy(diagnostic => diagnostic.Column)];
}
