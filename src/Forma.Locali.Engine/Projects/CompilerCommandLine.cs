namespace Forma.Locali.Projects;

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Reflection;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Microsoft.CodeAnalysis.VisualBasic;

/// <summary>Builds the compilation a compiler command line describes, with its source generators run, as the compiler itself would.</summary>
internal static class CompilerCommandLine
{
    // Every project of a run references the same framework assemblies, which are read from disk once.
    private static readonly ConcurrentDictionary<(string Path, MetadataReferenceProperties Properties), MetadataReference> References = new();

    /// <summary>The path of each assembly the arguments reference, as the compiler reads them.</summary>
    /// <param name="arguments">The arguments the project's build would hand the compiler.</param>
    /// <param name="projectDirectory">The folder relative paths among the arguments start from.</param>
    /// <param name="language">The language the arguments are written for, as <see cref="LanguageNames"/> spells it.</param>
    public static IReadOnlyList<string> ReferencedAssemblies(IReadOnlyList<string> arguments, string projectDirectory, string language)
    {
        var parsed = Frontend.For(language).Parser.Parse(arguments, projectDirectory, sdkDirectory: null, additionalReferenceDirectories: null);

        return [.. parsed.MetadataReferences.Select(reference => reference.Reference)];
    }

    /// <summary>The reference to the assembly at a path, read from disk once for every project referencing it.</summary>
    /// <param name="path">The assembly's full path.</param>
    public static MetadataReference ReferenceTo(string path)
        => References.GetOrAdd((path, MetadataReferenceProperties.Assembly), static key => MetadataReference.CreateFromFile(key.Path, key.Properties));

