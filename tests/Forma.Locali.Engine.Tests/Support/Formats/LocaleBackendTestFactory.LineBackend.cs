namespace Forma.Locali.Tests.Support.Formats;

public static partial class LocaleBackendTestFactory
{
    /// <summary>The source of a backend declaring <c>Contoso.Backend.LineFormat</c>, which reads a file of <c>name=value</c> lines, its first naming <c>$localization</c>.</summary>
    /// <param name="modifiers">The type's modifiers and the name it is declared under.</param>
    /// <param name="constructor">The type's constructor, or none.</param>
    /// <param name="extension">The extension the format gives its files.</param>
    /// <param name="declaredExtension">The extension the assembly's attribute declares the format for.</param>
    /// <param name="interfaces">The interfaces the type implements.</param>
    /// <param name="declaredType">The type the assembly's attribute declares, as <c>typeof</c> names it.</param>
    /// <param name="reading">A statement run first in reading a file, or none.</param>
    /// <param name="inspecting">A statement run first in inspecting a file, which reading runs too, or none.</param>
    /// <param name="isDeclaredInSource">Whether the source writes the assembly's attribute, which the build writes instead where the project file declares the format.</param>
    public static string LineBackend(
        string modifiers = "public sealed class LineFormat",
        string constructor = "",
        string extension = ".loc",
        string declaredExtension = ".loc",
        string interfaces = "ILocaleFileFormat, ILocaleFileInspector",
        string declaredType = "Contoso.Backend.LineFormat",
        string reading = "",
        string inspecting = "",
        bool isDeclaredInSource = true)
        => $$"""
            using System.Collections.Generic;
            using System.IO;
            using Forma.Framework.Localization.Files;

            {{(isDeclaredInSource ? $"[assembly: LocaleFileFormat(typeof({declaredType}), \"{declaredExtension}\")]" : string.Empty)}}

            namespace Contoso.Backend;

            {{modifiers}} : {{interfaces}}
            {
                {{constructor}}

                public string Extension => "{{extension}}";

                public LocaleFile Read(Stream stream, string fileName, string cultureName)
                {
                    {{reading}}

                    return Inspect(stream, fileName, cultureName).File ?? throw new LocaleFileException($"'{fileName}' is not a line file.");
                }

                public LocaleFileInspection Inspect(Stream stream, string fileName, string? cultureName)
                {
                    {{inspecting}}

                    using var reader = new StreamReader(stream);
                    var members = new List<LocaleFileMember>();
                    var findings = new List<LocaleFileFinding>();
                    var entries = new List<KeyValuePair<string, string?>>();
                    var line = 0;
                    for (var text = reader.ReadLine(); text is not null; text = reader.ReadLine())
                    {
                        line++;
                        var span = new LocaleFileSpan(new LocaleFilePosition(line, 1), new LocaleFilePosition(line, text.Length + 1));
                        var separator = text.IndexOf('=');
                        if (separator < 0)
                        {
                            findings.Add(new LocaleFileFinding("LINE001", LocaleFileFindingKind.Unreadable, true, $"Line {line} of '{fileName}' is not a name=value line.", span));

                            return new LocaleFileInspection(members, findings, false, LocaleFileAcceptance.Refused, null);
                        }

                        var name = text[..separator];
                        var value = text[(separator + 1)..];
                        members.Add(new LocaleFileMember(name, name, LocaleFileValueKind.Text, value, [], span, span));
                        if (name == LocalizationSchema.Marker)
                        {
                            findings.AddRange(LocalizationMetadata.Inspect(value, fileName, cultureName, span));
                        }
                        else
                        {
                            entries.Add(new KeyValuePair<string, string?>(name, value));
                        }
                    }

                    var refused = findings.Exists(finding => finding.RefusesFile);

                    return new LocaleFileInspection(
                        members,
                        findings,
                        true,
                        refused ? LocaleFileAcceptance.Refused : cultureName is null ? LocaleFileAcceptance.CultureUnchecked : LocaleFileAcceptance.Accepted,
                        refused ? null : new LocaleFile(new LocaleSection([], entries)));
                }
            }
            """;
}
