namespace Forma.Locali.Documents;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;

/// <summary>A localization file as its format's inspection sees it, with its entries and sections in order, so the linter sees the order and the empty sections a dictionary would lose.</summary>
public sealed class LocalizationDocument
{
    /// <summary>A file's entries and sections, as its format's inspection keeps them.</summary>
    /// <param name="path">The file the inspection read.</param>
    /// <param name="culture">The culture the file was inspected under, or null where its name gives none.</param>
    /// <param name="inspection">The file as its format inspected it.</param>
    public LocalizationDocument(string path, string? culture, LocaleFileInspection inspection)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(inspection);

        Path = path;
        Culture = culture;
        Inspection = inspection;

        var entries = new List<LocalizationEntry>();
        var sections = new List<LocalizationSection>();
        Flatten(inspection.Members, string.Empty, null, entries, sections);

        Entries = entries;
        Sections = sections;
    }

    /// <summary>The file the inspection read.</summary>
    public string Path { get; }

    /// <summary>The culture the file was inspected under, the one its name gives it, or null where its name gives none.</summary>
    public string? Culture { get; }

    /// <summary>The file as its format inspected it: its members as written, what the format found wrong, and whether the runtime accepts it.</summary>
    public LocaleFileInspection Inspection { get; }

    /// <summary>Every entry, at the top level and inside sections, in the order the file writes them.</summary>
    public IReadOnlyList<LocalizationEntry> Entries { get; }

    /// <summary>Every section, at the top level and inside other sections, empty ones included, in the order the file writes them.</summary>
    public IReadOnlyList<LocalizationSection> Sections { get; }

    /// <summary>The member whose name or value is written at a span, or null where none is.</summary>
    /// <param name="span">Where the name or the value is written.</param>
    public LocaleFileMember? FindMember(LocaleFileSpan span)
        => FindMember(Inspection.Members, span);

    /// <summary>Builds a diagnostic pointing at a place in this file.</summary>
    /// <param name="position">The place the diagnostic is about.</param>
    /// <param name="code">The rule the diagnostic is reported under.</param>
    /// <param name="message">What is wrong, in a sentence.</param>
    /// <param name="severity">How much the diagnostic matters, which defaults to the rule's own severity.</param>
    public LintingDiagnostic Diagnose(LocaleFilePosition position, LintingCode code, string message, LintingSeverity? severity = null)
    {
        ArgumentNullException.ThrowIfNull(code);

        return new LintingDiagnostic(Path, position.Line, position.Column, severity ?? code.DefaultSeverity, code, message);
    }

    // The top level numbers its own members; a section's entries share the number of the top-level member that opens it.
    private static void Flatten(IReadOnlyList<LocaleFileMember> members, string section, int? property, List<LocalizationEntry> entries, List<LocalizationSection> sections)
    {
        for (var index = 0; index < members.Count; index++)
        {
            var member = members[index];
            var propertyIndex = property ?? index;

            if (member.Kind == LocaleFileValueKind.Section)
            {
                sections.Add(new LocalizationSection(section, member.Name, member.NameSpan.Start));
                Flatten(member.Members, section.Length == 0 ? member.Name : $"{section}.{member.Name}", propertyIndex, entries, sections);

                continue;
            }

            entries.Add(new LocalizationEntry(section, member.Name, member.Text, member.Kind, member.NameSpan.Start, member.ValueSpan.Start, propertyIndex));
        }
    }

    private static LocaleFileMember? FindMember(IReadOnlyList<LocaleFileMember> members, LocaleFileSpan span)
    {
        foreach (var member in members)
        {
            if (member.NameSpan == span || member.ValueSpan == span)
            {
                return member;
            }

            if (FindMember(member.Members, span) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
