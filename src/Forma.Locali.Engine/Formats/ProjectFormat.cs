namespace Forma.Locali.Formats;

using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>A format a project reads locale files of one extension through, or why the run reads none of them, and what loading it found wrong.</summary>
/// <param name="Identity">The format's implementation: its type, and the assembly declaring it.</param>
/// <param name="Extension">The extension the format's files end with, with its leading dot.</param>
/// <param name="Format">The format the run reads the files through, or null where it reads none of them.</param>
/// <param name="Status">Whether the run reads the files.</param>
/// <param name="IsBuiltIn">Whether the files are read through the tool's own copy of the implementation.</param>
public sealed record ProjectFormat(LocaleFormatIdentity Identity, string Extension, ILocaleFormat? Format, ProjectFormatStatus Status, bool IsBuiltIn)
{
    /// <summary>What loading the format found wrong, at the project.</summary>
    public IReadOnlyList<LintingDiagnostic> Diagnostics { get; init; } = [];

    /// <summary>Why the run reads none of the format's files, in a clause, or null where it reads them.</summary>
    public string? Problem { get; init; }

    /// <summary>Whether a file is one of the format's: its name ends with the format's extension as written, as the build that embeds it compares them.</summary>
    /// <param name="path">The file.</param>
    public bool IsFileOf(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var fileName = Path.GetFileName(path);

        return fileName.Length > Extension.Length && fileName.EndsWith(Extension, StringComparison.Ordinal);
    }
}
