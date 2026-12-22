namespace Forma.Locali.Projects;

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Channels;

using Forma.Framework.Localization.Files;
using Forma.Locali.Cli;

using Microsoft.Build.Construction;
using Microsoft.Build.Exceptions;
using Microsoft.Build.Execution;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Microsoft.Extensions.Options;

using ProjectCollection = Microsoft.Build.Evaluation.ProjectCollection;

/// <summary>Loads projects through MSBuild, with the Razor generator's C# in each compilation.</summary>
/// <param name="options">What the command line asked for, the properties every project is loaded with among it.</param>
public sealed class MSBuildProjectLoader(IOptions<LinterOptions> options) : IProjectLoader
{
    private const string RazorSuffix = "_razor.g.cs";
    private const string PrepareResourceNamesTarget = "PrepareResourceNames";

    // The target Forma's build answers with the formats reaching a project, each a LocaleFileFormat item.
    private const string LocaleFileFormatsTarget = "GetLocaleFileFormats";

    // The build hands each language's compiler its arguments under an item named for that compiler. F# is built for its formats, its
    // items, its references and the call of its compiler alone, since the run reads no F# code.
    private static readonly ProjectLanguage FSharp = new("F#", "FscCommandLineArgs", IsCompiled: false);

    private static readonly Dictionary<string, ProjectLanguage> Languages = new(StringComparer.OrdinalIgnoreCase)
    {
        [".csproj"] = new(LanguageNames.CSharp, "CscCommandLineArgs"),
        [".vbproj"] = new(LanguageNames.VisualBasic, "VbcCommandLineArgs"),
        [".fsproj"] = FSharp,
    };

    // .NET's own framework, which a backend's load context binds to the one Locali runs on.
    private const string NetCoreFramework = "Microsoft.NETCore.App";

    // The targets run in one build: a second build of the same instance fails, and the compiler's arguments with it. The SDK's ResGen
    // generates each strongly typed resource class and hands it to the compiler, as a build does; the rest of PrepareResources, WPF's
    // markup passes among them, needs the assembly a load never builds.
    private static readonly string[] Targets = [PrepareResourceNamesTarget, "ResGen", "Compile", "CoreCompile"];

