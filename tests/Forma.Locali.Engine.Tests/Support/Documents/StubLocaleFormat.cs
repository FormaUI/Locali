namespace Forma.Locali.Tests.Support.Documents;

using Forma.Framework.Localization.Files;
using Forma.Locali.Documents;

/// <summary>A locale format known only by its extension, which reads no file and inspects none, so a test can tell which files a run takes for locale files.</summary>
/// <param name="extension">The extension the format's files carry, with its leading dot.</param>
public sealed class StubLocaleFormat(string extension) : ILocaleFormat, ILocaleFileFormat
{
    /// <inheritdoc />
    public ILocaleFileFormat RuntimeFormat
        => this;

    /// <inheritdoc />
    public string Extension { get; } = extension;

    /// <inheritdoc />
    public LocaleFile Read(Stream stream, string fileName, string cultureName)
        => throw new LocaleFileException($"'{fileName}' is not read by a stub format.");

    /// <inheritdoc />
    public LocalizationDocument Inspect(string path, byte[] content, string? culture)
    {
        var refusal = new LocaleFileFinding("Stub.Unread", LocaleFileFindingKind.Unreadable, RefusesFile: true, $"'{Path.GetFileName(path)}' is not read by a stub format.", default);

        return new LocalizationDocument(path, culture, new LocaleFileInspection([], [refusal], IsComplete: false, LocaleFileAcceptance.Refused, File: null));
    }
}
