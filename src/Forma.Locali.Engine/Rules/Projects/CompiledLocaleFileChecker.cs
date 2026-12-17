namespace Forma.Locali.Rules.Projects;

using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;

/// <summary>Checks that its project's build compiles no file carrying the marker of a format the run knows into a binary resource.</summary>
public sealed class CompiledLocaleFileChecker : IProjectRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.CompiledLocaleFile;

    /// <inheritdoc />
    public bool HoldsAcrossVersions
        => true;

    // The SDK compiles a resource typed Resx into a binary stream and embeds the stream in the file's place, which no format reads.
    /// <inheritdoc />
    public void Check(ProjectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var project = context.Project;
        if (project.IsTestProject
            || (project.LocalizationRuntime is null && !project.IsLocalePack)
            || project.CompiledResources is not { Count: > 0 } compiled)
        {
            return;
        }

        var known = KnownLocaleFormat.Of(context);
        foreach (var fullPath in compiled.Order(StringComparer.Ordinal))
        {
            var candidates = known.Where(format => fullPath.EndsWith(format.Extension, StringComparison.Ordinal)).ToList();
            if (candidates.Count == 0
                || !File.Exists(fullPath)
                || project.CopiedFiles?.Contains(fullPath) == true
                || LocaleFileHandover.MayBeTakenElsewhere(context, fullPath, HandsOverAsWritten))
            {
                continue;
            }

            var text = File.ReadAllText(fullPath);
            if (!candidates.Exists(format => format.Marker.IsMatch(text)))
            {
                continue;
            }

            context.Report(
                Code,
                fullPath,
                $"This file carries $localization, and '{Path.GetFileName(project.Path)}' compiles it into a binary resource no format reads, so no runtime reads it; remove it from the project's EmbeddedResource items, and Forma's build embeds it as written.");
        }
    }

    // Another project of the run hands the file to an application where it embeds it as written or copies it.
    private static bool HandsOverAsWritten(LoadedProject other, string fullPath)
        => (other.EmbeddedResourceNames?.ContainsKey(fullPath) == true && other.CompiledResources?.Contains(fullPath) != true)
            || other.CopiedFiles?.Contains(fullPath) == true;
}
