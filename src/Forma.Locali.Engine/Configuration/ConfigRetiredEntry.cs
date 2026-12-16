namespace Forma.Locali.Configuration;

/// <summary>An entry of a run's configuration that this linter has retired, which applies to nothing.</summary>
/// <param name="Name">The entry's name as written.</param>
/// <param name="Offset">The byte the name's opening quote sits at.</param>
public readonly record struct ConfigRetiredEntry(string Name, int Offset);
