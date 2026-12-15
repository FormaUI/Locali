namespace Forma.Locali.Configuration;

using System.Text.Json;

using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>The linter's own <c>.locali.json</c> file, read once as ordered entries with the offsets its diagnostics point at.</summary>
public sealed class LinterConfigFile
{
    private const string IgnoreDiagnosticsKey = "ignoreDiagnostics";
    private const string ExcludeFilesKey = "excludeFiles";
    private const string LocaleSourcesKey = "localeSources";
    private const string FormatsKey = "formats";
    private const string HintsKey = "hints";
    private const string EmptyGlob = "a glob is empty, so it names no file.";

    /// <summary>How a configuration file and a hints file are read: comments and trailing commas allowed.</summary>
    internal static readonly JsonReaderOptions ReaderOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    private LinterConfigFile(
        string path,
        TextMap map,
        IReadOnlyList<ConfigIgnoreDiagnostic> ignoreDiagnostics,
        IReadOnlyList<string> excludeFiles,
        IReadOnlyList<ConfigLocaleSource> localeSources,
        IReadOnlyList<ConfigFormatSelection> formats,
        Hints hints,
        IReadOnlyList<ConfigMalformedValue> malformedValues)
    {
        Path = path;
        Map = map;
        IgnoreDiagnostics = ignoreDiagnostics;
        ExcludeFiles = excludeFiles;
        LocaleSources = localeSources;
        Formats = formats;
        LocaleMembers = hints.LocaleMembers;
        LocaleKeys = hints.LocaleKeys;
        MalformedValues = malformedValues;
    }

    /// <summary>The file the entries were read from.</summary>
    public string Path { get; }

    /// <summary>Where each byte offset sits in the text.</summary>
    public TextMap Map { get; }

    /// <summary>Every glob the file's <c>ignoreDiagnostics</c> entry names, with the rules it leaves out for what it matches.</summary>
    public IReadOnlyList<ConfigIgnoreDiagnostic> IgnoreDiagnostics { get; }

    /// <summary>Every glob the file's <c>excludeFiles</c> entry names.</summary>
    public IReadOnlyList<string> ExcludeFiles { get; }

    /// <summary>Every line of the file's <c>localeSources</c> entry, in the order written.</summary>
    public IReadOnlyList<ConfigLocaleSource> LocaleSources { get; }

    /// <summary>Every choice of the file's <c>formats</c> entry, line by line and extension by extension, in the order written.</summary>
    public IReadOnlyList<ConfigFormatSelection> Formats { get; }

    /// <summary>Every item of the <c>localeMembers</c> list of the file's <c>hints</c> entry, in the order written.</summary>
    public IReadOnlyList<ConfigLocaleMember> LocaleMembers { get; }

    /// <summary>Every item of the <c>localeKeys</c> list of the file's <c>hints</c> entry, in the order written.</summary>
    public IReadOnlyList<ConfigLocaleKey> LocaleKeys { get; }

    /// <summary>Every value in the file that does not follow the shape it is read for.</summary>
    public IReadOnlyList<ConfigMalformedValue> MalformedValues { get; }

    /// <summary>Reads a file's entries, reporting the reason rather than throwing when it is not readable JSON.</summary>
    /// <param name="path">The file the bytes were read from.</param>
    /// <param name="content">The file's bytes.</param>
    /// <param name="document">The document, when reading succeeded.</param>
    /// <param name="error">Why reading failed, when it did.</param>
    public static bool TryRead(string path, byte[] content, out LinterConfigFile? document, out string? error)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentNullException.ThrowIfNull(content);

        document = null;
        error = null;

        var utf8 = WithoutByteOrderMark(content);
        var ignoreDiagnostics = new List<ConfigIgnoreDiagnostic>();
        var excludeFiles = new List<string>();
        var malformedValues = new List<ConfigMalformedValue>();
        var localeSources = new List<ConfigLocaleSource>();
        var formats = new List<ConfigFormatSelection>();
        var hints = new Hints();

        try
        {
            var reader = new Utf8JsonReader(utf8, ReaderOptions);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                error = "the file's top level is not a JSON object";

                return false;
            }

