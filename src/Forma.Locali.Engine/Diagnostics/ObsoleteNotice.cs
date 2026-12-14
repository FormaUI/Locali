namespace Forma.Locali.Diagnostics;

/// <summary>A line of a linting configuration naming something Locali has retired, which changes nothing a run does.</summary>
/// <param name="Path">The configuration's file.</param>
/// <param name="Line">The one-based line of what it names.</param>
/// <param name="Column">The one-based column of what it names.</param>
/// <param name="Message">What it names, and that Locali has retired it.</param>
public sealed record ObsoleteNotice(string Path, int Line, int Column, string Message);
