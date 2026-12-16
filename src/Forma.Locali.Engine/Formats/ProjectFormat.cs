namespace Forma.Locali.Formats;

using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>The format a project reads its locale files through, or why the run reads none of them, and what choosing it found wrong.</summary>
/// <param name="Identity">The implementation the project reads through, or null where the run can't tell which.</param>
/// <param name="Extensions">The extensions the project's locale files may end with, each with its leading dot: its format's, or each its references declare for the formats it may read through; null where the run can't see its format.</param>
/// <param name="Format">The format the run reads the files through, or null where it reads none of them.</param>
/// <param name="Status">Whether the run reads the files.</param>
/// <param name="IsBuiltIn">Whether the files are read through the tool's own copy of the implementation.</param>
/// <param name="IsConfigured">Whether the run's configuration chose the format.</param>
public sealed record ProjectFormat(LocaleFormatIdentity? Identity, IReadOnlyList<string>? Extensions, ILocaleFormat? Format, ProjectFormatStatus Status, bool IsBuiltIn, bool IsConfigured)
{
    /// <summary>Every format the run sees the project resolve, each implementation once.</summary>
    public IReadOnlyList<LocaleFormatIdentity> Candidates { get; init; } = [];

    /// <summary>What choosing the format found wrong, at the project or at the configuration's choice.</summary>
    public IReadOnlyList<LintingDiagnostic> Diagnostics { get; init; } = [];

    /// <summary>Why the run reads none of the project's files, in a clause, or null where it reads them.</summary>
    public string? Problem { get; init; }

    /// <summary>Whether a file is certainly one of the project's locale files: its name ends with each extension they may end with.</summary>
    /// <param name="path">The file.</param>
    public bool IsLocaleFile(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var fileName = Path.GetFileName(path);

        return Extensions is { Count: > 0 } extensions && extensions.All(extension => fileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Whether a file may be one of the project's locale files: its name ends with an extension they may end with, or the run can't see the project's format.</summary>
    /// <param name="path">The file.</param>
    public bool MayBeLocaleFile(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var fileName = Path.GetFileName(path);

        return Extensions is not { } extensions || extensions.Any(extension => fileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
    }
}
