namespace Forma.Locali.Diagnostics;

/// <summary>How far a run can analyse a project, by the version of the runtime's localization core it takes.</summary>
public enum RuntimeAnalysis
{
    /// <summary>The project takes the version Locali targets, so every finding is reported.</summary>
    Full,

    /// <summary>The project takes another version, or one that cannot be read, so a finding resting on what Locali's runtime does not define is inconclusive.</summary>
    Partial,
}
