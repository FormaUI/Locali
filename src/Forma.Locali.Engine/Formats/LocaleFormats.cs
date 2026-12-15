namespace Forma.Locali.Formats;

using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Projects;

/// <summary>Chooses each project's formats from the ones its references declare, reading the implementation the tool carries through the tool's own copy.</summary>
/// <param name="builtIn">The format the tool carries.</param>
/// <param name="configuration">The run's configuration, whose <c>formats</c> entry chooses between two a project resolves for one extension.</param>
public sealed class LocaleFormats(ILocaleFormat builtIn, ILintingConfiguration configuration) : ILocaleFormats
{
    private readonly ILintingConfiguration _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    private readonly LocaleFormatIdentity _builtInIdentity = LocaleFormatIdentity.Of((builtIn ?? throw new ArgumentNullException(nameof(builtIn))).RuntimeFormat.GetType());

    /// <inheritdoc />
    public ILocaleFormat BuiltIn { get; } = builtIn;

    /// <inheritdoc />
    public ProjectFormats Choose(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        var projectPath = Path.GetFullPath(project.Path);
        var declarations = project.Compilation is { } compilation ? LocaleFormatDiscovery.Discover(compilation) : [];

        // A project loaded without its restore output, missing a reference, or not loaded at all may resolve formats the run can't see, so
        // a choice naming a format the run doesn't see is neither judged nor read past: the project's files of its extension go unread.
        IReadOnlyList<LocaleFormatSelection> selections = project.IsRestored && project.IsEveryReferenceRead && project.Compilation is not null
            ? []
            : _configuration.GetFormatSelections(projectPath);
        var unseen = selections.Where(selection => !IsSeen(selection, declarations)).Select(selection => selection.Extension).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var formats = new List<ProjectFormat>();
        var diagnostics = new List<LintingDiagnostic>();

        // A project resolving no format is a library, or an application reading what the tool reads, whose host or runtime reads its files as the tool does.
        if (declarations.Count == 0 && !unseen.Contains(BuiltIn.RuntimeFormat.Extension))
        {
            formats.Add(BuiltInFormat(isConfigured: false));
        }

        foreach (var extension in declarations.GroupBy(declaration => declaration.Extension, StringComparer.OrdinalIgnoreCase).OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            if (unseen.Contains(extension.Key))
            {
                continue;
            }

            LocaleFormatIdentity[] candidates = [.. extension.Select(declaration => declaration.Identity).Distinct().OrderBy(identity => identity.ToString(), StringComparer.Ordinal)];

            var chosen = candidates.Length == 1 ? candidates[0] : null;
            var isConfigured = false;

            if (_configuration.GetFormatSelection(projectPath, extension.Key) is { } selection)
            {
                LocaleFormatIdentity[] named = [.. candidates.Where(candidate => candidate.IsNamedBy(selection.Name))];
                if (named.Length == 1)
                {
                    chosen = named[0];
                    isConfigured = true;
                }
                else
                {
                    diagnostics.Add(selection.Diagnose(
                        LintingCodes.UnresolvedFormatSelection,
                        named.Length == 0
                            ? $"'{selection.Name}' is no '{extension.Key}' format '{Path.GetFileName(project.Path)}' resolves, so the choice reaches nothing; it resolves {List(candidates)}."
                            : $"'{selection.Name}' names {named.Length} '{extension.Key}' formats '{Path.GetFileName(project.Path)}' resolves, so it chooses neither; name the assembly after a comma, as {List(named)}."));
                }
            }

            if (chosen is null)
            {
                diagnostics.Add(new LintingDiagnostic(
                    project.Path,
                    1,
                    1,
                    LintingCodes.AmbiguousLocaleFormat.DefaultSeverity,
                    LintingCodes.AmbiguousLocaleFormat,
                    $"The project resolves {List(candidates)} for its '{extension.Key}' files and its configuration chooses neither, so Locali cannot tell which one its runtime reads them through and leaves them unread; choose one in the 'formats' entry of {LintingConfiguration.FileName}."));
                formats.Add(new ProjectFormat(extension.Key, null, null, ProjectFormatStatus.Ambiguous, IsBuiltIn: false, IsConfigured: false) { Candidates = candidates });
                continue;
            }

            formats.Add(Resolve(chosen, extension.Key, isConfigured) with { Candidates = candidates });
        }

        // The project's runtime reads the files of an unseen choice's extension through a format the run can't tell, so it reads none of them.
        formats.AddRange(unseen.Order(StringComparer.Ordinal).Select(extension => new ProjectFormat(extension, null, null, ProjectFormatStatus.Ambiguous, IsBuiltIn: false, IsConfigured: true)));

        return new ProjectFormats(formats, diagnostics);
    }

    // A choice is seen where it names a format the project resolves for its extension, or the tool's own for a project resolving none.
    private bool IsSeen(LocaleFormatSelection selection, IReadOnlyList<LocaleFormatDeclaration> declarations)
        => declarations.Count == 0
            ? selection.Extension.Equals(BuiltIn.RuntimeFormat.Extension, StringComparison.OrdinalIgnoreCase) && _builtInIdentity.IsNamedBy(selection.Name)
            : declarations.Any(declaration => declaration.Extension.Equals(selection.Extension, StringComparison.OrdinalIgnoreCase) && declaration.Identity.IsNamedBy(selection.Name));

    private static string List(IReadOnlyList<LocaleFormatIdentity> identities)
        => string.Join(" and ", identities.Select(identity => $"'{identity}'"));

    private ProjectFormat BuiltInFormat(bool isConfigured)
        => new(BuiltIn.RuntimeFormat.Extension, _builtInIdentity, BuiltIn, ProjectFormatStatus.Available, IsBuiltIn: true, isConfigured) { Candidates = [_builtInIdentity] };

    // The implementation the tool carries is read through the tool's own copy, built against the core Locali carries.
    private ProjectFormat Resolve(LocaleFormatIdentity identity, string extension, bool isConfigured)
        => identity == _builtInIdentity && extension.Equals(BuiltIn.RuntimeFormat.Extension, StringComparison.Ordinal)
            ? BuiltInFormat(isConfigured)
            : new ProjectFormat(extension, identity, null, ProjectFormatStatus.NotCarried, IsBuiltIn: false, isConfigured);
}
