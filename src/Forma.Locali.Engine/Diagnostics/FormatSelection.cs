namespace Forma.Locali.Diagnostics;

/// <summary>How a run chose the format a project reads its locale files through.</summary>
public enum FormatSelection
{
    /// <summary>The project resolves no format, so its files are read through the tool's own.</summary>
    Default,

    /// <summary>The format is the one the project resolves.</summary>
    Discovered,

    /// <summary>The linting configuration's <c>formats</c> entry chose the format.</summary>
    Configured,

    /// <summary>The run chose none, since the project resolves two and its configuration chooses neither, or the run can't see every format it resolves.</summary>
    None,
}
