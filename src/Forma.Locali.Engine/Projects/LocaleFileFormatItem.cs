namespace Forma.Locali.Projects;

/// <summary>A format a project's build gives through Forma's <c>GetLocaleFileFormats</c> target: one <c>LocaleFileFormat</c> item reaching the project.</summary>
/// <param name="Extension">The extension the format's files end with, with its leading dot, as the item writes it.</param>
/// <param name="ImplementationType">The full name of the format's type, as the item writes it.</param>
/// <param name="IsOwn">Whether the project's own file declares the format, so the project builds its implementation.</param>
public sealed record LocaleFileFormatItem(string Extension, string ImplementationType, bool IsOwn)
{
    /// <summary>The regular expression a file of the format matches where it writes the <c>$localization</c> entry, as the item writes it, or null where it writes none.</summary>
    public string? Marker { get; init; }

    /// <summary>The file name of the assembly the format is compiled in, as the item writes it, or null where it writes none.</summary>
    public string? AssemblyFileName { get; init; }
}
