namespace Forma.Locali.Reporting;

using System.Text.Json;

using Forma.Locali.Diagnostics;

/// <summary>The format one reading of a project read its locale files through, or why it read none, as the JSON report carries it.</summary>
/// <param name="Applications">The applications of the run, by path, whose reading this is, empty where the run reads the project on its own.</param>
/// <param name="Extensions">The extensions the project's locale files may end with, or null where the run can't see the format.</param>
/// <param name="Type">The format's type, or null where the run can't tell which format.</param>
/// <param name="Assembly">The assembly declaring the format's type, or null where the run can't tell which format.</param>
/// <param name="Version">The version of the format's assembly that the project choosing the format resolves, or null where it resolves none.</param>
/// <param name="LocaliVersion">The version of the format's assembly Locali ran, or null where it ran none.</param>
/// <param name="BuiltIn">Whether the files were read through the tool's own copy of the format.</param>
/// <param name="Selection">How the format was chosen: <c>default</c>, <c>discovered</c>, <c>configured</c> or <c>none</c>.</param>
/// <param name="Status">Whether the run reads the files: <c>available</c>, <c>ambiguous</c>, <c>unseen</c> or <c>unavailable</c>.</param>
/// <param name="Problem">Why the run reads none of the files, or null where it reads them.</param>
/// <param name="Notice">Whether the run leaves the files unread with no diagnostic saying so.</param>
/// <param name="ReadFiles">Each of the project's locale files the run read.</param>
/// <param name="UnreadFiles">Each of the project's locale files, or each that may be one, that the run left unread, and each file a locale pack the reading doesn't reach holds for the project, with why.</param>
public sealed record FormatReadingEntry(
    IReadOnlyList<string> Applications,
    IReadOnlyList<string>? Extensions,
    string? Type,
    string? Assembly,
    string? Version,
    string? LocaliVersion,
    bool BuiltIn,
    string Selection,
    string Status,
    string? Problem,
    bool Notice,
    IReadOnlyList<string> ReadFiles,
    IReadOnlyList<UnreadFile> UnreadFiles)
{
    /// <summary>Reads an entry off one reading's format.</summary>
    /// <param name="report">How the reading read the project's files.</param>
    public static FormatReadingEntry From(FormatReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        return new FormatReadingEntry(
            report.Applications,
            report.Extensions,
            report.Identity?.TypeName,
            report.Identity?.AssemblyName,
            report.ResolvedVersion,
            report.LocaliVersion,
            report.IsBuiltIn,
            JsonNamingPolicy.CamelCase.ConvertName(report.Selection.ToString()),
            JsonNamingPolicy.CamelCase.ConvertName(report.Status.ToString()),
            report.Problem,
            report.IsNotice,
            report.ReadFiles,
            report.UnreadFiles);
    }
}
