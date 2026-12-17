namespace Contoso.Localization.Yaml;

using System.Text;

using Forma.Framework.Localization.Files;

using YamlDotNet.Core;
using YamlDotNet.Core.Events;

/// <summary>The YAML locale file format: a file is a mapping, each mapping it nests a section, and each scalar an entry's text.</summary>
/// <remarks>
/// A plain <c>~</c>, <c>null</c>, <c>Null</c> or <c>NULL</c>, or a plain value left empty, is a null entry, whose text is its
/// key. Every other scalar is text, whatever it spells. The reserved names <c>$localization</c> and <c>$shared</c>, and the
/// <c>$$</c> escape, are read as every format of Forma's localization reads them.
/// </remarks>
public sealed class YamlLocaleFileFormat : ILocaleFileFormat, ILocaleFileInspector
{
    private const string UnreadableId = "Yaml.Unreadable";
    private const string NotMappingId = "Yaml.NotMapping";
    private const string TrailingDocumentId = "Yaml.TrailingDocument";
    private const string KeyNotTextId = "Yaml.KeyNotText";
    private const string SharedNotMappingId = "Yaml.SharedNotMapping";
    private const string SharedNestedId = "Yaml.SharedNested";
    private const string ValueNotTextId = "Yaml.ValueNotText";
    private const string ReservedShapeId = "Yaml.ReservedShape";

    /// <inheritdoc />
    public string Extension => ".yaml";

    /// <inheritdoc />
    /// <remarks>
    /// The read throws for the first thing that refuses the file, in this order: YAML that can't be read, a file that isn't
    /// a mapping, a document after the file's first, the entry declaring what the file is, then the first entry the file
    /// writes wrongly.
    /// </remarks>
    public LocaleFile Read(Stream stream, string fileName, string cultureName)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrEmpty(fileName);
        ArgumentException.ThrowIfNullOrEmpty(cultureName);

        var reading = Reading.Of(stream, fileName);

        if (reading.Failure is { } failure)
        {
            throw new LocaleFileException(FormatUnreadable(fileName, failure), failure);
        }

        if (reading.Root is not { } root)
        {
            throw new LocaleFileException(FormatNotMapping(fileName));
        }

        if (reading.TrailingDocuments.Count > 0)
        {
            throw new LocaleFileException(FormatTrailingDocument(fileName));
        }

        if (reading is { HasMarker: true, Marker: null })
        {
            throw new LocalizationMetadataException(LocalizationMetadata.CreateNotTextFinding(fileName, default).Message);
        }

        LocalizationMetadata.Validate(reading.Marker, fileName, cultureName);

        return reading.Findings is [var first, ..] ? throw new LocaleFileException(first.Message) : new LocaleFile(root);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The findings are ranked as the read ranks them: YAML that can't be read, a file that isn't a mapping, a document after
    /// the file's first, the entry declaring what the file is, then the rest in the order the file writes them.
    /// </remarks>
    public LocaleFileInspection Inspect(Stream stream, string fileName, string? cultureName)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrEmpty(fileName);

        if (cultureName is not null)
        {
            ArgumentException.ThrowIfNullOrEmpty(cultureName);
        }

        var reading = Reading.Of(stream, fileName);
        var ranked = new List<LocaleFileFinding>();

