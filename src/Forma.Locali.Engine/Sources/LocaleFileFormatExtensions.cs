namespace Forma.Locali.Sources;

using Forma.Framework.Localization.Files;

/// <summary>Finds the format a locale file is read through among several, as the runtime's sources do.</summary>
public static class LocaleFileFormatExtensions
{
    /// <summary>The format whose extension a name ends with, as the runtime compares names, or null where it ends with none.</summary>
    /// <param name="formats">The formats, no two claiming the same files.</param>
    /// <param name="name">The file's name, or its path.</param>
    public static ILocaleFileFormat? FormatOf(this IReadOnlyList<ILocaleFileFormat> formats, string name)
    {
        ArgumentNullException.ThrowIfNull(formats);
        ArgumentNullException.ThrowIfNull(name);

        foreach (var format in formats)
        {
            if (name.Length > format.Extension.Length && name.EndsWith(format.Extension, StringComparison.Ordinal))
            {
                return format;
            }
        }

        return null;
    }
}
