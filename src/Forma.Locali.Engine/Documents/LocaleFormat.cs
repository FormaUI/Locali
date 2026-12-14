namespace Forma.Locali.Documents;

using Forma.Framework.Localization.Files;

/// <summary>Locale files in the format the host supplies, inspected through the runtime's own parser for it.</summary>
/// <param name="runtimeFormat">The runtime's format, which inspects the files it reads.</param>
public sealed class LocaleFormat(ILocaleFileFormat runtimeFormat) : ILocaleFormat
{
    private readonly ILocaleFileInspector _inspector = RequireInspector(runtimeFormat);

    /// <inheritdoc />
    public ILocaleFileFormat RuntimeFormat { get; } = runtimeFormat;

    /// <inheritdoc />
    public LocalizationDocument Inspect(string path, byte[] content, string? culture)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(content);

        using var stream = new MemoryStream(content, writable: false);

        return new LocalizationDocument(path, culture, _inspector.Inspect(stream, Path.GetFileName(path), culture));
    }

    private static ILocaleFileInspector RequireInspector(ILocaleFileFormat runtimeFormat)
    {
        ArgumentNullException.ThrowIfNull(runtimeFormat);

        return runtimeFormat as ILocaleFileInspector
            ?? throw new ArgumentException($"The runtime's format for '{runtimeFormat.Extension}' files does not inspect them.", nameof(runtimeFormat));
    }
}
