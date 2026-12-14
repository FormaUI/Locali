namespace Forma.Locali.Documents;

using Forma.Framework.Localization.Files;

/// <summary>A format locale files are written in, which the runtime reads and the file rules inspect through one parser.</summary>
public interface ILocaleFormat
{
    /// <summary>The runtime's own format, whose extension names the files written in it.</summary>
    ILocaleFileFormat RuntimeFormat { get; }

    /// <summary>Inspects a file through the runtime's parser, keeping it as written with what the format finds wrong with it.</summary>
    /// <param name="path">The file the content was read from.</param>
    /// <param name="content">The file's bytes.</param>
    /// <param name="culture">The culture the file's name gives it, or null where its name gives none, which leaves the culture it declares unchecked.</param>
    LocalizationDocument Inspect(string path, byte[] content, string? culture);
}
