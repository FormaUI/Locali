namespace Forma.Locali.Formats;

using Forma.Locali.Diagnostics;

/// <summary>The formats a project reads its locale files through, one for each extension, and what choosing them found wrong.</summary>
/// <param name="formats">The project's formats, one for each extension.</param>
/// <param name="diagnostics">What choosing them found wrong, at the project or at the configuration's choice.</param>
public sealed class ProjectFormats(IReadOnlyList<ProjectFormat> formats, IReadOnlyList<LintingDiagnostic> diagnostics)
{
    /// <summary>The project's formats, one for each extension.</summary>
    public IReadOnlyList<ProjectFormat> Formats { get; } = formats ?? throw new ArgumentNullException(nameof(formats));

    /// <summary>What choosing the formats found wrong.</summary>
    public IReadOnlyList<LintingDiagnostic> Diagnostics { get; } = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));

    /// <summary>Whether the run reads the files of every format the project resolves, so no entry of the project's sits in a file it leaves unread.</summary>
    public bool IsEveryFormatRead
        => Formats.All(format => format.Format is not null);

    /// <summary>The formats the project reads a file through, each whose extension ends the file's name, none where the file is no locale file to it.</summary>
    /// <param name="path">The file.</param>
    public IReadOnlyList<ProjectFormat> Reading(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var fileName = Path.GetFileName(path);

        return [.. Formats.Where(format => fileName.EndsWith(format.Extension, StringComparison.OrdinalIgnoreCase))];
    }
}
