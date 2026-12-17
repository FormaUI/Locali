namespace Forma.Locali.Rules.Projects;

using System.Text.RegularExpressions;

/// <summary>A format the run knows a locale file by.</summary>
/// <param name="Extension">The extension the format's files end with.</param>
/// <param name="Marker">The marker the format's build finds a file's metadata entry by.</param>
/// <param name="Name">How a message names the format.</param>
/// <param name="AssemblyName">The assembly implementing the format.</param>
internal sealed record KnownLocaleFormat(string Extension, Regex Marker, string Name, string AssemblyName)
{
    // Forma's JSON format, which the run knows whether or not a build of the run gives it, with the marker it declares.
    private static readonly KnownLocaleFormat Json = new(".json", new Regex("\"\\$localization\"\\s*:", RegexOptions.CultureInvariant), "Forma's JSON format", "Forma.Framework.Localization.Json");

    /// <summary>Forma's JSON format, then each format a build of the run gives with the marker and the assembly its item writes.</summary>
    /// <remarks>The project's own formats come first and then those of the projects giving them in the ordinal order of their paths, so a run names the same format however its loads finished, each declaration once.</remarks>
    /// <param name="context">The project being checked, with every project of the run.</param>
    public static List<KnownLocaleFormat> Of(ProjectContext context)
    {
        List<KnownLocaleFormat> known = [Json];
        foreach (var item in context.Projects.OrderBy(project => project.Path, StringComparer.Ordinal).Prepend(context.Project).SelectMany(project => project.LocaleFileFormats ?? []))
        {
            if (item is { Marker: { } marker, AssemblyFileName: { } assemblyFileName }
                && !known.Any(format => format.Extension.Equals(item.Extension, StringComparison.Ordinal) && format.Marker.ToString().Equals(marker, StringComparison.Ordinal)))
            {
                known.Add(new(item.Extension, new Regex(marker, RegexOptions.CultureInvariant), $"the format '{item.ImplementationType}'", Path.GetFileNameWithoutExtension(assemblyFileName)));
            }
        }

        return known;
    }
}
