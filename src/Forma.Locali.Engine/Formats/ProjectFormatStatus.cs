namespace Forma.Locali.Formats;

/// <summary>Whether a run reads a project's locale files, and why not where it doesn't.</summary>
public enum ProjectFormatStatus
{
    /// <summary>The run reads the files through the format.</summary>
    Available,

    /// <summary>The project resolves two formats and its configuration chooses neither, so the run can't tell which one its application registers.</summary>
    Ambiguous,

    /// <summary>The run can't see every format the project resolves, as one of a package it didn't restore, and its configuration chooses none the run sees.</summary>
    Unseen,

    /// <summary>The format is one the tool doesn't carry, which the run loads before reading through it.</summary>
    NotCarried,

    /// <summary>The format is one the tool doesn't carry and the run can't use: its runtime assembly isn't on disk, it can't be used, or the project takes another version of the core.</summary>
    Unavailable,
}
