namespace Forma.Locali.Formats;

using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Projects;

/// <summary>Chooses each project's format from the ones its references declare, reading the implementation the tool carries through the tool's own copy.</summary>
/// <param name="builtIn">The format the tool carries.</param>
/// <param name="configuration">The run's configuration, whose <c>formats</c> entry chooses between two a project resolves.</param>
public sealed class LocaleFormats(ILocaleFormat builtIn, ILintingConfiguration configuration) : ILocaleFormats
{
    private readonly ILintingConfiguration _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    private readonly LocaleFormatIdentity _builtInIdentity = LocaleFormatIdentity.Of((builtIn ?? throw new ArgumentNullException(nameof(builtIn))).RuntimeFormat.GetType());

    /// <inheritdoc />
    public ILocaleFormat BuiltIn { get; } = builtIn;

    /// <inheritdoc />
    public ProjectFormat Choose(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        var projectPath = Path.GetFullPath(project.Path);
        var declarations = project.Compilation is { } compilation ? LocaleFormatDiscovery.Discover(compilation) : [];

        // One implementation is one format, however many references declare it and for whatever extensions.
        LocaleFormatIdentity[] candidates = [.. declarations.Select(declaration => declaration.Identity).Distinct().OrderBy(identity => identity.ToString(), StringComparer.Ordinal)];

        // A project loaded without its restore output, missing a reference, or not loaded at all may resolve formats the run can't see.
        var isEveryFormatSeen = project.IsRestored && project.IsEveryReferenceRead && project.Compilation is not null;

        // A project resolving no format is a library, or an application reading what the tool reads, whose host or runtime reads its files as the tool does.
        if (candidates.Length == 0 && isEveryFormatSeen)
        {
            return BuiltInFormat(isConfigured: false);
        }

        var selection = _configuration.GetFormatSelection(projectPath);
        var diagnostics = new List<LintingDiagnostic>();

        if (selection is not null)
        {
            LocaleFormatIdentity[] named = [.. candidates.Where(candidate => candidate.IsNamedBy(selection.Name))];
            if (named.Length == 1)
            {
                return Resolve(named[0], declarations, isConfigured: true) with { Candidates = candidates };
            }

            if (named.Length == 0 && !isEveryFormatSeen)
            {
                // The choice may name the format of a reference the run can't see, which the project's runtime reads its files through; the
                // tool's own it reads as its own.
                return _builtInIdentity.IsNamedBy(selection.Name)
                    ? BuiltInFormat(isConfigured: true) with { Candidates = candidates }
                    : Unseen(candidates, isConfigured: true);
            }

            diagnostics.Add(selection.Diagnose(
                LintingCodes.UnresolvedFormatSelection,
                named.Length == 0
                    ? $"'{selection.Name}' is no format '{Path.GetFileName(project.Path)}' resolves, so the choice reaches nothing; it resolves {List(candidates)}."
                    : $"'{selection.Name}' names {named.Length} formats '{Path.GetFileName(project.Path)}' resolves, so it chooses neither; name the assembly after a comma, as {List(named)}."));
        }

        if (candidates.Length == 1 && isEveryFormatSeen)
        {
            return Resolve(candidates[0], declarations, isConfigured: false) with { Candidates = candidates, Diagnostics = diagnostics };
        }

        // A project the run can't see whole, choosing nothing, may read through a format the run can't see in place of the one it sees.
        if (candidates.Length < 2)
        {
            return Unseen(candidates, isConfigured: false);
        }

        diagnostics.Add(new LintingDiagnostic(
            project.Path,
            1,
            1,
            LintingCodes.AmbiguousLocaleFormat.DefaultSeverity,
            LintingCodes.AmbiguousLocaleFormat,
            $"The project resolves {List(candidates)} and its configuration chooses neither, so Locali cannot tell which one its application reads its locale files through and leaves them unread; choose one in the 'formats' entry of {LintingConfiguration.FileName}."));

        // Where the run can't see the project whole, the format its application registers may be one of another extension it can't see.
        return new ProjectFormat(null, isEveryFormatSeen ? ExtensionsOf(declarations) : null, null, ProjectFormatStatus.Ambiguous, IsBuiltIn: false, IsConfigured: false)
        {
            Candidates = candidates,
            Diagnostics = diagnostics,
            Problem = $"the project resolves {List(candidates)} and its configuration chooses neither, so Locali cannot tell which one its application reads them through",
        };
    }

    private static string List(IReadOnlyList<LocaleFormatIdentity> identities)
        => string.Join(" and ", identities.Select(identity => $"'{identity}'"));

    private static string[] ExtensionsOf(IEnumerable<LocaleFormatDeclaration> declarations)
        => [.. declarations.Select(declaration => declaration.Extension).Distinct(StringComparer.OrdinalIgnoreCase)];

    private static ProjectFormat Unseen(IReadOnlyList<LocaleFormatIdentity> candidates, bool isConfigured)
        => new(null, null, null, ProjectFormatStatus.Unseen, IsBuiltIn: false, isConfigured)
        {
            Candidates = candidates,
            Problem = "the run can't see every format the project resolves, so its application may read them through one the run can't see, and its configuration chooses none the run sees",
        };

    private ProjectFormat BuiltInFormat(bool isConfigured)
        => new(_builtInIdentity, [BuiltIn.RuntimeFormat.Extension], BuiltIn, ProjectFormatStatus.Available, IsBuiltIn: true, isConfigured);

    // The implementation the tool carries is read through the tool's own copy, built against the core Locali carries, whose extension is
    // its own whatever a reference declares; another's files are those of each extension its references declare for it.
    private ProjectFormat Resolve(LocaleFormatIdentity chosen, IEnumerable<LocaleFormatDeclaration> declarations, bool isConfigured)
        => chosen == _builtInIdentity
            ? BuiltInFormat(isConfigured)
            : new ProjectFormat(chosen, ExtensionsOf(declarations.Where(declaration => declaration.Identity == chosen)), null, ProjectFormatStatus.NotCarried, IsBuiltIn: false, isConfigured);
}
