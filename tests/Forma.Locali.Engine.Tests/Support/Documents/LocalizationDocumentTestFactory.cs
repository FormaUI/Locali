namespace Forma.Locali.Tests.Support.Documents;

using System.Text;

using Forma.Framework.Localization.Files;
using Forma.Locali.Documents;

/// <summary>Builds documents out of file text, so a test can lint without touching disk.</summary>
public static class LocalizationDocumentTestFactory
{
    /// <summary>The document the content inspects to, under the culture the name gives it.</summary>
    /// <param name="name">The file name the document carries.</param>
    /// <param name="content">The file's text.</param>
    public static LocalizationDocument Read(string name, string content)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentException.ThrowIfNullOrEmpty(content);

        var culture = LocalizationFileName.Read(Path.GetFileName(name), LocaleFormatTestFactory.Json.RuntimeFormat.Extension, LocaleConfig.DefaultLocalesDir)?.Culture;

        return LocaleFormatTestFactory.Json.Inspect(name, Encoding.UTF8.GetBytes(content), culture);
    }
}
