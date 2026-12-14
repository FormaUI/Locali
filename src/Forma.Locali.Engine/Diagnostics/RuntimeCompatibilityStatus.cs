namespace Forma.Locali.Diagnostics;

/// <summary>How the runtime's localization core a project compiles against stands to the one Locali targets.</summary>
public enum RuntimeCompatibilityStatus
{
    /// <summary>A package of the version Locali targets.</summary>
    Matched,

    /// <summary>A package of another version.</summary>
    Mismatched,

    /// <summary>A project built from source or an assembly named by its path, whose code Locali cannot hold to the version it targets.</summary>
    Unverified,
}
