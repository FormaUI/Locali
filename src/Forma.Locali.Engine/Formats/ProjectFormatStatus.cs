namespace Forma.Locali.Formats;

/// <summary>Whether a run reads a project's files of one extension, and why not where it doesn't.</summary>
public enum ProjectFormatStatus
{
    /// <summary>The run reads the files through the format.</summary>
    Available,

    /// <summary>The project resolves two formats for the extension and its configuration chooses neither.</summary>
    Ambiguous,

    /// <summary>The format is one the tool doesn't carry, which the run doesn't load.</summary>
    NotCarried,
}
