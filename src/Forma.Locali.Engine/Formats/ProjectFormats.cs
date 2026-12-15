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

    /// <summary>The format the project reads a file of an extension through, or null where the extension is none of the project's, so such a file is no locale file to it.</summary>
    /// <param name="extension">The extension, with its leading dot.</param>
    public ProjectFormat? For(string extension)
    {
        ArgumentNullException.ThrowIfNull(extension);

        return Formats.FirstOrDefault(format => format.Extension.Equals(extension, StringComparison.OrdinalIgnoreCase));
    }
}
