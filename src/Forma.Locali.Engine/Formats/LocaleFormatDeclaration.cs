namespace Forma.Locali.Formats;

/// <summary>A format an assembly a project references declares through the core's <c>LocaleFileFormat</c> attribute, read from the assembly's metadata.</summary>
/// <param name="Identity">The implementation the attribute names.</param>
/// <param name="Extension">The extension the attribute gives the format's files, as written.</param>
/// <param name="ReferencePath">The assembly the project's compilation references, or null where the compilation stood a referenced project's source in for its assembly.</param>
public sealed record LocaleFormatDeclaration(LocaleFormatIdentity Identity, string Extension, string? ReferencePath);
