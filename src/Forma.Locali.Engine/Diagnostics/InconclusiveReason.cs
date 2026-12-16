namespace Forma.Locali.Diagnostics;

/// <summary>Why a run holds a finding inconclusive.</summary>
public enum InconclusiveReason
{
    /// <summary>The finding rests on what the runtime Locali targets does not define, in a project on another version of it, which may define it.</summary>
    UndefinedByRuntime,

    /// <summary>The finding says an entry or a type's localization is missing where a locale file the run left unread may supply it.</summary>
    UnreadFiles,
}
