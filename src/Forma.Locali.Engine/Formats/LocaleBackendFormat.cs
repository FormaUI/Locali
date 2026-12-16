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
    private readonly ConcurrentDictionary<string, (string Problem, string CultureName)> _readFailures = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public string Extension { get; } = extension;

    /// <summary>The backend's own type, as its load context bound it.</summary>
    public Type BackendType { get; } = backend.GetType();

    /// <summary>The problem reading each file met and the culture it was read for, keyed by the name it was read under.</summary>
    public IReadOnlyDictionary<string, (string Problem, string CultureName)> ReadFailures => _readFailures;

    /// <inheritdoc />
    public LocaleFile Read(Stream stream, string fileName, string cultureName)
    {
        LocaleFile file;
        try
        {
            file = backend.Read(stream, fileName, cultureName);
        }
        catch (LocaleFileException)
        {
            throw;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            var problem = $"reading it throws ({exception.Message})";
            _readFailures.TryAdd(fileName, (problem, cultureName));

            throw new LocaleBackendException(this, problem, exception);
        }

        // A file the backend returns is read whole, so one without its root is a failure, as a throw is.
        if (file is { Root: null })
        {
            const string Problem = "reading it returns a file without its root";
            _readFailures.TryAdd(fileName, (Problem, cultureName));

            throw new LocaleBackendException(this, Problem);
        }

        return file;
    }

    /// <inheritdoc />
    public LocaleFileInspection Inspect(Stream stream, string fileName, string? cultureName)
    {
        LocaleFileInspection? inspection;
        try
        {
            inspection = _inspector.Inspect(stream, fileName, cultureName);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw new LocaleBackendException(this, $"inspecting it throws ({exception.Message})", exception);
        }

        return inspection switch
        {
            null => throw new LocaleBackendException(this, "inspecting it returns no inspection"),
            { Members: null } or { Findings: null } => throw new LocaleBackendException(this, "inspecting it returns an inspection without its members or its findings"),
            _ => inspection,
        };
    }

    /// <summary>The diagnostic for a file the backend failed on, or null where its failures go unreported.</summary>
    /// <param name="path">The file.</param>
    /// <param name="problem">What the backend did.</param>
    public LintingDiagnostic? Diagnose(string path, string problem)
        => isReported
            ? new LintingDiagnostic(path, 1, 1, LintingCodes.UnusableLocaleFormat.DefaultSeverity, LintingCodes.UnusableLocaleFormat, $"'{identity}', the format the file is read through, cannot be used: {problem}, so Locali leaves the file unread.")
            : null;
}
