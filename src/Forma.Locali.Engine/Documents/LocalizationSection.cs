namespace Forma.Locali.Documents;

/// <summary>One section of a localization file, an object written under a key, with the sections above it and where its key sits in the text.</summary>
/// <param name="Section">The sections above the section joined by dots, or empty for a section at the file's top level.</param>
/// <param name="Name">The key the section is written under.</param>
/// <param name="NameOffset">The byte the key's opening quote sits at.</param>
public readonly record struct LocalizationSection(string Section, string Name, int NameOffset);
