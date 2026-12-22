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
    public ProjectFormats Load(LoadedProject project, ProjectFormats formats, Func<string, bool> isNeeded)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(formats);
        ArgumentNullException.ThrowIfNull(isNeeded);

        return formats with { Formats = [.. formats.Formats.Select(format => format.Status == ProjectFormatStatus.NotCarried && isNeeded(format.Extension) ? Load(project, format) : format)] };
    }

    private ProjectFormat Load(LoadedProject project, ProjectFormat format)
    {
        var identity = format.Identity;

        // A backend built against another version of the runtime isn't run, so its files go unread.
        var compatibility = RuntimeCompatibility.Of(project)?.Status;
        if (compatibility == RuntimeCompatibilityStatus.Mismatched)
        {
            return Unavailable(format, $"'{identity}' is built for the version of Forma's localization runtime the project takes, and Locali runs no format built against another version than its own");
        }

        var (assemblyPath, isStoodIn) = RuntimeAssemblyOf(project, identity);
        if (assemblyPath is null || !File.Exists(assemblyPath))
        {
            var where = isStoodIn ? "on disk, its project never having been built"
                : assemblyPath is null ? "among the assemblies its build copies"
                : $"at '{assemblyPath}'";

            return Unavailable(format, $"'{identity}' has no runtime assembly {where}", Diagnose(project, LintingCodes.MissingFormatAssembly, $"'{identity}', a format '{Path.GetFileName(project.Path)}' reads its locale files through, has no runtime assembly {where}, so Locali cannot load it and leaves them unread."));
        }

        // What the backend throws on a file is reported only where the project's runtime is the version Locali targets.
        var isReported = compatibility == RuntimeCompatibilityStatus.Matched;
        var runtimeAssets = RuntimeAssetsOf(project);
        var key = string.Join('|', [assemblyPath, identity.TypeName, format.Extension, isReported.ToString(), .. runtimeAssets.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase).Select(pair => $"{pair.Key}={pair.Value}")]);

        Loaded loaded;
        lock (_lock)
        {
            if (!_loaded.TryGetValue(key, out loaded!))
            {
                loaded = Create(new LocaleBackendLoadContext($"Locali backend {identity}", runtimeAssets), assemblyPath, identity, format.Extension, isReported);
                _loaded.Add(key, loaded);
            }
        }

        if (loaded.Format is { } loadedFormat)
        {
            return format with { Format = loadedFormat, Status = ProjectFormatStatus.Available };
        }

        // Where the project's runtime can't be held to a version, a failure only running the backend shows may be the version difference Locali can't see.
        var unusable = $"'{identity}' cannot be used: {loaded.Problem}";
        return loaded.IsShownByRunning && compatibility != RuntimeCompatibilityStatus.Matched
            ? Unavailable(format, $"{unusable}, which may be the difference between the version of Forma's localization runtime the project takes and the one Locali targets")
            : Unavailable(format, unusable, Diagnose(project, LintingCodes.UnusableLocaleFormat, $"'{identity}', a format '{Path.GetFileName(project.Path)}' reads its locale files through, cannot be used: {loaded.Problem}, so Locali leaves them unread."));
    }

    private static Loaded Create(LocaleBackendLoadContext context, string assemblyPath, LocaleFormatIdentity identity, string declaredExtension, bool isReported)
    {
        // Reading the type's members binds the types their signatures name, which may sit in a dependency that won't load.
        try
        {
            return Create(context.LoadFromAssemblyPath(assemblyPath).GetType(identity.TypeName, throwOnError: false), assemblyPath, identity, declaredExtension, isReported);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return Loaded.Failed($"its assembly '{assemblyPath}' or a dependency will not load ({exception.Message})", isShownByRunning: true);
        }
    }

    private static Loaded Create(Type? type, string assemblyPath, LocaleFormatIdentity identity, string declaredExtension, bool isReported)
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

        return extension.Equals(declaredExtension, StringComparison.Ordinal)
            ? new Loaded(new LocaleFormat(new LocaleBackendFormat(format, extension, identity, isReported)), null, false)
            : Loaded.Failed($"its extension '{extension}' is not the '{declaredExtension}' its build declares it for", isShownByRunning: true);
    }

    // The assembly the build runs for the reference declaring the format's type, the project's own where the project builds the type, or
    // the one it copies where no reference of the compiler's declares it; none where the compilation stood a project's source in for it,
    // which has no assembly.
    private static (string? Path, bool IsStoodIn) RuntimeAssemblyOf(LoadedProject project, LocaleFormatIdentity identity)
    {
        if (identity.AssemblyName is not { } assemblyName)
        {
            return (null, false);
        }

        var compilation = project.Compilation ?? project.ReferenceCompilation;
        if (compilation?.AssemblyName == assemblyName)
        {
            return (project.TargetPath is { Length: > 0 } targetPath ? Path.GetFullPath(targetPath) : null, project.TargetPath is not { Length: > 0 });
        }

        foreach (var reference in compilation?.References ?? [])
        {
            if (compilation!.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol { Name: var name } && name.Equals(assemblyName, StringComparison.Ordinal))
            {
                return reference is PortableExecutableReference { FilePath: { } path }
                    ? (project.RuntimeAssemblyPaths.GetValueOrDefault(Path.GetFullPath(path), Path.GetFullPath(path)), false)
                    : (null, true);
            }
        }

        return (project.RuntimeAssets.GetValueOrDefault(assemblyName), false);
    }

    // The assembly the build runs for each reference of the compiler's, and each it runs that no reference gives, which takes the place
    // of a reference's where the build copies its own.
    private static Dictionary<string, string> RuntimeAssetsOf(LoadedProject project)
    {
        Dictionary<string, string> assets = [with(StringComparer.OrdinalIgnoreCase)];
        foreach (var reference in (project.Compilation ?? project.ReferenceCompilation)?.References.OfType<PortableExecutableReference>() ?? [])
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

    private static ProjectFormat Unavailable(ProjectFormat format, string problem, LintingDiagnostic? diagnostic = null)
        => format with { Format = null, Status = ProjectFormatStatus.Unavailable, Problem = problem, Diagnostics = diagnostic is null ? format.Diagnostics : [.. format.Diagnostics, diagnostic] };

    private static LintingDiagnostic Diagnose(LoadedProject project, LintingCode code, string message)
        => new(project.Path, 1, 1, code.DefaultSeverity, code, message);

    // What loading a backend gave: the format, or what stops it and whether only running the backend shows it.
    private sealed record Loaded(ILocaleFormat? Format, string? Problem, bool IsShownByRunning)
    {
        public static Loaded Failed(string problem, bool isShownByRunning)
            => new(null, problem, isShownByRunning);
    }
}
