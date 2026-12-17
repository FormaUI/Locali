namespace Contoso.Localization.Resx;

using System.Text;
using System.Xml;

using Forma.Framework.Localization.Files;

/// <summary>The RESX locale file format: a file holds one type's entries, each <c>data</c> element an entry, named by its <c>name</c> and given its text by its <c>value</c>.</summary>
/// <remarks>
/// A <c>data</c> element without a <c>value</c> is a null entry, whose text is its key, and one carrying a <c>type</c> or a
/// <c>mimetype</c> gives a value the runtime doesn't read. The reserved names <c>$localization</c> and <c>$shared</c>, and the
/// <c>$$</c> escape, are read as every format of Forma's localization reads them; RESX writes no sections, so a <c>$shared</c>
/// entry, whose value must be one, is refused. The other elements RESX tools write, the schema, <c>resheader</c>,
/// <c>assembly</c> and <c>metadata</c>, are read past, as is a <c>data</c> element's <c>comment</c>.
/// </remarks>
public sealed class ResxLocaleFileFormat : ILocaleFileFormat, ILocaleFileInspector
{
    private const string UnreadableId = "Resx.Unreadable";
    private const string NotResxId = "Resx.NotResx";
    private const string NameMissingId = "Resx.NameMissing";
    private const string SharedNotSectionId = "Resx.SharedNotSection";
    private const string ValueNotTextId = "Resx.ValueNotText";
    private const string ReservedShapeId = "Resx.ReservedShape";

    /// <inheritdoc />
    public string Extension => ".resx";

    /// <inheritdoc />
    /// <remarks>
    /// The read throws for the first thing that refuses the file, in this order: XML that can't be read, a document whose root
    /// isn't RESX's <c>root</c>, the entry declaring what the file is, then the first entry the file writes wrongly.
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

        if (!reading.IsResx)
        {
            throw new LocaleFileException(FormatNotResx(fileName));
        }

        if (reading is { HasMarker: true, Marker: null })
        {
            throw new LocalizationMetadataException(LocalizationMetadata.CreateNotTextFinding(fileName, default).Message);
        }

        LocalizationMetadata.Validate(reading.Marker, fileName, cultureName);

