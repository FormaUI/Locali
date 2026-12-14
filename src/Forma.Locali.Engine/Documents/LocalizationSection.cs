namespace Forma.Locali.Documents;

using Forma.Framework.Localization.Files;

/// <summary>One section of a localization file, with the sections above it and where its name is written.</summary>
/// <param name="Section">The sections above the section joined by dots, or empty for a section at the file's top level.</param>
/// <param name="Name">The name the section is written under, as the format decodes it.</param>
/// <param name="NamePosition">Where the section's name is written.</param>
public readonly record struct LocalizationSection(string Section, string Name, LocaleFilePosition NamePosition);
