namespace Forma.Locali.Formats;

using Forma.Framework.Localization.Files;

/// <summary>What a loaded backend threw reading or inspecting a file, which leaves the file unread as one that won't read.</summary>
/// <param name="format">The backend that threw.</param>
/// <param name="problem">What the backend did.</param>
/// <param name="innerException">What it threw.</param>
internal sealed class LocaleBackendException(LocaleBackendFormat format, string problem, Exception innerException) : LocaleFileException(problem, innerException)
{
    /// <summary>The backend that threw.</summary>
    public LocaleBackendFormat Format { get; } = format;

    /// <summary>What the backend did.</summary>
    public string Problem { get; } = problem;
}
