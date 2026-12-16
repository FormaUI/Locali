namespace Forma.Locali.Sources;

using System.Globalization;

/// <summary>A locale file the run left unread, which may hold any entry for the types of the assembly it localizes.</summary>
/// <param name="Path">The file, as a full path.</param>
/// <param name="AssemblyName">The assembly whose types the file localizes: its project's, or the one a locale pack's file names.</param>
/// <param name="Culture">The culture the file's name gives it, or null where the run can't read its name.</param>
public sealed record UnreadLocaleFile(string Path, string AssemblyName, CultureInfo? Culture);
