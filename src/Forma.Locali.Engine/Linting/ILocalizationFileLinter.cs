namespace Forma.Locali.Linting;

using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>Checks one file.</summary>
public interface ILocalizationFileLinter
{
    /// <summary>What a file reports, which is nothing for JSON that is neither a localization file nor the runtime's config file.</summary>
    /// <param name="filePath">The file to read.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    ValueTask<IReadOnlyList<LintingDiagnostic>> LintAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>What a file reports read through a format, which is nothing for a file that is neither a locale file nor the runtime's config file.</summary>
    /// <param name="filePath">The file to read.</param>
    /// <param name="format">The format the file is read through, the one its project reads its locale files through.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    ValueTask<IReadOnlyList<LintingDiagnostic>> LintAsync(string filePath, ILocaleFormat format, CancellationToken cancellationToken = default);
}
