namespace Forma.Locali.Documents;

using Forma.Framework.Localization.Files;

/// <summary>One entry of a localization file, with the section it sits in and where it is written.</summary>
/// <param name="Section">The sections above the entry joined by dots, or empty for an entry at the file's top level.</param>
/// <param name="Name">The name the entry is written under, as the format decodes it.</param>
/// <param name="Value">The entry's text, or null where the file gives it a null or a value that isn't text.</param>
/// <param name="Kind">The kind of value the file gives the entry.</param>
/// <param name="NamePosition">Where the entry's name is written.</param>
/// <param name="ValuePosition">Where the entry's value is written.</param>
/// <param name="PropertyIndex">The position, counted from zero, of the top-level property the entry sits under.</param>
public readonly record struct LocalizationEntry(string Section, string Name, string? Value, LocaleFileValueKind Kind, LocaleFilePosition NamePosition, LocaleFilePosition ValuePosition, int PropertyIndex)
{
    /// <summary>Whether the entry sits at the file's top level rather than inside a section.</summary>
    public bool IsTopLevel
        => Section.Length == 0;

    /// <summary>Whether the entry is given text or a null, the values the runtime reads.</summary>
    public bool IsText
        => Kind is LocaleFileValueKind.Text or LocaleFileValueKind.Null;
}
