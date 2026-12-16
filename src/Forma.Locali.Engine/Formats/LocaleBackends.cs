namespace Forma.Locali.Formats;

using System.Reflection;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;
using Forma.Locali.Projects;

using Microsoft.CodeAnalysis;

/// <summary>Loads each backend the tool doesn't carry from the runtime assembly the project's build copies, into a load context of its own.</summary>
/// <remarks>
/// Projects whose backend and runtime assets are the same files, and whose failures are reported alike, share one context and one instance of the format, held for the
/// run. A backend runs in Locali's process: its context separates its dependencies from Locali's, and it isn't a sandbox.
/// </remarks>
public sealed class LocaleBackends : ILocaleBackends
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, Loaded> _loaded = [with(StringComparer.Ordinal)];

    /// <inheritdoc />
    public ProjectFormat Load(LoadedProject project, ProjectFormat chosen)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(chosen);

        if (chosen is not { Status: ProjectFormatStatus.NotCarried, Identity: { } identity })
        {
            return chosen;
        }

        // A backend built against another version of the core isn't run, so its files go unread.
        var compatibility = RuntimeCompatibility.Of(project)?.Status;
        if (compatibility == RuntimeCompatibilityStatus.Mismatched)
        {
            return Unavailable(chosen, $"'{identity}' is built for the version of Forma's localization core the project takes, and Locali runs no format built against another version than its own");
        }

        var (assemblyPath, isStoodIn) = RuntimeAssemblyOf(project, identity);
        if (assemblyPath is null || !File.Exists(assemblyPath))
        {
            var where = isStoodIn ? "on disk, its project never having been built"
                : assemblyPath is null ? "among the assemblies its build copies"
                : $"at '{assemblyPath}'";

            // A project that wasn't restored is LOC0216's alone, since its formats can't be known.
            var missing = $"'{identity}' has no runtime assembly {where}";
            return project.IsRestored
                ? Unavailable(chosen, missing, Diagnose(project, LintingCodes.MissingFormatAssembly, $"'{identity}', the format '{Path.GetFileName(project.Path)}' reads its locale files through, has no runtime assembly {where}, so Locali cannot load it and leaves them unread."))
                : Unavailable(chosen, missing);
        }

        // What the backend throws on a file is reported only where the project's core is the version Locali targets.
        var isReported = compatibility == RuntimeCompatibilityStatus.Matched;
        var runtimeAssets = RuntimeAssetsOf(project);
        var key = string.Join('|', [assemblyPath, identity.TypeName, string.Join(',', chosen.Extensions ?? []), isReported.ToString(), .. runtimeAssets.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase).Select(pair => $"{pair.Key}={pair.Value}")]);

        Loaded loaded;
        lock (_lock)
        {
            if (!_loaded.TryGetValue(key, out loaded!))
            {
                loaded = Create(new LocaleBackendLoadContext($"Locali backend {identity}", runtimeAssets), assemblyPath, identity, chosen.Extensions ?? [], isReported);
                _loaded.Add(key, loaded);
            }
        }

        if (loaded.Format is { } format)
        {
            return chosen with { Format = format, Extensions = [format.RuntimeFormat.Extension], Status = ProjectFormatStatus.Available };
        }

        // Where the project's core version can't be read, a failure only running the backend shows may be the version difference Locali can't see.
        var unusable = $"'{identity}' cannot be used: {loaded.Problem}";
        return loaded.IsShownByRunning && compatibility != RuntimeCompatibilityStatus.Matched
            ? Unavailable(chosen, $"{unusable}, which may be the difference between the version of Forma's localization core the project takes and the one Locali targets")
            : Unavailable(chosen, unusable, Diagnose(project, LintingCodes.UnusableLocaleFormat, $"'{identity}', the format '{Path.GetFileName(project.Path)}' reads its locale files through, cannot be used: {loaded.Problem}, so Locali leaves them unread."));
    }

    private static Loaded Create(LocaleBackendLoadContext context, string assemblyPath, LocaleFormatIdentity identity, IReadOnlyList<string> extensions, bool isReported)
    {
        // Reading the type's members binds the types their signatures name, which may sit in a dependency that won't load.
        try
        {
            return Create(context.LoadFromAssemblyPath(assemblyPath).GetType(identity.TypeName, throwOnError: false), assemblyPath, identity, extensions, isReported);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return Loaded.Failed($"its assembly '{assemblyPath}' or a dependency will not load ({exception.Message})", isShownByRunning: true);
        }
    }

    private static Loaded Create(Type? type, string assemblyPath, LocaleFormatIdentity identity, IReadOnlyList<string> extensions, bool isReported)
    {
        if (type is null)
        {
            return Loaded.Failed($"its assembly '{assemblyPath}' declares no such type", isShownByRunning: false);
        }

        if (!type.IsVisible)
        {
            return Loaded.Failed("its type is not public", isShownByRunning: false);
        }

        if (type.IsAbstract)
        {
            return Loaded.Failed("its type is abstract", isShownByRunning: false);
        }

        if (type.ContainsGenericParameters)
        {
            return Loaded.Failed("its type is an open generic", isShownByRunning: false);
        }

        if (type.GetConstructor(Type.EmptyTypes) is null)
        {
            return Loaded.Failed("its type has no public parameterless constructor", isShownByRunning: false);
        }

        if (!typeof(ILocaleFileFormat).IsAssignableFrom(type) || !typeof(ILocaleFileInspector).IsAssignableFrom(type))
        {
            return Loaded.Failed($"its type does not implement both '{nameof(ILocaleFileFormat)}' and '{nameof(ILocaleFileInspector)}'", isShownByRunning: true);
        }

        ILocaleFileFormat format;
        string extension;
        try
        {
            format = (ILocaleFileFormat)Activator.CreateInstance(type)!;
            extension = format.Extension;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return Loaded.Failed($"creating it, or reading its extension, throws ({(exception as TargetInvocationException)?.InnerException?.Message ?? exception.InnerException?.Message ?? exception.Message})", isShownByRunning: true);
        }

        if (!IsFileNameEnding(extension))
        {
            return Loaded.Failed($"its extension '{extension}' is not one a file name can end in", isShownByRunning: true);
        }

        return extensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
            ? new Loaded(new LocaleFormat(new LocaleBackendFormat(format, extension, identity, isReported)), null, false)
            : Loaded.Failed($"its extension '{extension}' is not the {string.Join(" or ", extensions.Select(declared => $"'{declared}'"))} its assemblies declare it for", isShownByRunning: true);
    }

    // The assembly the build runs for the reference declaring the format's type, or the one it copies where no reference of the
    // compiler's declares it; none where the compilation stood a project's source in for it, which has no assembly.
    private static (string? Path, bool IsStoodIn) RuntimeAssemblyOf(LoadedProject project, LocaleFormatIdentity identity)
    {
        foreach (var reference in project.Compilation?.References ?? [])
        {
            if (project.Compilation!.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol { Name: var name } && name.Equals(identity.AssemblyName, StringComparison.Ordinal))
            {
                return reference is PortableExecutableReference { FilePath: { } path }
                    ? (project.RuntimeAssemblyPaths.GetValueOrDefault(Path.GetFullPath(path), Path.GetFullPath(path)), false)
                    : (null, true);
            }
        }

        return (project.RuntimeAssets.GetValueOrDefault(identity.AssemblyName), false);
    }

    // The assembly the build runs for each reference of the compiler's, and each it runs that no reference gives, which takes the place
    // of a reference's where the build copies its own.
    private static Dictionary<string, string> RuntimeAssetsOf(LoadedProject project)
    {
        Dictionary<string, string> assets = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var reference in project.Compilation?.References.OfType<PortableExecutableReference>() ?? [])
        {
            if (reference.FilePath is { } path)
            {
                var runtimePath = project.RuntimeAssemblyPaths.GetValueOrDefault(Path.GetFullPath(path), Path.GetFullPath(path));
                assets.TryAdd(Path.GetFileNameWithoutExtension(runtimePath), runtimePath);
            }
        }

        foreach (var (name, path) in project.RuntimeAssets)
        {
            assets[name] = path;
        }

        return assets;
    }

    private static bool IsFileNameEnding(string? extension)
        => extension is { Length: > 1 } && extension[0] == '.' && extension.IndexOfAny([.. Path.GetInvalidFileNameChars(), '/', '\\']) < 0;

    private static ProjectFormat Unavailable(ProjectFormat chosen, string problem, LintingDiagnostic? diagnostic = null)
        => chosen with { Format = null, Status = ProjectFormatStatus.Unavailable, Problem = problem, Diagnostics = diagnostic is null ? chosen.Diagnostics : [.. chosen.Diagnostics, diagnostic] };

    private static LintingDiagnostic Diagnose(LoadedProject project, LintingCode code, string message)
        => new(project.Path, 1, 1, code.DefaultSeverity, code, message);

    // What loading a backend gave: the format, or what stops it and whether only running the backend shows it.
    private sealed record Loaded(ILocaleFormat? Format, string? Problem, bool IsShownByRunning)
    {
        public static Loaded Failed(string problem, bool isShownByRunning)
            => new(null, problem, isShownByRunning);
    }
}
