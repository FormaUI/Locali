namespace Forma.Locali.Formats;

using Forma.Framework.Localization.Files;

/// <summary>What a loaded backend did wrong reading or inspecting a file, throwing or returning what can't be read, which leaves the file unread as one that won't read.</summary>
internal sealed class LocaleBackendException : LocaleFileException
{
    /// <summary>Initializes the exception for a backend that threw.</summary>
    /// <param name="format">The backend.</param>
    /// <param name="problem">What the backend did.</param>
    /// <param name="innerException">What it threw.</param>
    public LocaleBackendException(LocaleBackendFormat format, string problem, Exception innerException)
        : base(problem, innerException)
    {
        Format = format;
        Problem = problem;
    }

    /// <summary>Initializes the exception for a backend that returned what can't be read.</summary>
    /// <param name="format">The backend.</param>
    /// <param name="problem">What the backend did.</param>
    public LocaleBackendException(LocaleBackendFormat format, string problem)
        : base(problem)
    {
        Format = format;
        Problem = problem;
    }

    /// <summary>The backend that did it.</summary>
    public LocaleBackendFormat Format { get; }

    /// <summary>What the backend did.</summary>
    public string Problem { get; }
}
