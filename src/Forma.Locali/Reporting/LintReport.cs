namespace Forma.Locali.Reporting;

using Forma.Locali.Diagnostics;

/// <summary>The JSON report a run writes.</summary>
/// <param name="FileCount">How many files the run read.</param>
/// <param name="DiagnosticCount">How many diagnostics the run produced.</param>
/// <param name="SuppressedCount">How many diagnostics were left out, whether by severity or by a file's own configuration.</param>
/// <param name="IgnoredCount">How many of those a file's own configuration left out, rather than the severity.</param>
/// <param name="Diagnostics">The diagnostics themselves.</param>
/// <param name="Coverage">How far the run checked the lookups writing their keys.</param>
/// <param name="ReferencesReadFromBuiltAssembly">Each referenced project, by path, the run read from the assembly its build wrote, its reference assembly missing.</param>
/// <param name="ReferencesCompiledFromSource">Each referenced project, by path, the run compiled from source, no assembly of its build being on disk.</param>
public sealed record LintReport(
    int FileCount,
    int DiagnosticCount,
    int SuppressedCount,
    int IgnoredCount,
    IReadOnlyList<LintReportEntry> Diagnostics,
    LookupCoverage Coverage,
    IReadOnlyList<string> ReferencesReadFromBuiltAssembly,
    IReadOnlyList<string> ReferencesCompiledFromSource);
