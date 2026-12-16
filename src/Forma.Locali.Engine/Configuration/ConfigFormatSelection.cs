namespace Forma.Locali.Configuration;

/// <summary>One line of a run's <c>formats</c> entry: a glob matching projects, and the format a project it matches reads its locale files through; the last line matching a project speaks for it.</summary>
/// <param name="Glob">The glob as written.</param>
/// <param name="Name">The format's type's full name, followed by a comma and its assembly's name where written.</param>
/// <param name="NameOffset">The byte the name's opening quote sits at.</param>
public readonly record struct ConfigFormatSelection(string Glob, string Name, int NameOffset);