        return reading.Findings is [var first, ..] ? throw new LocaleFileException(first.Message) : new LocaleFile(new LocaleSection([], reading.Entries));
    }

    /// <inheritdoc />
    /// <remarks>
    /// The findings are ranked as the read ranks them: XML that can't be read, a document whose root isn't RESX's <c>root</c>,
    /// the entry declaring what the file is, then the rest in the order the file writes them.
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
            var stop = new LocaleFilePosition(Math.Max(failure.LineNumber, 1), Math.Max(failure.LinePosition, 1));
            ranked.Add(new(UnreadableId, LocaleFileFindingKind.Unreadable, RefusesFile: true, FormatUnreadable(fileName, failure), new(stop, stop)));
        }
        else if (!reading.IsResx)
        {
            ranked.Add(new(NotResxId, LocaleFileFindingKind.Structure, RefusesFile: true, FormatNotResx(fileName), reading.RootSpan));
        }
        else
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

        ranked.AddRange(reading.Findings);

        var isRefused = ranked.Exists(finding => finding.RefusesFile);
        var acceptance = isRefused ? LocaleFileAcceptance.Refused : cultureName is null ? LocaleFileAcceptance.CultureUnchecked : LocaleFileAcceptance.Accepted;

        return new(reading.Members, ranked, reading.Failure is null, acceptance, isRefused ? null : new LocaleFile(new LocaleSection([], reading.Entries)));
    }

    private static string FormatUnreadable(string fileName, XmlException exception)
        => $"'{fileName}' is not readable XML: {exception.Message}";

    private static string FormatNotResx(string fileName)
        => $"'{fileName}' is not RESX, whose document is a 'root' element.";

    /// <summary>One pass of the reader over a file: its entries, its members as written, and what it writes wrongly.</summary>
    private sealed class Reading
    {
        private readonly XmlReader _xml;
        private readonly IXmlLineInfo _lines;
        private readonly SourceText _source;
        private readonly string _fileName;

        private Reading(XmlReader xml, SourceText source, string fileName)
        {
            _xml = xml;
            _lines = (IXmlLineInfo)xml;
            _source = source;
            _fileName = fileName;
        }

        /// <summary>Whether the document's root is RESX's <c>root</c> element.</summary>
        public bool IsResx { get; private set; }

        /// <summary>The file's entries, in the order the file writes them.</summary>
        public List<KeyValuePair<string, string?>> Entries { get; } = [];

        /// <summary>The file's members, in the order the file writes them.</summary>
        public List<LocaleFileMember> Members { get; } = [];

        /// <summary>What the file writes wrongly, in the order the reader meets it.</summary>
        public List<LocaleFileFinding> Findings { get; } = [];

        /// <summary>Where the reader stopped, where the file isn't readable XML.</summary>
        public XmlException? Failure { get; private set; }

        /// <summary>Where the document's root element is written.</summary>
        public LocaleFileSpan RootSpan { get; private set; }

        /// <summary>Whether the file names the entry declaring what the file is.</summary>
        public bool HasMarker { get; private set; }

        /// <summary>The text of the last entry declaring what the file is, or null where it gives none.</summary>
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
            var source = new SourceText(text.ReadToEnd());
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, IgnoreComments = true, IgnoreProcessingInstructions = true };
            using var xml = XmlReader.Create(new StringReader(source.Text), settings);
            var reading = new Reading(xml, source, fileName);

            try
            {
                reading.ReadDocument();
            }
            catch (XmlException exception)
            {
                reading.Failure = exception;
            }

            return reading;
        }

        private void ReadDocument()
        {
            _xml.MoveToContent();
            var start = ElementStart();
            IsResx = _xml is { NodeType: XmlNodeType.Element, LocalName: "root", NamespaceURI: "" };

            if (!IsResx || _xml.IsEmptyElement)
            {
                RootSpan = new(start, StartTagEnd());
                _xml.Skip();
            }
            else
            {
                _xml.Read();
                while (_xml.MoveToContent() != XmlNodeType.EndElement)
                {
                    if (_xml is { NodeType: XmlNodeType.Element, LocalName: "data", NamespaceURI: "" })
                    {
                        ReadData();
                    }
                    else
                    {
                        _xml.Skip();
                    }
                }

                RootSpan = new(start, EndTagEnd());
                _xml.Read();
            }

            // The rest of the document is read for what makes it unreadable XML.
            while (_xml.Read())
            {
            }
        }

        // A reserved name is matched as written, before any escape is removed from a key.
        private void ReadData()
        {
            var start = ElementStart();
            var name = _xml.GetAttribute("name");
            var nameSpan = name is null ? default : AttributeValueSpan("name");
            var isTyped = _xml.GetAttribute("type") is not null || _xml.GetAttribute("mimetype") is not null;
            var (kind, text, valueSpan, end) = ReadDataContent();
            var span = new LocaleFileSpan(start, end);

            if (name is null)
            {
                Report(NameMissingId, LocaleFileFindingKind.Structure, $"'{_fileName}' writes a data element without a name.", span);
                return;
            }

            if (isTyped)
            {
                (kind, text) = (LocaleFileValueKind.Other, null);
            }

            var spanOfValue = valueSpan ?? span;

            if (name == LocalizationSchema.Marker)
            {
                if (HasMarker)
                {
                    RepeatedMarkers.Add(nameSpan);
                }

                HasMarker = true;
                Marker = kind == LocaleFileValueKind.Text ? text : null;
                MarkerSpan = spanOfValue;
                Members.Add(new(name, name, kind, text, [], nameSpan, spanOfValue));
                return;
            }

            if (name == LocalizationSchema.SharedKey)
            {
                Members.Add(new(name, name, kind, text, [], nameSpan, spanOfValue));
                Report(SharedNotSectionId, LocaleFileFindingKind.Structure, $"'{_fileName}' gives '{name}' a value that is not a section, which RESX can't write.", spanOfValue);
                return;
            }

            var key = GetKey(name, nameSpan);
            Members.Add(new(name, key, kind, text, [], nameSpan, spanOfValue));

            if (kind is LocaleFileValueKind.Text or LocaleFileValueKind.Null)
            {
                Entries.Add(new(key, text));
            }
            else
            {
                Report(ValueNotTextId, LocaleFileFindingKind.Structure, $"'{_fileName}' gives '{name}' a value that is not text.", spanOfValue);
            }
        }

        // A data element's first value is its text; one it doesn't write makes the entry a null one.
        private (LocaleFileValueKind Kind, string? Text, LocaleFileSpan? ValueSpan, LocaleFilePosition End) ReadDataContent()
        {
            if (_xml.IsEmptyElement)
            {
                var end = StartTagEnd();
                _xml.Read();

                return (LocaleFileValueKind.Null, null, null, end);
            }

            var (kind, text, valueSpan) = (LocaleFileValueKind.Null, (string?)null, (LocaleFileSpan?)null);
            _xml.Read();

            while (_xml.MoveToContent() != XmlNodeType.EndElement)
            {
                if (valueSpan is null && _xml is { NodeType: XmlNodeType.Element, LocalName: "value", NamespaceURI: "" })
                {
                    var valueStart = ElementStart();
                    (kind, text, var valueEnd) = ReadValue();
                    valueSpan = new(valueStart, valueEnd);
                }
                else
                {
                    _xml.Skip();
                }
            }

            var dataEnd = EndTagEnd();
            _xml.Read();

            return (kind, text, valueSpan, dataEnd);
        }

        // A value is text where it holds text alone; an element inside it makes it another value.
        private (LocaleFileValueKind Kind, string? Text, LocaleFilePosition End) ReadValue()
        {
            if (_xml.IsEmptyElement)
            {
                var end = StartTagEnd();
                _xml.Read();

                return (LocaleFileValueKind.Text, string.Empty, end);
            }

            var text = new StringBuilder();
            var isText = true;
            _xml.Read();

            while (_xml.NodeType != XmlNodeType.EndElement)
            {
                if (_xml.NodeType is XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace)
                {
                    text.Append(_xml.Value);
                    _xml.Read();
                }
                else
                {
                    isText = false;
                    _xml.Skip();
                }
            }

            var valueEnd = EndTagEnd();
            _xml.Read();

            return isText ? (LocaleFileValueKind.Text, text.ToString(), valueEnd) : (LocaleFileValueKind.Other, null, valueEnd);
        }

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

        private void Report(string id, LocaleFileFindingKind kind, string message, LocaleFileSpan span)
            => Findings.Add(new(id, kind, RefusesFile: true, message, span));

        // The reader places an element at its name, one past its '<'.
        private LocaleFilePosition ElementStart()
            => new(_lines.LineNumber, _lines.LinePosition - 1);

        // The reader places an end tag at its name, so its end is past the next '>'.
        private LocaleFilePosition EndTagEnd()
            => _source.Position(_source.Text.IndexOf('>', _source.Offset(_lines.LineNumber, _lines.LinePosition)) + 1);

        // A start tag ends at the first '>' after its last attribute's value, which may itself hold a '>'.
        private LocaleFilePosition StartTagEnd()
        {
            var offset = _source.Offset(_lines.LineNumber, _lines.LinePosition);
            while (_xml.MoveToNextAttribute())
            {
                offset = Math.Max(offset, AttributeValueRange().End + 1);
            }

            _xml.MoveToElement();

            return _source.Position(_source.Text.IndexOf('>', offset) + 1);
        }

        private LocaleFileSpan AttributeValueSpan(string attributeName)
        {
            _xml.MoveToAttribute(attributeName);
            var (start, end) = AttributeValueRange();
            _xml.MoveToElement();

            return new(_source.Position(start), _source.Position(end));
        }

        // The reader places an attribute at its name; its value runs between the quotes after the '='.
        private (int Start, int End) AttributeValueRange()
        {
            var text = _source.Text;
            var quote = text.IndexOfAny(['"', '\''], text.IndexOf('=', _source.Offset(_lines.LineNumber, _lines.LinePosition)));

            return (quote + 1, text.IndexOf(text[quote], quote + 1));
        }
    }

    /// <summary>A file's text, with where each of its lines starts as XML counts lines.</summary>
    private sealed class SourceText
    {
        private readonly List<int> _lineStarts = [0];

        public SourceText(string text)
        {
            Text = text;
            for (var index = 0; index < text.Length; index++)
            {
                if (text[index] == '\n' || (text[index] == '\r' && (index + 1 == text.Length || text[index + 1] != '\n')))
                {
                    _lineStarts.Add(index + 1);
                }
            }
        }

        /// <summary>The file's text.</summary>
        public string Text { get; }

        /// <summary>The offset of a place the reader gives by line and column, each counted from 1.</summary>
        public int Offset(int line, int column)
            => _lineStarts[line - 1] + column - 1;

        /// <summary>The line and column of an offset, each counted from 1.</summary>
        public LocaleFilePosition Position(int offset)
        {
            var index = _lineStarts.BinarySearch(offset);
            var line = index >= 0 ? index : ~index - 1;

            return new(line + 1, offset - _lineStarts[line] + 1);
        }
    }
}