    /// <summary>The compilation the arguments describe, its generators' output included.</summary>
    /// <param name="arguments">The arguments the project's build would hand the compiler.</param>
    /// <param name="projectDirectory">The folder relative paths among the arguments start from.</param>
    /// <param name="builtAssemblies">The assembly each referenced project's build wrote, keyed by the path of the reference assembly it is read in place of where that one is missing.</param>
    /// <param name="projectReferences">What stands in for each referenced project whose built assembly is missing, keyed by that assembly's path: its compilation, or the reference assembly the run compiled for it.</param>
    /// <param name="language">The language the arguments are written for, as <see cref="LanguageNames"/> spells it.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    public static Compilation Compile(
        IReadOnlyList<string> arguments,
        string projectDirectory,
        IReadOnlyDictionary<string, string> builtAssemblies,
        IReadOnlyDictionary<string, MetadataReference> projectReferences,
        string language,
        CancellationToken cancellationToken)
    {
        var frontend = Frontend.For(language);
        var parsed = frontend.Parser.Parse(arguments, projectDirectory, sdkDirectory: null, additionalReferenceDirectories: null);

        // Parsing is processor-bound and each file is independent, so the trees are built across cores.
        var trees = parsed.SourceFiles
            .Where(file => File.Exists(file.Path))
            .AsParallel()
            .AsOrdered()
            .WithCancellation(cancellationToken)
            .Select(file => frontend.Parse(Read(file.Path), parsed.ParseOptions, file.Path, cancellationToken));

        var compilation = frontend.Create(
            parsed.CompilationName,
            trees,
            GetReferences(parsed, builtAssemblies, projectReferences),
            parsed.CompilationOptions);

        var loader = new GeneratorLoader();
        var generators = parsed.AnalyzerReferences
            .Where(reference => File.Exists(reference.FilePath))
            .SelectMany(reference => new AnalyzerFileReference(reference.FilePath, loader).GetGenerators(language))
            .ToImmutableArray();

        if (generators.IsEmpty)
        {
            return compilation;
        }

        var additionalTexts = parsed.AdditionalFiles
            .Where(file => File.Exists(file.Path))
            .Select(file => (AdditionalText)new FileAdditionalText(file.Path))
            .ToImmutableArray();

        var configs = AnalyzerConfigSet.Create(
            parsed.AnalyzerConfigPaths.Where(File.Exists).Select(path => AnalyzerConfig.Parse(Read(path), path)).ToList());

        frontend
            .Drive(generators, additionalTexts, parsed.ParseOptions, new ConfigOptionsProvider(configs))
            .RunGeneratorsAndUpdateCompilation(compilation, out var generated, out _, cancellationToken);

        return generated;
    }

    // A referenced project missing its reference assembly is read from the assembly its build wrote, and one that was never built,
    // with no assembly on disk, from what stands in for it.
    private static IEnumerable<MetadataReference> GetReferences(
        CommandLineArguments parsed,
        IReadOnlyDictionary<string, string> builtAssemblies,
        IReadOnlyDictionary<string, MetadataReference> projectReferences)
    {
        foreach (var reference in parsed.MetadataReferences)
        {
            var assembly = File.Exists(reference.Reference) ? reference.Reference : builtAssemblies.GetValueOrDefault(reference.Reference);
            if (assembly is not null)
            {
                yield return References.GetOrAdd((assembly, reference.Properties), static key => MetadataReference.CreateFromFile(key.Path, key.Properties));
            }
            else if (projectReferences.TryGetValue(reference.Reference, out var referenced))
            {
                yield return referenced.WithProperties(MetadataReferenceProperties.Assembly.WithAliases(reference.Properties.Aliases).WithEmbedInteropTypes(reference.Properties.EmbedInteropTypes));
            }
        }
    }

    private static SourceText Read(string path)
    {
        using var stream = File.OpenRead(path);

        return SourceText.From(stream);
    }

    // Each language has a parser, a tree, a compilation and a generator driver of its own; everything between them is one path.
    private sealed record Frontend(
        CommandLineParser Parser,
        Func<SourceText, ParseOptions, string, CancellationToken, SyntaxTree> Parse,
        Func<string?, IEnumerable<SyntaxTree>, IEnumerable<MetadataReference>, CompilationOptions, Compilation> Create,
        Func<ImmutableArray<ISourceGenerator>, ImmutableArray<AdditionalText>, ParseOptions, AnalyzerConfigOptionsProvider, GeneratorDriver> Drive)
    {
        private static readonly Frontend CSharp = new(
            CSharpCommandLineParser.Default,
            static (text, options, path, cancellationToken) => CSharpSyntaxTree.ParseText(text, (CSharpParseOptions)options, path, cancellationToken),
            static (name, trees, references, options) => CSharpCompilation.Create(name, trees, references, (CSharpCompilationOptions)options),
            static (generators, additionalTexts, options, provider) => CSharpGeneratorDriver.Create(generators, additionalTexts, (CSharpParseOptions)options, provider));

        private static readonly Frontend VisualBasic = new(
            VisualBasicCommandLineParser.Default,
            static (text, options, path, cancellationToken) => VisualBasicSyntaxTree.ParseText(text, (VisualBasicParseOptions)options, path, cancellationToken),
            static (name, trees, references, options) => VisualBasicCompilation.Create(name, trees, references, (VisualBasicCompilationOptions)options),
            static (generators, additionalTexts, options, provider) => VisualBasicGeneratorDriver.Create(generators, additionalTexts, (VisualBasicParseOptions)options, provider));

        public static Frontend For(string language)
            => language switch
            {
                LanguageNames.CSharp => CSharp,
                LanguageNames.VisualBasic => VisualBasic,
                _ => throw new ArgumentOutOfRangeException(nameof(language), language, "The SDK's compiler reads no such language."),
            };
    }

    // A generator's dependencies sit beside it, which loading it from its own path resolves.
    private sealed class GeneratorLoader : IAnalyzerAssemblyLoader
    {
        public void AddDependencyLocation(string fullPath)
        {
        }

        public Assembly LoadFromPath(string fullPath)
            => Assembly.LoadFrom(fullPath);
    }

    private sealed class FileAdditionalText(string path) : AdditionalText
    {
        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancellationToken = default)
            => Read(Path);
    }

    // The build writes what a generator reads about the project and each file into config files, which the compiler serves back through this.
    private sealed class ConfigOptionsProvider(AnalyzerConfigSet configs) : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new ConfigOptions(configs.GlobalConfigOptions.AnalyzerOptions);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree)
            => new ConfigOptions(configs.GetOptionsForSourcePath(tree.FilePath).AnalyzerOptions);

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
            => new ConfigOptions(configs.GetOptionsForSourcePath(textFile.Path).AnalyzerOptions);
    }

    private sealed class ConfigOptions(ImmutableDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, out string value)
            => values.TryGetValue(key, out value!);
    }
}