    // A design-time build runs the project's own targets up to the compiler and stops short of it, handing back what it would have been given,
    // and finds each reference's dependencies, as a build does, since a backend loads them from the files the build copies. Its reference
    // resolution reports what it fails on, as a build's does, where a design-time build would leave the reference out silently.
    private static readonly Dictionary<string, string> DesignTimeProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DesignTimeBuild"] = "true",
        ["BuildingInsideVisualStudio"] = "true",
        ["BuildProjectReferences"] = "false",
        ["SkipCompilerExecution"] = "true",
        ["ProvideCommandLineArgs"] = "true",
        ["_ResolveReferenceDependencies"] = "true",
        ["ResolveAssemblyReferencesSilent"] = "false",
    };

    private readonly IReadOnlyDictionary<string, string> _properties = options?.Value.Properties ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc />
    public IAsyncEnumerable<LoadedProject> LoadAsync(IEnumerable<string> paths, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);

        // MSBuild builds one project after another on a thread of its own, and the compiler turns each built project
        // into a compilation on the cores beside it, several at a time, so the caller reads one while others load.
        var built = Channel.CreateUnbounded<BuiltProject>(new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });
        var loaded = Channel.CreateUnbounded<LoadedProject>(new UnboundedChannelOptions { SingleReader = true });

        var building = Task.Run(() => Build(paths, built.Writer, cancellationToken), cancellationToken);
        var compiling = Task.Run(() => CompileAsync(built.Reader, loaded.Writer, cancellationToken), cancellationToken);

        Complete(building, built.Writer, cancellationToken);
        Complete(compiling, loaded.Writer, cancellationToken);

        return loaded.Reader.ReadAllAsync(cancellationToken);
    }

    // A stage that fails or is cancelled ends its channel with the reason, so whoever reads past it fails the same way.
    private static void Complete<T>(Task stage, ChannelWriter<T> writer, CancellationToken cancellationToken)
        => _ = stage.ContinueWith(
            task => writer.Complete(task.IsCanceled ? new OperationCanceledException(cancellationToken) : task.Exception?.GetBaseException()),
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    private void Build(IEnumerable<string> paths, ChannelWriter<BuiltProject> built, CancellationToken cancellationToken)
    {
        // One collection serves the whole load, so the SDK's targets are parsed once rather than once per project.
        using var collection = new ProjectCollection(GetBaseProperties());
        var errors = new BuildErrors();
        var run = new LoadRun(collection, built, errors);

        // One build session serves the whole load too, so what MSBuild resolves for one project, its SDKs and
        // assembly references among it, is kept for the next rather than discarded with a session of its own.
        var manager = BuildManager.DefaultBuildManager;
        manager.BeginBuild(new BuildParameters(collection) { MaxNodeCount = 1, EnableNodeReuse = false, Loggers = [errors] });

        try
        {
            foreach (var path in paths.SelectMany(GetProjectPaths).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();

                // A project in another language is one the linter cannot read, and stands in the run as one that did not load, so what it builds is not taken for absent.
                if (!Languages.TryGetValue(Path.GetExtension(path), out var language))
                {
                    built.TryWrite(new BuiltProject(path, null, [], null, false, null, null, null, []));
                    continue;
                }

                Evaluate(path, language, run, cancellationToken);
            }
        }
        finally
        {
            manager.EndBuild();
        }
    }

    private static IEnumerable<string> GetProjectPaths(string path)
        => Path.GetExtension(path).StartsWith(".sln", StringComparison.OrdinalIgnoreCase)
            ? SolutionFile.Parse(Path.GetFullPath(path)).ProjectsInOrder
                .Where(project => project.ProjectType == SolutionProjectType.KnownToBeMSBuildFormat)
                .Select(project => project.AbsolutePath)
            : [path];

    // One evaluation answers for the compilation and the embedded names alike, so the two never describe different builds.
    private BuiltProject? Evaluate(string path, ProjectLanguage language, LoadRun run, CancellationToken cancellationToken, string? targetFramework = null)
    {
        if (run.Evaluated.TryGetValue(path, out var known))
        {
            return known;
        }

        // A project met again while it is still being evaluated references itself in a circle, and is left out of it.
        run.Evaluated[path] = null;

        var properties = GetBaseProperties();
        if (targetFramework is not null)
        {
            properties["TargetFramework"] = targetFramework;
        }

        ProjectInstance instance;
        try
        {
            instance = run.Collection.LoadProject(path, properties, toolsVersion: null).CreateProjectInstance();
        }
        catch (InvalidProjectFileException)
        {
            return run.Emit(new BuiltProject(path, language, [], null, false, null, null, null, []));
        }

        // A project built for several frameworks compiles once per framework, so the first stands for it.
        if (targetFramework is null
            && instance.GetPropertyValue("TargetFramework").Length == 0
            && instance.GetPropertyValue("TargetFrameworks").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) is [var first, ..])
        {
            run.Evaluated.Remove(path);

            return Evaluate(path, language, run, cancellationToken, first);
        }

        // Each target answers for itself, so a project that does not compile may still name what it embeds, and the reverse. A project
        // importing Forma's build answers with its formats too.
        var hasLocaleFileFormatsTarget = instance.Targets.ContainsKey(LocaleFileFormatsTarget);
        string[] targets = hasLocaleFileFormatsTarget ? [.. Targets, LocaleFileFormatsTarget] : Targets;
        var result = BuildManager.DefaultBuildManager.BuildRequest(
            new BuildRequestData(instance, targets, hostServices: null, BuildRequestDataFlags.ProvideProjectStateAfterBuild));

        instance = result.ProjectStateAfterBuild ?? instance;
        var resources = result.ResultsByTarget is { } results
            && results.TryGetValue(PrepareResourceNamesTarget, out var naming)
            && naming.ResultCode == TargetResultCode.Success
            ? GetResources(instance)
            : null;

        string[] arguments = language.IsCompiled ? [.. instance.GetItems(language.ArgumentsItem).Select(item => item.EvaluatedInclude)] : [];
        var rootNamespace = instance.GetPropertyValue("RootNamespace") is { Length: > 0 } declared ? declared : null;
        var isLocalePack = instance.GetPropertyValue("IsLocalePack").Equals("true", StringComparison.OrdinalIgnoreCase);

        var builtAssemblies = GetBuiltAssemblies(instance);
        var missingAssemblies = !language.IsCompiled
            ? []
            : CompilerCommandLine.ReferencedAssemblies(arguments, Path.GetDirectoryName(path)!, language.Name)
                .Where(assembly => !File.Exists(assembly) && !builtAssemblies.ContainsKey(assembly))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // A referenced project of a never-built tree is built first, so its compilation is under way before the one that reads it.
        var references = missingAssemblies.Count == 0 ? [] : GetProjectReferences(instance, language, missingAssemblies, run, cancellationToken);

        return run.Emit(new BuiltProject(
            path,
            language,
            arguments,
            rootNamespace,
            isLocalePack,
            resources,
            instance.GetPropertyValue("TargetPath"),
            instance.GetPropertyValue("TargetRefPath"),
            references,
            GetRuntimeAssemblyPaths(instance),
            instance.GetPropertyValue("IsTestProject").Equals("true", StringComparison.OrdinalIgnoreCase),
            GetPackages(instance),
            IsRestored(instance))
        {
            LocalizationRuntime = GetLocalizationRuntime(instance, LocalizationRuntime.AssemblyFileName),
            LocalizationPackages = GetLocalizationPackages(instance),
            ReferenceCompilation = language.IsCompiled ? null : GetReferenceCompilation(instance, language),
            FSharpCompiler = language == FSharp ? GetFSharpCompilerCall(instance, path) : null,
            LocaleFileFormats = GetLocaleFileFormats(result),
            HasLocaleFileFormatsTarget = hasLocaleFileFormatsTarget,
            BuildError = run.Errors.FirstOf(path),
            DefaultItemExcludes = Patterns(instance, "DefaultItemExcludes"),
            DefaultExcludesInProjectFolder = Patterns(instance, "DefaultExcludesInProjectFolder"),
            RuntimeAssets = GetRuntimeAssets(instance),
            ReferencedProjects = GetReferencedProjects(instance),
            BuiltAssemblies = builtAssemblies,
            MissingAssemblies = missingAssemblies,
        });
    }

    // The compiler is handed a referenced project's reference assembly from where a design-time build of that project would write it,
    // which a host may keep apart from its build's; where it is missing, the assembly the project's build wrote is read in its place.
    private static Dictionary<string, BuiltAssembly> GetBuiltAssemblies(ProjectInstance instance)
    {
        var builtAssemblies = new Dictionary<string, BuiltAssembly>(StringComparer.OrdinalIgnoreCase);
        foreach (var reference in instance.GetItems("ReferencePathWithRefAssemblies"))
        {
            if (reference.GetMetadataValue("MSBuildSourceProjectFile") is { Length: > 0 } project
                && reference.GetMetadataValue("OriginalPath") is { Length: > 0 } assembly
                && !File.Exists(reference.EvaluatedInclude)
                && File.Exists(assembly))
            {
                builtAssemblies[reference.EvaluatedInclude] = new BuiltAssembly(Path.GetFullPath(project), Path.GetFullPath(assembly));
            }
        }

        return builtAssemblies;
    }

    // A project's references are evaluated only where an assembly it references is missing, which is a tree that was never built. A
    // compilation in the referencing project's own language can stand in, since Roslyn takes no other's as a reference, and so can the
    // reference assembly the SDK's F# compiler writes for an F# project whose assembly is the one missing.
    private List<BuiltProject> GetProjectReferences(
        ProjectInstance instance,
        ProjectLanguage language,
        HashSet<string> missingAssemblies,
        LoadRun run,
        CancellationToken cancellationToken)
    {
        var references = new List<BuiltProject>();
        var unbuilt = instance.GetItems("ReferencePathWithRefAssemblies")
            .Where(reference => missingAssemblies.Contains(reference.EvaluatedInclude))
            .Select(reference => reference.GetMetadataValue("MSBuildSourceProjectFile"))
            .Where(project => project.Length > 0)
            .Select(Path.GetFullPath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var reference in instance.GetItems("ProjectReference"))
        {
            var referencePath = Path.GetFullPath(reference.GetMetadataValue("FullPath"));
            if (Languages.TryGetValue(Path.GetExtension(referencePath), out var referencedLanguage)
                && (referencedLanguage.Name == language.Name || (referencedLanguage == FSharp && unbuilt.Contains(referencePath)))
                && Evaluate(referencePath, referencedLanguage, run, cancellationToken) is { } referenced)
            {
                references.Add(referenced);
            }
        }

        return references;
    }

    // Each built project compiles on a core of its own, once every project whose compilation stands in for an assembly it lacks has.
    private static async Task CompileAsync(ChannelReader<BuiltProject> built, ChannelWriter<LoadedProject> loaded, CancellationToken cancellationToken)
    {
        var compiling = new Dictionary<string, Task<LoadedProject>>(StringComparer.OrdinalIgnoreCase);
        using var lanes = new SemaphoreSlim(Environment.ProcessorCount);
        var fsharp = new FSharpReferenceAssemblies();
        await using (fsharp.ConfigureAwait(false))
        {
            try
            {
                await foreach (var project in built.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                {
                    var references = project.References.Select(reference => (reference, compiling[reference.Path])).ToArray();

                    compiling[project.Path] = Task.Run(() => CompileAsync(project, references, lanes, fsharp, loaded, cancellationToken), cancellationToken);
                }
            }
            finally
            {
                // Every compile under way runs to its end before the stage does, so nothing is torn down under one.
                await Task.WhenAll(compiling.Values).ConfigureAwait(false);
            }
        }
    }

    private static async Task<LoadedProject> CompileAsync(
        BuiltProject project,
        IReadOnlyList<(BuiltProject Built, Task<LoadedProject> Loading)> references,
        SemaphoreSlim lanes,
        FSharpReferenceAssemblies fsharp,
        ChannelWriter<LoadedProject> loaded,
        CancellationToken cancellationToken)
    {
        // A referenced project the project lacks the assembly of stands in for it under each path the build would have written it to:
        // its compilation, or, for an F# project, the reference assembly compiled for it, where its compiler writes one. The F# compiles
        // run together, and each ends before any is read.
        var lacking = references
            .Select(reference => (reference.Built, reference.Loading, Assemblies: AssembliesOf(reference.Built)))
            .Where(reference => reference.Assemblies.Any(project.MissingAssemblies.Contains))
            .Select(reference => (reference.Built, reference.Loading, reference.Assemblies, Compiling: reference.Built.FSharpCompiler is { } call ? fsharp.CompileAsync(call, cancellationToken) : null))
            .ToArray();
        await Task.WhenAll(lacking.Select(reference => reference.Compiling).OfType<Task<MetadataReference?>>()).ConfigureAwait(false);

        var standIns = new Dictionary<string, MetadataReference>(StringComparer.OrdinalIgnoreCase);
        var compiledFromSource = new List<string>();
        foreach (var (built, loading, assemblies, compiling) in lacking)
        {
            var standIn = compiling is not null
                ? await compiling.ConfigureAwait(false)
                : (await loading.ConfigureAwait(false)).Compilation?.ToMetadataReference();

            if (standIn is null)
            {
                continue;
            }

            foreach (var assembly in assemblies)
            {
                standIns[assembly] = standIn;
            }

            compiledFromSource.Add(built.Path);
        }

        await lanes.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var result = Load(project, standIns, cancellationToken);
            var isCompiled = result.Compilation is not null;
            result = result with
            {
                RuntimeAssemblyPaths = project.RuntimeAssemblyPaths ?? new Dictionary<string, string>(),
                RuntimeAssets = project.RuntimeAssets,
                IsTestProject = project.IsTestProject,
                Packages = project.Packages ?? [],
                LocalizationRuntime = project.LocalizationRuntime,
                LocalizationPackages = project.LocalizationPackages,
                LocaleFileFormats = project.LocaleFileFormats,
                HasLocaleFileFormatsTarget = project.HasLocaleFileFormatsTarget,
                BuildError = project.BuildError,
                CopiedFiles = project.Resources?.CopiedFiles,
                CompiledResources = project.Resources?.CompiledFiles,
                ReferenceCompilation = project.ReferenceCompilation,
                ReferencedProjects = project.ReferencedProjects,
                DefaultItemExcludes = project.DefaultItemExcludes,
                DefaultExcludesInProjectFolder = project.DefaultExcludesInProjectFolder,
                TargetPath = project.TargetPath,
                IsRestored = project.IsRestored,
                IsEveryReferenceRead = project.MissingAssemblies.All(standIns.ContainsKey),
                ReferencesReadFromBuiltAssembly = isCompiled ? [.. project.BuiltAssemblies.Values.Select(built => built.ProjectPath).Distinct(StringComparer.OrdinalIgnoreCase)] : [],
                ReferencesCompiledFromSource = isCompiled ? compiledFromSource : [],
            };
            loaded.TryWrite(result);

            return result;
        }
        finally
        {
            lanes.Release();
        }
    }

    private static LoadedProject Load(BuiltProject project, IReadOnlyDictionary<string, MetadataReference> standIns, CancellationToken cancellationToken)
    {
        if (project.Language is not { } language)
        {
            return new LoadedProject(project.Path, null, HasGeneratedSources: false, HasRazorMarkup: false);
        }

        var builtAssemblies = project.BuiltAssemblies.ToDictionary(pair => pair.Key, pair => pair.Value.AssemblyPath, StringComparer.OrdinalIgnoreCase);
        var compilation = project.Arguments.Count == 0
            ? null
            : CompilerCommandLine.Compile(project.Arguments, Path.GetDirectoryName(project.Path)!, builtAssemblies, standIns, language.Name, cancellationToken);

        return Read(project.Path, language, compilation, project.RootNamespace, project.Resources?.Names, project.Resources?.SatelliteCultures, project.IsLocalePack, cancellationToken);
    }

    private static LoadedProject Read(
        string path,
        ProjectLanguage language,
        Compilation? compilation,
        string? rootNamespace,
        IReadOnlyDictionary<string, string>? resourceNames,
        IReadOnlyDictionary<string, string>? satelliteCultures,
        bool isLocalePack,
        CancellationToken cancellationToken)
    {
        var markup = HasMarkup(path, language);
        if (compilation is null)
        {
            return new LoadedProject(path, null, HasGeneratedSources: false, markup, rootNamespace, resourceNames, isLocalePack, satelliteCultures);
        }

        // Razor generates C# alone, so no other language's project has generated sources to look for.
        if (language.Name != LanguageNames.CSharp)
        {
            return new LoadedProject(path, compilation, HasGeneratedSources: false, markup, rootNamespace, resourceNames, isLocalePack, satelliteCultures);
        }

        // The generator ran with the compilation, in the compiler it was built against, which needs nothing on disk.
        if (compilation.SyntaxTrees.Any(tree => tree.FilePath.EndsWith(RazorSuffix, StringComparison.OrdinalIgnoreCase)))
        {
            return new LoadedProject(path, compilation, HasGeneratedSources: true, markup, rootNamespace, resourceNames, isLocalePack, satelliteCultures);
        }

        var emitted = Emitted(Path.GetDirectoryName(path)!);
        if (emitted.Count == 0)
        {
            return new LoadedProject(path, compilation, HasGeneratedSources: false, markup, rootNamespace, resourceNames, isLocalePack, satelliteCultures);
        }

        var parseOptions = compilation.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions;

        return new LoadedProject(path, compilation.AddSyntaxTrees(Parse(emitted, parseOptions, cancellationToken)), HasGeneratedSources: true, markup, rootNamespace, resourceNames, isLocalePack, satelliteCultures);
    }

    // Razor markup compiles to C#, so under any other language it is not the project's to lint.
    private static bool HasMarkup(string path, ProjectLanguage language)
        => language.Name == LanguageNames.CSharp
            && Path.GetDirectoryName(path) is { } folder
            && Directory.EnumerateFiles(folder, "*.razor", SearchOption.AllDirectories).Any();

    // Whether a file is embedded or copied beside the application is the project's items to say, and the build's own naming targets say what each is embedded as; and where; no folder's name can.
    private static EmbeddedResources GetResources(ProjectInstance instance)
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var satelliteCultures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var compiledFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in instance.GetItems("EmbeddedResource"))
        {
            var fullPath = Path.GetFullPath(item.GetMetadataValue("FullPath"));
            names[fullPath] = GetResourceName(item, out var satelliteCulture);
            if (satelliteCulture is not null)
            {
                satelliteCultures[fullPath] = satelliteCulture;
            }

            if (IsCompiled(item))
            {
                compiledFiles.Add(fullPath);
            }
        }

        // A file any item copies beside the output, or beside the published output, reaches an application's folder, however it was named.
        var copiedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in instance.GetItems("Content").Concat(instance.GetItems("None")))
        {
            if (IsCopied(item.GetMetadataValue("CopyToOutputDirectory")) || IsCopied(item.GetMetadataValue("CopyToPublishDirectory")))
            {
                copiedFiles.Add(Path.GetFullPath(item.GetMetadataValue("FullPath")));
            }
        }

        return new EmbeddedResources(names, satelliteCultures, copiedFiles, compiledFiles);
    }

    // The SDK compiles a resource typed Resx into a binary one, and types an untyped .resx or .restext resource Resx, as its
    // SplitResourcesByCulture target does.
    private static bool IsCompiled(ProjectItemInstance item)
        => item.GetMetadataValue("Type") is var type && type.Length > 0
            ? type.Equals("Resx", StringComparison.OrdinalIgnoreCase)
            : item.GetMetadataValue("Extension") is var extension
                && (extension.Equals(".resx", StringComparison.OrdinalIgnoreCase) || extension.Equals(".restext", StringComparison.OrdinalIgnoreCase));

    private static bool IsCopied(string copy)
        => copy.Length > 0 && !copy.Equals("Never", StringComparison.OrdinalIgnoreCase);

    // A project whose code the run doesn't compile stands as its references alone, once its build reaches its compiler, as a compiled
    // project's must, and under the name of the assembly its build writes.
    private static CSharpCompilation? GetReferenceCompilation(ProjectInstance instance, ProjectLanguage language)
        => instance.GetItems(language.ArgumentsItem).Count == 0
            ? null
            : CSharpCompilation.Create(
                instance.GetPropertyValue("AssemblyName") is { Length: > 0 } assemblyName ? assemblyName : null,
                references: instance.GetItems("ReferencePath").Select(item => item.GetMetadataValue("FullPath")).Where(File.Exists).Select(CompilerCommandLine.ReferenceTo));

    // The SDK's F# compiler, as the project's build runs it, with the arguments the build hands it. It's called only where the build
    // reaches it with the project restored and every reference and source the arguments name on disk, since elsewhere it can't write
    // the assembly, and not for a project whose build runs a compiler of its own.
    private static FSharpCompilerCall? GetFSharpCompilerCall(ProjectInstance instance, string path)
    {
        string[] arguments = [.. instance.GetItems(FSharp.ArgumentsItem).Select(item => item.EvaluatedInclude)];
        var output = arguments.LastOrDefault(argument => argument.StartsWith("-o:", StringComparison.Ordinal) || argument.StartsWith("--out:", StringComparison.Ordinal));
        if (output is null || !IsRestored(instance) || !AreInputsOnDisk(arguments, Path.GetDirectoryName(path)!))
        {
            return null;
        }

        // The compiler names the assembly after the file it writes, so the reference assembly takes the file name the build gives.
        var outputFileName = Path.GetFileName(output[(output.IndexOf(':', StringComparison.Ordinal) + 1)..]);

        // The build runs the SDK's compiler under the host it names, where the .NET CLI or MSBuildLocator gives the build that host,
        // and the SDK's compiler beside its own tools under the host beside the SDK where nothing does.
        var toolPath = instance.GetPropertyValue("FscToolPath");
        var toolExe = instance.GetPropertyValue("FscToolExe");
        if (instance.GetPropertyValue("DotnetFscCompilerPath").Trim('"') is { Length: > 0 } compiler)
        {
            return toolPath.Length == 0 || toolExe.Length == 0 ? null : new FSharpCompilerCall(path, Path.Combine(toolPath, toolExe), compiler, arguments, outputFileName);
        }

        return toolPath.Length > 0 || toolExe.Length > 0 || instance.GetPropertyValue("DisableAutoSetFscCompilerPath").Equals("true", StringComparison.OrdinalIgnoreCase)
            ? null
            : new FSharpCompilerCall(
                path,
                Path.Combine(instance.GetPropertyValue("NetCoreRoot"), OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"),
                Path.Combine(instance.GetPropertyValue("MSBuildToolsPath"), "FSharp", "fsc.dll"),
                arguments,
                outputFileName);
    }

    // Each assembly the build resolves from a project reference, keyed by its name, with the project it comes from: the name the
    // resolver read from the assembly where it is on disk, and its file's name where no build has written it.
    private static Dictionary<string, string> GetReferencedProjects(ProjectInstance instance)
    {
        var referenced = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var reference in instance.GetItems("ReferencePath"))
        {
            if (reference.GetMetadataValue("MSBuildSourceProjectFile") is not { Length: > 0 } project)
            {
                continue;
            }

            var fusionName = reference.GetMetadataValue("FusionName");
            var assemblyName = fusionName.Length > 0 ? fusionName.Split(',')[0].Trim() : Path.GetFileNameWithoutExtension(reference.EvaluatedInclude);
            referenced.TryAdd(assemblyName, Path.GetFullPath(project));
        }

        return referenced;
    }

    // The paths the project's build writes its assembly and its reference assembly to.
    private static string[] AssembliesOf(BuiltProject project)
        => [.. new[] { project.TargetPath, project.TargetRefPath }.OfType<string>().Where(assembly => assembly.Length > 0)];

    // Whether each assembly the F# compiler's arguments reference and each source they compile is on disk, which a referenced
    // project no build has written is not.
    private static bool AreInputsOnDisk(IEnumerable<string> arguments, string projectDirectory)
        => arguments
            .Select(argument => argument switch
            {
                _ when argument.StartsWith("-r:", StringComparison.Ordinal) => argument[3..],
                _ when argument.StartsWith("--reference:", StringComparison.Ordinal) => argument["--reference:".Length..],
                not ['-' or '@', ..] => argument,
                _ => null,
            })
            .OfType<string>()
            .All(file => File.Exists(Path.Combine(projectDirectory, file)));

    // A property listing item patterns, each one apart.
    private static string[] Patterns(ProjectInstance instance, string property)
        => instance.GetPropertyValue(property).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // A file the SDK moves into a satellite assembly is named there without its culture, which the runtime reads back in just before
    // the extension; one its item named keeps the culture its name holds.
    private static string GetResourceName(ProjectItemInstance item, out string? satelliteCulture)
    {
        var logicalName = item.GetMetadataValue("LogicalName");
        var name = logicalName.Length > 0 ? logicalName : item.GetMetadataValue("ManifestResourceName");
        var culture = item.GetMetadataValue("Culture");

        satelliteCulture = culture.Length > 0 && !item.GetMetadataValue("WithCulture").Equals("false", StringComparison.OrdinalIgnoreCase) ? culture : null;
        if (satelliteCulture is null)
        {
            return name;
        }

        var extension = Path.GetExtension(name);
        var withoutExtension = name[..^extension.Length];

        return withoutExtension.Split('.', '/').Any(part => LocaleFileNames.IsCulture(part))
            ? name
            : $"{withoutExtension}.{culture}{extension}";
    }

    // Parsing is processor-bound and each file is independent, so the trees are built across cores.
    private static ParallelQuery<SyntaxTree> Parse(IReadOnlyList<string> files, CSharpParseOptions? parseOptions, CancellationToken cancellationToken)
        => files
            .AsParallel()
            .WithCancellation(cancellationToken)
            .Select(file =>
            {
                using var stream = File.OpenRead(file);

                return CSharpSyntaxTree.ParseText(SourceText.From(stream), parseOptions, file, cancellationToken);
            });

    // Read from where a build emitted it, for a project whose generator did not run here.
    private static IReadOnlyList<string> Emitted(string folder)
    {
        var generated = Path.Combine(folder, "obj");

        return Directory.Exists(generated)
            ? [.. Directory.EnumerateFiles(generated, "*.g.cs", SearchOption.AllDirectories)
                .Where(static file => file.Contains($"{Path.DirectorySeparatorChar}generated{Path.DirectorySeparatorChar}", StringComparison.Ordinal))]
            : [];
    }

    // The properties every project of the run is evaluated under: the design-time ones, and the command line's over them.
    private Dictionary<string, string> GetBaseProperties()
    {
        var properties = new Dictionary<string, string>(DesignTimeProperties, StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in _properties)
        {
            properties[name] = value;
        }

        return properties;
    }

    // The build runs a framework's assemblies from the shared framework the application runs on rather than its reference pack, and
    // copies beside the application each dependency's files and the files a package holds for this platform, less each file it drops
    // for another of the same name.
    private static Dictionary<string, string> GetRuntimeAssets(ProjectInstance instance)
    {
        var assets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var runtimeVersions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var runtimeFramework in instance.GetItems("RuntimeFramework"))
        {
            if (runtimeFramework.GetMetadataValue("FrameworkName") is { Length: > 0 } name && runtimeFramework.GetMetadataValue("Version") is { Length: > 0 } version)
            {
                runtimeVersions[name] = version;
            }
        }

        foreach (var reference in instance.GetItems("ReferencePath"))
        {
            if (reference.GetMetadataValue("FrameworkReferenceName") is { Length: > 0 } framework
                && !framework.Equals(NetCoreFramework, StringComparison.OrdinalIgnoreCase)
                && SharedFrameworks.FindAssembly(framework, runtimeVersions.GetValueOrDefault(framework, reference.GetMetadataValue("NuGetPackageVersion")), Path.GetFileName(reference.GetMetadataValue("FullPath"))) is { } path)
            {
                assets[Path.GetFileNameWithoutExtension(path)] = path;
            }
        }

        HashSet<string> dropped = [with(StringComparer.OrdinalIgnoreCase), .. instance.GetItems("_ConflictPackageFiles")
            .Where(static conflict => !conflict.GetMetadataValue("ConflictItemType").Equals("Reference", StringComparison.OrdinalIgnoreCase))
            .Select(static conflict => conflict.GetMetadataValue("FullPath"))];

        // A file copied into a folder of its own, as a satellite assembly is, is no dependency bound by its name.
        foreach (var item in instance.GetItems("ReferenceCopyLocalPaths").Concat(instance.GetItems("RuntimeCopyLocalItems")))
        {
            if (item.GetMetadataValue("DestinationSubDirectory").Length == 0 && !dropped.Contains(item.GetMetadataValue("FullPath")) && AssemblyPathOf(item.GetMetadataValue("FullPath")) is { } path)
            {
                assets[Path.GetFileNameWithoutExtension(path)] = path;
            }
        }

        // A package's file for a platform takes the place of its others, the nearest platform's last.
        var platforms = PlatformsOf(RuntimeInformation.RuntimeIdentifier);
        foreach (var (item, _) in instance.GetItems("RuntimeTargetsCopyLocalItems")
            .Where(item => item.GetMetadataValue("AssetType").Equals("runtime", StringComparison.OrdinalIgnoreCase))
            .Where(item => !dropped.Contains(item.GetMetadataValue("FullPath")))
            .Select(item => (Item: item, Nearness: platforms.IndexOf(item.GetMetadataValue("RuntimeIdentifier"))))
            .Where(candidate => candidate.Nearness >= 0)
            .OrderByDescending(candidate => candidate.Nearness))
        {
            if (AssemblyPathOf(item.GetMetadataValue("FullPath")) is { } path)
            {
                assets[Path.GetFileNameWithoutExtension(path)] = path;
            }
        }

        return assets;
    }

    // The full path of a file that is an assembly, or null where it is another file the build copies.
    private static string? AssemblyPathOf(string path)
        => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? Path.GetFullPath(path) : null;

    // The platforms whose files a package holds that run here, nearest first, as the host walks them.
    private static List<string> PlatformsOf(string runtimeIdentifier)
    {
        var platforms = new List<string> { runtimeIdentifier };
        var system = runtimeIdentifier.Split('-')[0];
        if (system != runtimeIdentifier)
        {
            platforms.Add(system);
        }

        if (system is "linux" or "osx" or "freebsd" or "illumos" or "solaris" or "android" or "ios" or "tvos" or "maccatalyst")
        {
            platforms.Add("unix");
        }

        platforms.Add("any");

        return platforms;
    }

    // The compiler reads a referenced project's reference assembly and a package's compile-time assembly, where the build runs the
    // project's own assembly and the package's runtime one.
    private static Dictionary<string, string> GetRuntimeAssemblyPaths(ProjectInstance instance)
    {
        var runtimeByPackage = new Dictionary<(string Package, string FileName), string>();
        foreach (var item in instance.GetItems("RuntimeCopyLocalItems"))
        {
            if (item.GetMetadataValue("NuGetPackageId") is { Length: > 0 } package)
            {
                runtimeByPackage.TryAdd((package, Path.GetFileName(item.EvaluatedInclude)), Path.GetFullPath(item.GetMetadataValue("FullPath")));
            }
        }

        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var reference in instance.GetItems("ReferencePath"))
        {
            var runtimePath = Path.GetFullPath(reference.GetMetadataValue("FullPath"));
            var compiledPath = reference.GetMetadataValue("ReferenceAssembly") is { Length: > 0 } referenceAssembly ? Path.GetFullPath(referenceAssembly) : runtimePath;
            if (reference.GetMetadataValue("NuGetPackageId") is { Length: > 0 } package
                && runtimeByPackage.TryGetValue((package, Path.GetFileName(runtimePath)), out var packageRuntimePath))
            {
                runtimePath = packageRuntimePath;
            }

            if (!string.Equals(compiledPath, runtimePath, StringComparison.OrdinalIgnoreCase))
            {
                paths[compiledPath] = runtimePath;
            }
        }

        return paths;
    }

    // The formats a project's build gave, or null where it ran no such target or the target didn't succeed.
    private static List<LocaleFileFormatItem>? GetLocaleFileFormats(BuildResult result)
        => result.ResultsByTarget is { } results && results.TryGetValue(LocaleFileFormatsTarget, out var formats) && formats.ResultCode == TargetResultCode.Success
            ? [.. formats.Items.Select(item => new LocaleFileFormatItem(item.ItemSpec, item.GetMetadata("ImplementationType"), item.GetMetadata("IsOwn").Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                Marker = item.GetMetadata("Marker") is { Length: > 0 } marker ? marker : null,
                AssemblyFileName = item.GetMetadata("AssemblyFileName") is { Length: > 0 } assembly ? assembly : null,
            })]
            : null;

    // Restore writes the assets file the build reads a project's packages from, so a project referencing packages without it reads none.
    private static bool IsRestored(ProjectInstance instance)
        => instance.GetItems("PackageReference").Count == 0
            || instance.GetPropertyValue("ProjectAssetsFile") is not { Length: > 0 } assets
            || File.Exists(assets);

    // Each package of the runtime Locali bundles beside the core is read as the core is.
    private static Dictionary<string, LocalizationRuntimeReference> GetLocalizationPackages(ProjectInstance instance)
    {
        var packages = new Dictionary<string, LocalizationRuntimeReference>(StringComparer.OrdinalIgnoreCase);
        foreach (var package in LocalizationRuntime.Packages.Where(package => package.Id != LocalizationRuntime.PackageId))
        {
            if (GetLocalizationRuntime(instance, package.AssemblyFileName) is { } reference)
            {
                packages[package.Id] = reference;
            }
        }

        return packages;
    }

    // A package of the runtime is the reference whose file is its assembly. A package's carries the version the restore resolved, and so
    // does a project's the restore reached through another; a project referenced directly takes the version its restore recorded, and an
    // assembly named by its path the version it declares.
    private static LocalizationRuntimeReference? GetLocalizationRuntime(ProjectInstance instance, string assemblyFileName)
    {
        var reference = instance.GetItems("ReferencePath")
            .FirstOrDefault(item => Path.GetFileName(item.GetMetadataValue("FullPath")).Equals(assemblyFileName, StringComparison.OrdinalIgnoreCase));
        if (reference is null)
        {
            return null;
        }

        if (reference.GetMetadataValue("NuGetPackageId") is { Length: > 0 })
        {
            var source = reference.GetMetadataValue("PathInPackage") is { Length: > 0 } ? LocalizationRuntimeSource.Package : LocalizationRuntimeSource.Project;

            return new(source, LocalizationRuntime.ReadVersion(reference.GetMetadataValue("NuGetPackageVersion")));
        }

        if (reference.GetMetadataValue("MSBuildSourceProjectFile") is { Length: > 0 } sourceProject)
        {
            return new(LocalizationRuntimeSource.Project, ReadRestoredProjectVersion(instance, Path.GetFullPath(sourceProject)));
        }

        var fullPath = reference.GetMetadataValue("FullPath");

        return new(LocalizationRuntimeSource.Assembly, File.Exists(fullPath) ? LocalizationRuntime.ReadVersion(FileVersionInfo.GetVersionInfo(fullPath).ProductVersion) : null);
    }

    // The restore records each referenced project under its package's name and version, with its project file relative to the referencing one.
    private static string? ReadRestoredProjectVersion(ProjectInstance instance, string sourceProject)
    {
        if (instance.GetPropertyValue("ProjectAssetsFile") is not { Length: > 0 } assetsPath || !File.Exists(assetsPath))
        {
            return null;
        }

        using var assets = JsonDocument.Parse(File.ReadAllBytes(assetsPath));
        if (!assets.RootElement.TryGetProperty("libraries", out var libraries) || libraries.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var library in libraries.EnumerateObject())
        {
            if (library.Value.ValueKind == JsonValueKind.Object
                && library.Value.TryGetProperty("msbuildProject", out var project)
                && project.GetString() is { Length: > 0 } relativePath
                && Path.GetFullPath(relativePath, instance.Directory).Equals(sourceProject, StringComparison.OrdinalIgnoreCase)
                && library.Name.IndexOf('/', StringComparison.Ordinal) is var separator and > 0)
            {
                return LocalizationRuntime.ReadVersion(library.Name[(separator + 1)..]);
            }
        }

        return null;
    }

    // A package's folder is where a compile-time assembly it ships sits, less the path the assembly has inside the package.
    private static List<RestoredPackage> GetPackages(ProjectInstance instance)
    {
        var packages = new Dictionary<string, (string Root, HashSet<string> Assemblies)>(StringComparer.OrdinalIgnoreCase);
        foreach (var reference in instance.GetItems("ReferencePath"))
        {
            if (reference.GetMetadataValue("NuGetPackageId") is not { Length: > 0 } package || reference.GetMetadataValue("PathInPackage") is not { Length: > 0 } pathInPackage)
            {
                continue;
            }

            var fullPath = Path.GetFullPath(reference.GetMetadataValue("FullPath"));
            var inPackage = pathInPackage.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            if (!fullPath.EndsWith(Path.DirectorySeparatorChar + inPackage, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!packages.TryGetValue(package, out var found))
            {
                found = (fullPath[..^(inPackage.Length + 1)], new HashSet<string>(StringComparer.Ordinal));
                packages[package] = found;
            }

            found.Assemblies.Add(Path.GetFileNameWithoutExtension(fullPath));
        }

        return [.. packages.Select(package => new RestoredPackage(package.Key, package.Value.Root, package.Value.Assemblies))];
    }

    // What the build handed back for a project, and the projects built first because their compilations stand in for assemblies it lacks.
    private sealed record BuiltProject(
        string Path,
        ProjectLanguage? Language,
        IReadOnlyList<string> Arguments,
        string? RootNamespace,
        bool IsLocalePack,
        EmbeddedResources? Resources,
        string? TargetPath,
        string? TargetRefPath,
        IReadOnlyList<BuiltProject> References,
        IReadOnlyDictionary<string, string>? RuntimeAssemblyPaths = null,
        bool IsTestProject = false,
        IReadOnlyList<RestoredPackage>? Packages = null,
        bool IsRestored = true)
    {
        // The assembly each referenced project's build wrote, keyed by the missing reference assembly it is read in place of.
        public IReadOnlyDictionary<string, BuiltAssembly> BuiltAssemblies { get; init; } = new Dictionary<string, BuiltAssembly>();

        // The runtime's localization core the project compiles against, or null where it compiles against none.
        public LocalizationRuntimeReference? LocalizationRuntime { get; init; }

        // Each other package of the runtime Locali bundles that the project compiles against, by package id.
        public IReadOnlyDictionary<string, LocalizationRuntimeReference> LocalizationPackages { get; init; } = new Dictionary<string, LocalizationRuntimeReference>();

        // The formats the project's build gave, or null where its build doesn't answer for them.
        public IReadOnlyList<LocaleFileFormatItem>? LocaleFileFormats { get; init; }

        // Whether the project's build has the target giving its formats, whether or not it ran to the end.
        public bool HasLocaleFileFormatsTarget { get; init; }

        // The first error the project's build reported, or null where it reported none.
        public string? BuildError { get; init; }

        // The project's references alone, under the name of the assembly its build writes, where the run compiles none of its code.
        public Compilation? ReferenceCompilation { get; init; }

        // The patterns the SDK leaves out of every default item, and out of those found in the project's own folder.
        public IReadOnlyList<string>? DefaultItemExcludes { get; init; }

        public IReadOnlyList<string>? DefaultExcludesInProjectFolder { get; init; }

        // Each assembly the build runs that no reference of the compiler's gives, keyed by its name.
        public IReadOnlyDictionary<string, string> RuntimeAssets { get; init; } = new Dictionary<string, string>();

        // The project each assembly the build resolves from a project reference comes from, keyed by the assembly's name.
        public IReadOnlyDictionary<string, string> ReferencedProjects { get; init; } = new Dictionary<string, string>();

        // The SDK's F# compiler's call for the project, where the project is F# and its build reaches its compiler.
        public FSharpCompilerCall? FSharpCompiler { get; init; }

        // Each assembly the compiler is handed that neither is on disk nor has a built assembly to read in its place.
        public IReadOnlySet<string> MissingAssemblies { get; init; } = new HashSet<string>();
    }

    // A referenced project, and the assembly its build wrote.
    private sealed record BuiltAssembly(string ProjectPath, string AssemblyPath);

    // The collection every project of one load is evaluated in, what the load has evaluated so far, and where a built project goes.
    private sealed record LoadRun(ProjectCollection Collection, ChannelWriter<BuiltProject> Built, BuildErrors Errors)
    {
        public Dictionary<string, BuiltProject?> Evaluated { get; } = [with(StringComparer.OrdinalIgnoreCase)];

        // A project is handed on the moment it is built, after every project built first on its behalf.
        public BuiltProject Emit(BuiltProject project)
        {
            Evaluated[project.Path] = project;
            Built.TryWrite(project);

            return project;
        }
    }

    // The first error each project's build reports, or where it reports none, the first reference it leaves out, by the project's full
    // path. A build request completes only once its events are logged, so a project's errors are held by the time its build returns.
    private sealed class BuildErrors : Microsoft.Build.Framework.ILogger
    {
        // The warnings with which a build leaves out a reference it can't resolve and goes on without it.
        private static readonly HashSet<string> DroppedReferenceCodes = new(["MSB3245", "MSB3246", "MSB3106", "MSB9008"], StringComparer.Ordinal);

        private readonly ConcurrentDictionary<string, string> _firstError = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _firstDroppedReference = new(StringComparer.OrdinalIgnoreCase);

        public Microsoft.Build.Framework.LoggerVerbosity Verbosity { get; set; } = Microsoft.Build.Framework.LoggerVerbosity.Quiet;

        public string? Parameters { get; set; }

        public void Initialize(Microsoft.Build.Framework.IEventSource eventSource)
        {
            eventSource.ErrorRaised += (_, error) => Hold(_firstError, error.ProjectFile, error.Message);
            eventSource.WarningRaised += (_, warning) =>
            {
                if (warning.Code is { } code && DroppedReferenceCodes.Contains(code))
                {
                    Hold(_firstDroppedReference, warning.ProjectFile, warning.Message);
                }
            };
        }

        public string? FirstOf(string path)
            => _firstError.GetValueOrDefault(Path.GetFullPath(path)) ?? _firstDroppedReference.GetValueOrDefault(Path.GetFullPath(path));

        private static void Hold(ConcurrentDictionary<string, string> first, string? project, string? message)
        {
            if (project is { Length: > 0 } && message is { Length: > 0 })
            {
                first.TryAdd(Path.GetFullPath(project), message);
            }
        }

        public void Shutdown()
        {
        }
    }

    // The language's name, as Roslyn spells those it compiles, the build item its compiler's arguments come back under, and whether the run
    // compiles its code.
    private sealed record ProjectLanguage(string Name, string ArgumentsItem, bool IsCompiled = true);

    private sealed record EmbeddedResources(IReadOnlyDictionary<string, string> Names, IReadOnlyDictionary<string, string> SatelliteCultures, IReadOnlySet<string> CopiedFiles, IReadOnlySet<string> CompiledFiles);
}
