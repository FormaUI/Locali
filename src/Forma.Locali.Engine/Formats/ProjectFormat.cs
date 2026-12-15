namespace Forma.Locali.Formats;

using Forma.Locali.Documents;

/// <summary>The format a project reads its files of one extension through, or why the run reads none of them.</summary>
/// <param name="Extension">The extension, with its leading dot.</param>
/// <param name="Identity">The implementation read through, or null where the project resolves two and none was chosen.</param>
/// <param name="Format">The format the run reads the files through, or null where it reads none of them.</param>
/// <param name="Status">Whether the run reads the files.</param>
/// <param name="IsBuiltIn">Whether the files are read through the tool's own copy of the implementation.</param>
/// <param name="IsConfigured">Whether the run's configuration chose the implementation.</param>
public sealed record ProjectFormat(string Extension, LocaleFormatIdentity? Identity, ILocaleFormat? Format, ProjectFormatStatus Status, bool IsBuiltIn, bool IsConfigured)
{
    /// <summary>Every implementation the project resolves for the extension.</summary>
    public IReadOnlyList<LocaleFormatIdentity> Candidates { get; init; } = [];
}
