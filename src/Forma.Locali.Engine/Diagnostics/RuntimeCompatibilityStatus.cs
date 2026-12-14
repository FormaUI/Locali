namespace Forma.Locali.Diagnostics;

/// <summary>How the runtime's localization core a project compiles against stands to the one Locali targets.</summary>
public enum RuntimeCompatibilityStatus
{
    /// <summary>A package of the version Locali targets.</summary>
    Matched,

    /// <summary>A package of another version, which LOC0030 reports where the run requires the match.</summary>
    Mismatched,

    /// <summary>A project built from source, an assembly named by its path, or a package whose version cannot be read, which Locali cannot hold to the version it targets.</summary>
    Unverified,
}
