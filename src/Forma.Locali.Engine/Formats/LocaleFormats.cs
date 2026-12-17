namespace Forma.Locali.Formats;

using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Projects;

/// <summary>Finds the formats each project reads its locale files through from those its build gives, reading the implementation the tool carries through the tool's own copy.</summary>
/// <param name="builtIn">The format the tool carries.</param>
public sealed class LocaleFormats(ILocaleFormat builtIn) : ILocaleFormats
{
    private readonly LocaleFormatIdentity _builtInIdentity = LocaleFormatIdentity.Of((builtIn ?? throw new ArgumentNullException(nameof(builtIn))).RuntimeFormat.GetType());

    /// <inheritdoc />
    public ILocaleFormat BuiltIn { get; } = builtIn;

    /// <inheritdoc />
    public ProjectFormats Resolve(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        // A build without its restore output lacks the formats its packages bring, whatever it answers.
        if (!project.IsRestored)
        {
            return Unknown("the project was loaded without its restore output, so its build couldn't say its formats");
        }

        if (project.LocaleFileFormats is { } items)
        {
            var declarations = (project.Compilation ?? project.ReferenceCompilation) is { } compilation ? LocaleFormatDiscovery.Discover(compilation) : [];

            return new ProjectFormats([.. items.Select(item => Resolve(item, declarations, project))], IsKnown: true);
        }

        if (project.HasLocaleFileFormatsTarget)
        {
            return Unknown(project.BuildError is { } error
                ? $"the project's build failed, so Forma's GetLocaleFileFormats target couldn't say its formats: {error.TrimEnd('.')}"
                : "the project's build has Forma's GetLocaleFileFormats target, which didn't succeed, so it couldn't say its formats");
        }

        if (project.Compilation is null && project.ReferenceCompilation is null)
        {
            return Unknown("the project didn't load, so its build couldn't say its formats");
        }

        // A project compiling against no runtime has none reading its files, which are read as a file no project owns is.
        if (project.LocalizationRuntime is not { } runtime)
        {
            return BuiltInFormats();
        }

        // A runtime that reads JSON alone came before builds gave formats; a later one reads only those the build records, and a build
        // without Forma's targets records none.
        return LocalizationRuntime.ReadsJsonAlone(runtime.Version) switch
        {
            true => BuiltInFormats(),
            false => new ProjectFormats([], IsKnown: true),
            null => Unknown("the project's build doesn't say its formats, and the version of Forma's localization runtime it takes can't be read"),
        };
    }

    private static ProjectFormats Unknown(string problem)
        => new([], IsKnown: false) { Problem = problem };

    private ProjectFormats BuiltInFormats()
        => new([BuiltInFormat()], IsKnown: true);

    private ProjectFormat BuiltInFormat()
        => new(_builtInIdentity, BuiltIn.RuntimeFormat.Extension, BuiltIn, ProjectFormatStatus.Available, IsBuiltIn: true);

    // The implementation the tool carries is read through the tool's own copy, built against the core Locali carries; another is found
    // in the assembly declaring it, the project's own where the project's file declares the format.
    private ProjectFormat Resolve(LocaleFileFormatItem item, IReadOnlyList<LocaleFormatDeclaration> declarations, LoadedProject project)
    {
        var assemblyName = declarations.FirstOrDefault(declaration => declaration.Identity.TypeName.Equals(item.ImplementationType, StringComparison.Ordinal))?.Identity.AssemblyName
            ?? (item.IsOwn ? (project.Compilation ?? project.ReferenceCompilation)?.AssemblyName : null);
        var identity = new LocaleFormatIdentity(item.ImplementationType, assemblyName);

        if (identity == _builtInIdentity)
        {
            // The runtime refuses a format whose extension isn't the one its declaration gives.
            return item.Extension.Equals(BuiltIn.RuntimeFormat.Extension, StringComparison.Ordinal)
                ? BuiltInFormat()
                : new ProjectFormat(identity, item.Extension, null, ProjectFormatStatus.Unavailable, IsBuiltIn: true)
                {
                    Problem = $"'{identity}' is declared for '{item.Extension}' files, and its extension is '{BuiltIn.RuntimeFormat.Extension}'",
                    Diagnostics = [new LintingDiagnostic(project.Path, 1, 1, LintingCodes.UnusableLocaleFormat.DefaultSeverity, LintingCodes.UnusableLocaleFormat, $"'{identity}', a format '{Path.GetFileName(project.Path)}' reads its locale files through, cannot be used: its extension '{BuiltIn.RuntimeFormat.Extension}' is not the '{item.Extension}' its build declares it for, so Locali leaves its files unread.")],
                };
        }

        return assemblyName is null
            ? new ProjectFormat(identity, item.Extension, null, ProjectFormatStatus.Unavailable, IsBuiltIn: false)
            {
                Problem = $"no assembly the project compiles against declares '{item.ImplementationType}' through the core's LocaleFileFormat attribute, so Locali can't find its implementation",
            }
            : new ProjectFormat(identity, item.Extension, null, ProjectFormatStatus.NotCarried, IsBuiltIn: false);
    }
}
