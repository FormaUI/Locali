namespace Forma.Locali.Formats;

/// <summary>Whether a run reads the locale files of a project's format, and why not where it doesn't.</summary>
public enum ProjectFormatStatus
{
    /// <summary>The run reads the files through the format.</summary>
    Available,

    /// <summary>The run can't tell the project's formats, as where the project was loaded without its restore output, so it reads none of its files.</summary>
    Unseen,

    /// <summary>The format is one the tool doesn't carry, which the run loads before reading through it.</summary>
    NotCarried,

    /// <summary>The format is one the tool doesn't carry and the run can't use: its runtime assembly isn't on disk, it can't be used, or the project takes a package of the runtime at another version.</summary>
    Unavailable,
}
