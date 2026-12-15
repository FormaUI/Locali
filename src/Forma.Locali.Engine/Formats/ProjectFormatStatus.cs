namespace Forma.Locali.Formats;

/// <summary>Whether a run reads a project's files of one extension, and why not where it doesn't.</summary>
public enum ProjectFormatStatus
{
    /// <summary>The run reads the files through the format.</summary>
    Available,

    /// <summary>The run can't tell which format the project reads the extension through: it resolves two and its configuration chooses neither, or its configuration chooses one the run can't see, as of a package it didn't restore.</summary>
    Ambiguous,

    /// <summary>The format is one the tool doesn't carry, which the run doesn't load.</summary>
    NotCarried,
}