            ReadRoot(ref reader, ignoreDiagnostics, excludeFiles, localeSources, formats, hints, malformedValues);
        }
        catch (JsonException exception)
        {
            error = exception.Message;

            return false;
        }

        document = new LinterConfigFile(path, new TextMap(utf8), ignoreDiagnostics, excludeFiles, localeSources, formats, hints, malformedValues);

        return true;
    }

    /// <summary>Builds a diagnostic pointing at a byte offset in this file.</summary>
    /// <param name="offset">The byte offset the diagnostic is about.</param>
    /// <param name="code">The rule the diagnostic is reported under.</param>
    /// <param name="message">What is wrong, in a sentence.</param>
    public LintingDiagnostic Diagnose(int offset, LintingCode code, string message)
    {
        ArgumentNullException.ThrowIfNull(code);

        var (line, column) = Map.Locate(offset);

        return new LintingDiagnostic(Path, line, column, code.DefaultSeverity, code, message);
    }

    // A byte order mark would offset every position that follows it, so it leaves before anything is measured.
    internal static byte[] WithoutByteOrderMark(byte[] content)
        => content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF
            ? content[3..]
            : content;

    private static void ReadRoot(ref Utf8JsonReader reader, List<ConfigIgnoreDiagnostic> ignoreDiagnostics, List<string> excludeFiles, List<ConfigLocaleSource> localeSources, List<ConfigFormatSelection> formats, Hints hints, List<ConfigMalformedValue> malformedValues)
    {
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var nameOffset = (int)reader.TokenStartIndex;
            var name = reader.GetString() ?? string.Empty;

            if (!reader.Read())
            {
                return;
            }

            switch (name)
            {
                case IgnoreDiagnosticsKey:
                    ReadIgnoreDiagnostics(ref reader, ignoreDiagnostics, malformedValues);
                    break;
                case ExcludeFilesKey:
                    ReadExcludeFiles(ref reader, excludeFiles, malformedValues);
                    break;
                case LocaleSourcesKey:
                    ReadLocaleSources(ref reader, localeSources, malformedValues);
                    break;
                case FormatsKey:
                    ReadFormats(ref reader, formats, malformedValues);
                    break;
                case HintsKey:
                    ReadHints(ref reader, hints, malformedValues);
                    break;
                default:
                    malformedValues.Add(new ConfigMalformedValue(nameOffset, $"'{name}' is not an entry this file defines; it reads {FormatKeys()}."));
                    reader.Skip();
                    break;
            }
        }
    }

    private static string FormatKeys()
        => string.Join(", ", new[] { IgnoreDiagnosticsKey, ExcludeFilesKey, LocaleSourcesKey, FormatsKey, HintsKey }.Select(key => $"'{key}'"));

    private static void ReadHints(ref Utf8JsonReader reader, Hints hints, List<ConfigMalformedValue> malformedValues)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{HintsKey}' is not an object; it holds '{LocaleHintsFile.LocaleMembersKey}' and '{LocaleHintsFile.LocaleKeysKey}'."));
            reader.Skip();

            return;
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var nameOffset = (int)reader.TokenStartIndex;
            var name = reader.GetString() ?? string.Empty;

            if (!reader.Read())
            {
                return;
            }

            switch (name)
            {
                case LocaleHintsFile.LocaleMembersKey:
                    LocaleHintsFile.ReadLocaleMembers(ref reader, hints.LocaleMembers, malformedValues);
                    break;
                case LocaleHintsFile.LocaleKeysKey:
                    LocaleHintsFile.ReadLocaleKeys(ref reader, hints.LocaleKeys, malformedValues);
                    break;
                default:
                    malformedValues.Add(new ConfigMalformedValue(nameOffset, $"'{name}' is not an entry '{HintsKey}' defines; it reads '{LocaleHintsFile.LocaleMembersKey}' and '{LocaleHintsFile.LocaleKeysKey}'."));
                    reader.Skip();
                    break;
            }
        }
    }

    private static void ReadIgnoreDiagnostics(ref Utf8JsonReader reader, List<ConfigIgnoreDiagnostic> ignoreDiagnostics, List<ConfigMalformedValue> malformedValues)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{IgnoreDiagnosticsKey}' is not an object; it pairs a glob with the rules it leaves out."));
            reader.Skip();

            return;
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var globOffset = (int)reader.TokenStartIndex;
            var glob = reader.GetString() ?? string.Empty;

            if (!reader.Read())
            {
                return;
            }

            if (glob.Length == 0)
            {
                malformedValues.Add(new ConfigMalformedValue(globOffset, EmptyGlob));
                reader.Skip();

                continue;
            }

            if (reader.TokenType != JsonTokenType.StartArray)
            {
                malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{glob}' is not a list of text; it lists rule identifiers."));
                reader.Skip();

                continue;
            }

            ignoreDiagnostics.Add(new ConfigIgnoreDiagnostic(glob, globOffset, ReadEntries(ref reader, malformedValues)));
        }
    }

    // An array is read through to its end either way, so a malformed item is skipped rather than abandoning the rest.
    private static List<ConfigIgnoreDiagnosticEntry> ReadEntries(ref Utf8JsonReader reader, List<ConfigMalformedValue> malformedValues)
    {
        var entries = new List<ConfigIgnoreDiagnosticEntry>();

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                entries.Add(new ConfigIgnoreDiagnosticEntry(reader.GetString() ?? string.Empty, (int)reader.TokenStartIndex));
            }
            else
            {
                malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, "a rule identifier is not text."));
                reader.Skip();
            }
        }

        return entries;
    }

    // A line pairs a glob with the sources a file it matches may come from, and an unknown source is reported without stopping the list.
    private static void ReadLocaleSources(ref Utf8JsonReader reader, List<ConfigLocaleSource> localeSources, List<ConfigMalformedValue> malformedValues)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{LocaleSourcesKey}' is not an object; it pairs a glob with the sources a file it matches may come from."));
            reader.Skip();

            return;
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var globOffset = (int)reader.TokenStartIndex;
            var glob = reader.GetString() ?? string.Empty;

            if (!reader.Read())
            {
                return;
            }

            if (glob.Length == 0)
            {
                malformedValues.Add(new ConfigMalformedValue(globOffset, EmptyGlob));
                reader.Skip();
                continue;
            }

            if (reader.TokenType != JsonTokenType.StartArray)
            {
                malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{glob}' is not a list of text; it lists sources."));
                reader.Skip();
                continue;
            }

            localeSources.Add(new ConfigLocaleSource(glob, globOffset, ReadSources(ref reader, malformedValues)));
        }
    }

    // A source is spelled as the runtime names the place, lowercase.
    private static LocaleSources ReadSources(ref Utf8JsonReader reader, List<ConfigMalformedValue> malformedValues)
    {
        LocaleSources allowed = default;

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, "a source is not text."));
                reader.Skip();
                continue;
            }

            var text = reader.GetString() ?? string.Empty;
            if (LocaleSourceNames.Parse(text) is { } source)
            {
                allowed |= source;
            }
            else
            {
                malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{text}' is not a source; the sources are {string.Join(", ", LocaleSourceNames.All.Select(name => $"'{name}'"))}."));
            }
        }

        return allowed;
    }

    private static void ReadFormats(ref Utf8JsonReader reader, List<ConfigFormatSelection> formats, List<ConfigMalformedValue> malformedValues)
    {
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{FormatsKey}' is not an object; it pairs a glob with the format a project it matches reads each extension through."));
            reader.Skip();

            return;
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var globOffset = (int)reader.TokenStartIndex;
            var glob = reader.GetString() ?? string.Empty;

            if (!reader.Read())
            {
                return;
            }

            if (glob.Length == 0)
            {
                malformedValues.Add(new ConfigMalformedValue(globOffset, EmptyGlob));
                reader.Skip();
                continue;
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{glob}' is not an object; it pairs an extension with a format."));
                reader.Skip();
                continue;
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var extensionOffset = (int)reader.TokenStartIndex;
                var extension = reader.GetString() ?? string.Empty;

                if (!reader.Read())
                {
                    return;
                }

                if (!IsExtension(extension))
                {
                    malformedValues.Add(new ConfigMalformedValue(extensionOffset, $"'{extension}' is not an extension; one is a dot and the end of a file's name, such as '.json'."));
                    reader.Skip();
                    continue;
                }

                if (reader.TokenType != JsonTokenType.String || reader.GetString() is not { Length: > 0 } name)
                {
                    malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"The format for '{extension}' names no type; it is a format's type's full name, and its assembly's after a comma where two assemblies declare one."));
                    reader.Skip();
                    continue;
                }

                formats.Add(new ConfigFormatSelection(glob, globOffset, extension, name, (int)reader.TokenStartIndex));
            }
        }
    }

    // An extension ends a file's name, so it holds nothing a name cannot and nothing a glob would read as a wildcard.
    private static bool IsExtension(string extension)
        => extension.Length > 1
            && extension[0] == '.'
            && extension.IndexOfAny(['*', '?', '/', '\\']) < 0
            && extension.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) < 0;

    private static void ReadExcludeFiles(ref Utf8JsonReader reader, List<string> excludeFiles, List<ConfigMalformedValue> malformedValues)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, $"'{ExcludeFilesKey}' is not a list of text; it lists globs."));
            reader.Skip();

            return;
        }

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, "a glob is not text."));
                reader.Skip();
            }
            else if (reader.GetString() is { Length: > 0 } glob)
            {
                excludeFiles.Add(glob);
            }
            else
            {
                malformedValues.Add(new ConfigMalformedValue((int)reader.TokenStartIndex, EmptyGlob));
            }
        }
    }

    // The two lists of a hints entry, filled as the entry is read.
    private sealed class Hints
    {
        public List<ConfigLocaleMember> LocaleMembers { get; } = [];

        public List<ConfigLocaleKey> LocaleKeys { get; } = [];
    }
}
