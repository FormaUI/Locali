namespace Forma.Locali.Formats;

using System.Collections.Concurrent;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;

/// <summary>A backend the run loaded, read and inspected through so that what its code throws leaves the file unread.</summary>
/// <param name="backend">The backend's format, created in its load context.</param>
/// <param name="extension">The extension the backend gives its files, read when it was created.</param>
/// <param name="identity">The format's identity.</param>
/// <param name="isReported">Whether what the backend throws is reported, as it is where the project's core is the version Locali targets.</param>
internal sealed class LocaleBackendFormat(ILocaleFileFormat backend, string extension, LocaleFormatIdentity identity, bool isReported) : ILocaleFileFormat, ILocaleFileInspector
{
    private readonly ILocaleFileInspector _inspector = (ILocaleFileInspector)backend;
    private readonly ConcurrentDictionary<string, string> _readFailures = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public string Extension { get; } = extension;

    /// <summary>The problem reading each file met, keyed by the name it was read under.</summary>
    public IReadOnlyDictionary<string, string> ReadFailures => _readFailures;

    /// <inheritdoc />
    public LocaleFile Read(Stream stream, string fileName, string cultureName)
    {
        try
        {
            return backend.Read(stream, fileName, cultureName);
        }
        catch (LocaleFileException)
        {
            throw;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            var problem = $"reading it throws ({exception.Message})";
            _readFailures.TryAdd(fileName, problem);

            throw new LocaleBackendException(this, problem, exception);
        }
    }

    /// <inheritdoc />
    public LocaleFileInspection Inspect(Stream stream, string fileName, string? cultureName)
    {
        try
        {
            return _inspector.Inspect(stream, fileName, cultureName);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new LocaleBackendException(this, $"inspecting it throws ({exception.Message})", exception);
        }
    }

    /// <summary>The diagnostic for a file the backend failed on, or null where its failures go unreported.</summary>
    /// <param name="path">The file.</param>
    /// <param name="problem">What the backend did.</param>
    public LintingDiagnostic? Diagnose(string path, string problem)
        => isReported
            ? new LintingDiagnostic(path, 1, 1, LintingCodes.UnusableLocaleFormat.DefaultSeverity, LintingCodes.UnusableLocaleFormat, $"'{identity}', the format the file is read through, cannot be used: {problem}, so Locali leaves the file unread.")
            : null;
}
