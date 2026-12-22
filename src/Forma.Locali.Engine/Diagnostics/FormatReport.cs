namespace Forma.Locali.Diagnostics;

using Forma.Locali.Formats;

/// <summary>A format a run read one project's locale files through in one of the project's readings, or why it read none of them, and the files it read and left unread there.</summary>
/// <param name="Project">The project, by path.</param>
/// <param name="Applications">The applications of the run, by path, whose reading this is, or none where the run reads the project on its own.</param>
/// <param name="Identity">The format's implementation, or null where the run can't tell the reading's formats, or for the files of a pack the reading doesn't reach that no format of the reading reads.</param>
/// <param name="Extension">The extension the format's files end with, with its leading dot, or null where the report has no format.</param>
/// <param name="ResolvedVersion">The version of the format's assembly that the project reading through the format resolves, or null where it resolves none.</param>
/// <param name="LocaliVersion">The version of the format's assembly Locali ran, or null where it ran none.</param>
/// <param name="IsBuiltIn">Whether the run read the files through the tool's own copy of the implementation.</param>
/// <param name="Status">Whether the run reads the files.</param>
/// <param name="Problem">Why the run reads none of the files, in a clause, or null where it reads them through the format.</param>
/// <param name="ReadFiles">Each of the project's locale files of the format the run read, by full path.</param>
/// <param name="UnreadFiles">Each of the project's locale files of the format, or each that may be one, that the run left unread, and each file of the format a locale pack the reading doesn't reach holds for the project, with why.</param>
public sealed record FormatReport(
    string Project,
    IReadOnlyList<string> Applications,
    LocaleFormatIdentity? Identity,
    string? Extension,
    string? ResolvedVersion,
    string? LocaliVersion,
    bool IsBuiltIn,
    ProjectFormatStatus Status,
    string? Problem,
    IReadOnlyList<string> ReadFiles,
    IReadOnlyList<UnreadFile> UnreadFiles)
{
    /// <summary>Whether the run leaves the project's files unread with no diagnostic saying so, which it tells as a notice: the format is the project's own, and the project was restored.</summary>
    public bool IsNotice { get; init; }
}