        if (reading.Failure is { } failure)
        {
            var stop = Position(failure.Start);
            ranked.Add(new(UnreadableId, LocaleFileFindingKind.Unreadable, RefusesFile: true, FormatUnreadable(fileName, failure), new(stop, stop)));
        }
        else
        {
            if (reading.Root is null)
            {
                ranked.Add(new(NotMappingId, LocaleFileFindingKind.Structure, RefusesFile: true, FormatNotMapping(fileName), reading.RootSpan));
            }

            foreach (var trailing in reading.TrailingDocuments)
            {
                ranked.Add(new(TrailingDocumentId, LocaleFileFindingKind.Structure, RefusesFile: true, FormatTrailingDocument(fileName), trailing));
            }

            if (reading.Root is not null)
            {
                var markerSpan = reading.MarkerSpan ?? reading.RootSpan;
                if (reading is { HasMarker: true, Marker: null })
                {
                    ranked.Add(LocalizationMetadata.CreateNotTextFinding(fileName, markerSpan));
                }
                else
                {
                    ranked.AddRange(LocalizationMetadata.Inspect(reading.Marker, fileName, cultureName, markerSpan));
                }

                foreach (var repeated in reading.RepeatedMarkers)
                {
                    ranked.Add(LocalizationMetadata.CreateRepeatedFinding(fileName, repeated));
                }
            }
        }

        ranked.AddRange(reading.Findings);

        var isRefused = ranked.Exists(finding => finding.RefusesFile);
        var acceptance = isRefused ? LocaleFileAcceptance.Refused : cultureName is null ? LocaleFileAcceptance.CultureUnchecked : LocaleFileAcceptance.Accepted;

