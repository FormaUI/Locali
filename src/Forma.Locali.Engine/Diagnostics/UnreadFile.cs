namespace Forma.Locali.Diagnostics;

/// <summary>A locale file a run left unread.</summary>
/// <param name="Path">The file, by full path.</param>
/// <param name="Reason">Why the run left it unread, in a clause.</param>
public sealed record UnreadFile(string Path, string Reason);
