namespace Forma.Locali.Reporting;

using Forma.Locali.Diagnostics;

/// <summary>The formats one project's locale files were read through, as the JSON report carries them.</summary>
/// <param name="Project">The project, by path.</param>
/// <param name="Readings">Each format each of the project's readings read its files through, or why it read none, with the files it read and left unread.</param>
/// <param name="Inconclusive">Each finding the run holds inconclusive in the project, since a locale file the run left unread may supply what it finds missing.</param>
public sealed record ProjectFormatsEntry(string Project, IReadOnlyList<FormatReadingEntry> Readings, IReadOnlyList<LintReportEntry> Inconclusive)
{
    /// <summary>Reads an entry off the readings of a project.</summary>
    /// <param name="project">The project, by path.</param>
    /// <param name="reports">Each format each of the project's readings read its files through.</param>
    /// <param name="inconclusiveFindings">Each finding the run holds inconclusive in the project for an unread file.</param>
    public static ProjectFormatsEntry From(string project, IEnumerable<FormatReport> reports, IEnumerable<LintingDiagnostic> inconclusiveFindings)
    {
        ArgumentException.ThrowIfNullOrEmpty(project);
        ArgumentNullException.ThrowIfNull(reports);
        ArgumentNullException.ThrowIfNull(inconclusiveFindings);

        return new ProjectFormatsEntry(project, [.. reports.Select(FormatReadingEntry.From)], [.. inconclusiveFindings.Select(LintReportEntry.From)]);
    }
}