        return new(reading.Members, ranked, reading.Failure is null, acceptance, isRefused ? null : new LocaleFile(reading.Root!));
    }

    private static string FormatUnreadable(string fileName, YamlException exception)
        => $"'{fileName}' is not readable YAML: {exception.Message}";

    private static string FormatNotMapping(string fileName)
        => $"'{fileName}' is not a YAML mapping.";

    private static string FormatTrailingDocument(string fileName)
        => $"'{fileName}' writes a document after its first, where a locale file holds one.";

    private static LocaleFilePosition Position(Mark mark)
        => new((int)mark.Line, (int)mark.Column);

    private static LocaleFileSpan Span(Mark start, Mark end)
        => new(Position(start), Position(end));

    /// <summary>One pass of the parser over a file: its sections and entries, its members as written, and what it writes wrongly.</summary>
    private sealed class Reading
    {
        private readonly IParser _parser;
        private readonly string _fileName;
        private readonly Stack<Frame> _frames = new();
        private Mark _lastEnd = Mark.Empty;

        private Reading(IParser parser, string fileName)
        {
            _parser = parser;
            _fileName = fileName;
        }

        /// <summary>The file's sections and entries, or null where the file isn't a mapping or can't be read.</summary>
        public LocaleSection? Root { get; private set; }

        /// <summary>The root's members, in the order the file writes them.</summary>
        public List<LocaleFileMember> Members { get; } = [];

        /// <summary>What the file writes wrongly, in the order the parser meets it.</summary>
        public List<LocaleFileFinding> Findings { get; } = [];

        /// <summary>Where the parser stopped, where the file isn't readable YAML.</summary>
        public YamlException? Failure { get; private set; }

        /// <summary>Where the file's first document is written.</summary>
        public LocaleFileSpan RootSpan { get; private set; }

        /// <summary>Where each document after the first is written.</summary>
        public List<LocaleFileSpan> TrailingDocuments { get; } = [];

        /// <summary>Whether the root names the entry declaring what the file is.</summary>
        public bool HasMarker { get; private set; }

        /// <summary>The text of the last entry at the root declaring what the file is, or null where it gives none.</summary>
        public string? Marker { get; private set; }

        /// <summary>Where the value of the last entry declaring what the file is is written.</summary>
        public LocaleFileSpan? MarkerSpan { get; private set; }

        /// <summary>Where each entry declaring what the file is, after the first, is named.</summary>
        public List<LocaleFileSpan> RepeatedMarkers { get; } = [];

        /// <summary>Reads a file whole.</summary>
        /// <param name="stream">The file's content, which the reading leaves open.</param>
        /// <param name="fileName">The name the file is reported by.</param>
        public static Reading Of(Stream stream, string fileName)
        {
            using var text = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var reading = new Reading(new Parser(text), fileName);

            try
            {
                reading.ReadStream();
            }
            catch (YamlException exception)
            {
                reading.Failure = exception;
                reading.Root = null;
                while (reading._frames.Count > 0)
                {
                    reading.EndSection(exception.Start);
                }
            }

            return reading;
        }

        private void ReadStream()
        {
            Next<StreamStart>();

            if (_parser.Accept<DocumentStart>(out var document))
            {
                Next<DocumentStart>();
                var start = _parser.Current!.Start;
                if (_parser.Accept<MappingStart>(out _))
                {
                    Root = ReadMapping(isRoot: true, isShared: false);
                }
                else
                {
                    Skip();
                }

                RootSpan = Span(start, _lastEnd);
                Next<DocumentEnd>();

                while (_parser.Accept<DocumentStart>(out var trailing))
                {
                    Next<DocumentStart>();
                    Skip();
                    TrailingDocuments.Add(Span(trailing.Start, _lastEnd));
                    Next<DocumentEnd>();
                }
            }
            else
            {
                RootSpan = Span(_parser.Current!.Start, _parser.Current.End);
            }

            Next<StreamEnd>();
        }

        // A reserved name is matched as written, before any escape is removed from a key. Each section a shared section nests,
        // a shared one among them, is reported at its name as the parser meets it.
        private LocaleSection ReadMapping(bool isRoot, bool isShared)
        {
            Next<MappingStart>();

            var sections = new List<KeyValuePair<string, LocaleSection>>();
            var entries = new List<KeyValuePair<string, string?>>();
            var sharedEntries = new List<KeyValuePair<string, string?>>();

            while (!_parser.Accept<MappingEnd>(out _))
            {
                if (!_parser.Accept<Scalar>(out var keyScalar))
                {
                    var keyStart = _parser.Current!.Start;
                    Skip();
                    Report(KeyNotTextId, LocaleFileFindingKind.Structure, $"'{_fileName}' writes a key that is not text.", Span(keyStart, _lastEnd));
                    Skip();
                    continue;
                }

                Next<Scalar>();
                var name = keyScalar.Value;
                var nameSpan = Span(keyScalar.Start, keyScalar.End);
                var valueStart = _parser.Current!.Start;

                // Of two markers at the root the last is the file's, and one that isn't text declares nothing and is no entry.
                if (name == LocalizationSchema.Marker && (isRoot || _parser.Accept<Scalar>(out _)))
                {
                    var (markerKind, markerText) = ReadValue();
                    var markerSpan = Span(valueStart, _lastEnd);
                    if (isRoot)
                    {
                        if (HasMarker)
                        {
                            RepeatedMarkers.Add(nameSpan);
                        }

                        HasMarker = true;
                        Marker = markerText;
                        MarkerSpan = markerSpan;
                    }

                    Add(new(name, name, markerKind, markerText, [], nameSpan, markerSpan));
                    continue;
                }

                if (name == LocalizationSchema.SharedKey)
                {
                    if (!_parser.Accept<MappingStart>(out _))
                    {
                        var (sharedKind, sharedText) = ReadValue();
                        var sharedSpan = Span(valueStart, _lastEnd);
                        Add(new(name, name, sharedKind, sharedText, [], nameSpan, sharedSpan));
                        Report(SharedNotMappingId, LocaleFileFindingKind.Structure, $"'{_fileName}' gives '{name}' a value that is not a mapping.", sharedSpan);
                        continue;
                    }

                    if (isShared)
                    {
                        ReportSharedNested(name, nameSpan);
                    }

                    StartSection(name, name, nameSpan, valueStart);
                    var shared = ReadMapping(isRoot: false, isShared: true);
                    EndSection(_lastEnd);
                    sharedEntries.AddRange(shared.Entries);
                    continue;
                }

                var key = GetKey(name, nameSpan);

                if (_parser.Accept<MappingStart>(out _))
                {
                    if (isShared)
                    {
                        ReportSharedNested(name, nameSpan);
                    }

                    StartSection(name, key, nameSpan, valueStart);
                    sections.Add(new(key, ReadMapping(isRoot: false, isShared: false)));
                    EndSection(_lastEnd);
                    continue;
                }

                var (kind, text) = ReadValue();
                var valueSpan = Span(valueStart, _lastEnd);
                Add(new(name, key, kind, text, [], nameSpan, valueSpan));

                switch (kind)
                {
                    case LocaleFileValueKind.Text or LocaleFileValueKind.Null:
                        entries.Add(new(key, text));
                        break;
                    default:
                        Report(ValueNotTextId, LocaleFileFindingKind.Structure, $"'{_fileName}' gives '{name}' a value that is not text.", valueSpan);
                        break;
                }
            }

            Next<MappingEnd>();

            return new LocaleSection(sections, entries, sharedEntries);
        }

        // A scalar is text or a null; anything else, a sequence, a mapping where a text was due or an alias, is another value.
        private (LocaleFileValueKind Kind, string? Text) ReadValue()
        {
            if (_parser.Accept<Scalar>(out var scalar))
            {
                Next<Scalar>();

                return IsNull(scalar) ? (LocaleFileValueKind.Null, null) : (LocaleFileValueKind.Text, scalar.Value);
            }

            Skip();

            return (LocaleFileValueKind.Other, null);
        }

        private static bool IsNull(Scalar scalar)
            => (!scalar.Tag.IsEmpty && scalar.Tag.Value == "tag:yaml.org,2002:null")
                || (scalar.Style == ScalarStyle.Plain && scalar.Value is "" or "~" or "null" or "Null" or "NULL");

        private string GetKey(string name, LocaleFileSpan nameSpan)
        {
            if (name.StartsWith(LocalizationSchema.EscapePrefix, StringComparison.Ordinal))
            {
                return LocalizationSchema.Unescape(name);
            }

            if (LocalizationSchema.IsReservedShape(name) && name is not (LocalizationSchema.Marker or LocalizationSchema.SharedKey))
            {
                Report(ReservedShapeId, LocaleFileFindingKind.Unrecognized, $"'{_fileName}' names '{name}', which is shaped like a reserved entry the runtime does not define.", nameSpan);
            }

            return name;
        }

        private void ReportSharedNested(string name, LocaleFileSpan nameSpan)
            => Report(SharedNestedId, LocaleFileFindingKind.Structure, $"'{_fileName}' nests '{name}' inside '{LocalizationSchema.SharedKey}', which holds entries alone.", nameSpan);

        private void Report(string id, LocaleFileFindingKind kind, string message, LocaleFileSpan span)
            => Findings.Add(new(id, kind, RefusesFile: true, message, span));

        private void Add(LocaleFileMember member)
            => (_frames.Count > 0 ? _frames.Peek().Members : Members).Add(member);

        private void StartSection(string name, string key, LocaleFileSpan nameSpan, Mark valueStart)
            => _frames.Push(new(name, key, nameSpan, valueStart, []));

        private void EndSection(Mark valueEnd)
        {
            var frame = _frames.Pop();
            Add(new(frame.Name, frame.Key, LocaleFileValueKind.Section, null, frame.Members, frame.NameSpan, Span(frame.ValueStart, valueEnd)));
        }

        private void Next<TEvent>()
            where TEvent : ParsingEvent
            => _lastEnd = _parser.Consume<TEvent>().End;

        private void Skip()
        {
            var depth = 0;
            do
            {
                var current = _parser.Current!;
                depth += current.NestingIncrease;
                _lastEnd = current.End;
                _parser.MoveNext();
            }
            while (depth > 0);
        }

        /// <summary>A section being read: its name, where it is, and its members so far.</summary>
        private sealed record Frame(string Name, string Key, LocaleFileSpan NameSpan, Mark ValueStart, List<LocaleFileMember> Members);
    }
}
