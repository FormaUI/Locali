namespace Forma.Locali.Configuration;

using Forma.Locali.Diagnostics;

/// <summary>The format a run's configuration chooses for a project's files of one extension, and where the choice is written.</summary>
/// <param name="Extension">The extension the choice is for, with its leading dot.</param>
/// <param name="Name">The format's type's full name, followed by a comma and its assembly's name where written.</param>
/// <param name="Path">The configuration file.</param>
/// <param name="Line">The line the name sits on, from 1.</param>
/// <param name="Column">The column the name starts at, from 1.</param>
public sealed record LocaleFormatSelection(string Extension, string Name, string Path, int Line, int Column)
{
    /// <summary>A diagnostic pointing at the choice.</summary>
    /// <param name="code">The rule the diagnostic is reported under.</param>
    /// <param name="message">What is wrong, in a sentence.</param>
    public LintingDiagnostic Diagnose(LintingCode code, string message)
    {
        ArgumentNullException.ThrowIfNull(code);

        return new LintingDiagnostic(Path, Line, Column, code.DefaultSeverity, code, message);
    }
}
