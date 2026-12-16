namespace Forma.Locali.Formats;

using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>The formats a project reads its locale files through, each file through the one whose extension its name ends with, or why the run can't tell them.</summary>
/// <param name="Formats">Each format the project reads through: those its build gives, or the tool's own; none where the project reads none, or the run can't tell them.</param>
/// <param name="IsKnown">Whether the run knows every format the project reads through.</param>
public sealed record ProjectFormats(IReadOnlyList<ProjectFormat> Formats, bool IsKnown)
{
    /// <summary>Why the run can't tell the project's formats, in a clause, or null where it knows them.</summary>
    public string? Problem { get; init; }

    /// <summary>What loading the formats found wrong, at the project.</summary>
    public IReadOnlyList<LintingDiagnostic> Diagnostics
        => [.. Formats.SelectMany(format => format.Diagnostics)];

    /// <summary>The extensions the project's locale files end with, each with its leading dot, or null where the run can't tell its formats.</summary>
    public IReadOnlyList<string>? Extensions
        => IsKnown ? [.. Formats.Select(format => format.Extension)] : null;

    /// <summary>The formats the run reads files through.</summary>
    public IReadOnlyList<ILocaleFormat> Readable
        => [.. Formats.Select(format => format.Format).OfType<ILocaleFormat>()];

    /// <summary>The format a file is read through: the one whose extension its name ends with, or null where none is.</summary>
    /// <param name="path">The file.</param>
    public ProjectFormat? FormatOf(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        return Formats.Where(format => format.IsFileOf(path)).MaxBy(format => format.Extension.Length);
    }

    /// <summary>Whether a file is certainly one of the project's locale files: the run knows the project's formats, and one of them reads the file.</summary>
    /// <param name="path">The file.</param>
    public bool IsLocaleFile(string path)
        => IsKnown && FormatOf(path) is not null;

    /// <summary>Whether a file may be one of the project's locale files: one of its formats reads the file, or the run can't tell its formats.</summary>
    /// <param name="path">The file.</param>
    public bool MayBeLocaleFile(string path)
        => !IsKnown || FormatOf(path) is not null;
}
