namespace Forma.Locali.Tests.Support.Formats;

using Microsoft.CodeAnalysis;

/// <summary>Builds assemblies declaring locale file formats through the core's attribute, as a backend's package or project hands one to a project.</summary>
public static class LocaleBackendTestFactory
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<MetadataReference>> SharedBackends = new(StringComparer.Ordinal);

    /// <summary>The metadata of an assembly declaring a format of its own for an extension.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    /// <param name="typeName">The format's type's full name, which the assembly declares.</param>
    /// <param name="extension">The extension the attribute gives the format's files.</param>
    public static MetadataReference Declaring(string assemblyName, string typeName, string extension)
    {
        ArgumentException.ThrowIfNullOrEmpty(typeName);

        var dot = typeName.LastIndexOf('.', StringComparison.Ordinal);

        return CompilationTestFactory.MetadataOf(CompilationTestFactory.Referencing(
            assemblyName,
            [],
            $$"""
            [assembly: Forma.Framework.Localization.Files.LocaleFileFormat(typeof({{typeName}}), "{{extension}}")]

            namespace {{typeName[..dot]}}
            {
                public sealed class {{typeName[(dot + 1)..]}};
            }
            """));
    }

    /// <summary>The metadata of an assembly declaring, for an extension, a format another assembly declares.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    /// <param name="backend">The assembly declaring the format's type.</param>
    /// <param name="typeName">The format's type's full name.</param>
    /// <param name="extension">The extension the attribute gives the format's files.</param>
    public static MetadataReference Redeclaring(string assemblyName, MetadataReference backend, string typeName, string extension)
        => CompilationTestFactory.MetadataOf(CompilationTestFactory.Referencing(
            assemblyName,
            [backend],
            $"""[assembly: Forma.Framework.Localization.Files.LocaleFileFormat(typeof({typeName}), "{extension}")]"""));

    /// <summary>The source of a backend declaring <c>Contoso.Backend.LineFormat</c>, which reads a file of <c>name=value</c> lines, its first naming <c>$localization</c>.</summary>
    /// <param name="modifiers">The type's modifiers and the name it is declared under.</param>
    /// <param name="constructor">The type's constructor, or none.</param>
    /// <param name="extension">The extension the format gives its files.</param>
    /// <param name="declaredExtension">The extension the assembly's attribute declares the format for.</param>
    /// <param name="interfaces">The interfaces the type implements.</param>
    /// <param name="declaredType">The type the assembly's attribute declares, as <c>typeof</c> names it.</param>
    /// <param name="reading">A statement run first in reading a file, or none.</param>
    /// <param name="inspecting">A statement run first in inspecting a file, which reading runs too, or none.</param>
    public static string LineBackend(
        string modifiers = "public sealed class LineFormat",
        string constructor = "",
        string extension = ".loc",
        string declaredExtension = ".loc",
        string interfaces = "ILocaleFileFormat, ILocaleFileInspector",
        string declaredType = "Contoso.Backend.LineFormat",
        string reading = "",
        string inspecting = "")
        => $$"""
            using System.Collections.Generic;
            using System.IO;
            using Forma.Framework.Localization.Files;

            [assembly: LocaleFileFormat(typeof({{declaredType}}), "{{declaredExtension}}")]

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

    /// <summary>A backend's assembly written once for the test process as its build writes it, so a run can load it while the test's own directory stays free to remove.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    /// <param name="source">The backend's source.</param>
    /// <param name="references">The references beside the test run's own.</param>
    public static MetadataReference Shared(string assemblyName, string source, params MetadataReference[] references)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);
        ArgumentNullException.ThrowIfNull(source);

        var key = string.Join('\n', [assemblyName, source, .. references.Select(reference => reference.Display)]);

        return SharedBackends.GetOrAdd(key, _ => new Lazy<MetadataReference>(() => Written(
            Path.Combine(TempDirectory.ForProcess, Guid.NewGuid().ToString("N"), $"{assemblyName}.dll"),
            source,
            references))).Value;
    }

    /// <summary>A backend's assembly written to a file as its build writes it, so a run can load it.</summary>
    /// <param name="path">The file to write the assembly to.</param>
    /// <param name="source">The backend's source.</param>
    /// <param name="references">The references beside the test run's own.</param>
    public static MetadataReference Written(string path, string source, params MetadataReference[] references)
        => CompilationTestFactory.WrittenTo(CompilationTestFactory.Referencing(Path.GetFileNameWithoutExtension(path), references, source), path);

    /// <summary>A project's compilation referencing the backends given beside everything the test run loaded, Forma's JSON backend among it.</summary>
    /// <param name="backends">The backends the project references.</param>
    public static Compilation Using(params MetadataReference[] backends)
        => CompilationTestFactory.Referencing("Scratch", backends, "namespace Scratch; public sealed class Widget;");

    /// <summary>A compilation without Forma's JSON backend, so the project resolves only the backends it references beside it.</summary>
    /// <param name="compilation">The compilation, referencing everything the test run loaded.</param>
    public static Compilation WithoutJson(Compilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        return compilation.RemoveReferences(compilation.References.Where(reference =>
            reference is PortableExecutableReference { FilePath: { } path }
            && Path.GetFileNameWithoutExtension(path).Equals("Forma.Framework.Localization.Json", StringComparison.Ordinal)));
    }
}
