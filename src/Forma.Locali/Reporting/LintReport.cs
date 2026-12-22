namespace Forma.Locali.Reporting;

using Forma.Locali.Diagnostics;

/// <summary>The JSON report a run writes.</summary>
/// <param name="FileCount">How many files the run read.</param>
/// <param name="DiagnosticCount">How many diagnostics the run produced.</param>
/// <param name="SuppressedCount">How many diagnostics were left out, whether by severity or by a file's own configuration.</param>
/// <param name="IgnoredCount">How many of those a file's own configuration left out, rather than the severity.</param>
/// <param name="InconclusiveCount">How many findings the run holds inconclusive, each counted once: those resting on what Locali's runtime does not define in a project on another version, and those saying something is missing that a locale file the run left unread may supply.</param>
/// <param name="Diagnostics">The diagnostics themselves.</param>
/// <param name="Obsolete">Each place the linting configuration names something Locali has retired.</param>
/// <param name="Coverage">How far the run checked the lookups writing their keys.</param>
/// <param name="ReferencesReadFromBuiltAssembly">Each referenced project, by path, the run read from the assembly its build wrote, its reference assembly missing.</param>
/// <param name="ReferencesCompiledFromSource">Each referenced project, by path, the run compiled from source, no assembly of its build being on disk.</param>
/// <param name="ProjectsWithUnreadCode">Each project of the run, by path, whose code the run doesn't read, so none of its lookups is found or checked.</param>
/// <param name="LoadingBuildErrors">Each project of the run whose loading build reported an error or left out a reference, with the first error or else the first reference left out.</param>
/// <param name="LocalizationRuntime">The version of the Forma release whose localization runtime Locali targets.</param>
/// <param name="LocalizationPackages">The version of each package of the runtime Locali bundles that Locali targets, by package id, the core first.</param>
/// <param name="RuntimeCompatibility">The packages of the runtime each project of the run compiles against, how they stand to the versions Locali targets, and what the run holds inconclusive in the project.</param>
/// <param name="Formats">The formats each project's locale files were read through, the files read and left unread, and what the run holds inconclusive in the project for an unread file.</param>
public sealed record LintReport(
    int FileCount,
    int DiagnosticCount,
    int SuppressedCount,
    int IgnoredCount,
    int InconclusiveCount,
    IReadOnlyList<LintReportEntry> Diagnostics,
    IReadOnlyList<ObsoleteNotice> Obsolete,
    LookupCoverage Coverage,
    IReadOnlyList<string> ReferencesReadFromBuiltAssembly,
    IReadOnlyList<string> ReferencesCompiledFromSource,
    IReadOnlyList<string> ProjectsWithUnreadCode,
    IReadOnlyList<LoadingBuildError> LoadingBuildErrors,
    string LocalizationRuntime,
    IReadOnlyDictionary<string, string> LocalizationPackages,
    IReadOnlyList<RuntimeCompatibilityEntry> RuntimeCompatibility,
    IReadOnlyList<ProjectFormatsEntry> Formats);
