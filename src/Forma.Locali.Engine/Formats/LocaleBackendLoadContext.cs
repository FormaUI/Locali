namespace Forma.Locali.Formats;

using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

using Forma.Framework.Localization.Files;

/// <summary>The load context a backend the tool doesn't carry runs in, binding the runtime's localization core and the culture library beneath it to Locali's own, the shared framework to the framework's, and every other dependency to the project's runtime assets alone.</summary>
/// <param name="name">The context's name.</param>
/// <param name="runtimeAssets">The path of each assembly the project's build runs, keyed by its name.</param>
internal sealed class LocaleBackendLoadContext(string name, IReadOnlyDictionary<string, string> runtimeAssets) : AssemblyLoadContext(name)
{
    private static readonly Assembly Core = typeof(ILocaleFileFormat).Assembly;
    private static readonly string CultureName = Core.GetReferencedAssemblies().Single(reference => reference.Name == "Forma.Framework.Culture").Name!;
    private static readonly HashSet<string> Framework = ReadFramework();

    /// <inheritdoc />
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        ArgumentNullException.ThrowIfNull(assemblyName);

        var assembly = assemblyName.Name ?? string.Empty;
        if (assembly.Equals(Core.GetName().Name, StringComparison.OrdinalIgnoreCase))
        {
            return Core;
        }

        if (assembly.Equals(CultureName, StringComparison.OrdinalIgnoreCase))
        {
            return Default.LoadFromAssemblyName(new AssemblyName(CultureName));
        }

        // Null hands the name to the default context, which binds the shared framework.
        if (Framework.Contains(assembly))
        {
            return null;
        }

        return runtimeAssets.TryGetValue(assembly, out var path)
            ? LoadFromAssemblyPath(path)
            : throw new FileNotFoundException($"'{assembly}' is neither among the project's runtime assets nor in the shared framework.", assembly);
    }

    private static HashSet<string> ReadFramework()
    {
        var directory = Path.TrimEndingDirectorySeparator(RuntimeEnvironment.GetRuntimeDirectory());
        var trusted = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);

        return trusted
            .Where(path => Path.GetDirectoryName(path) is { } folder && Path.TrimEndingDirectorySeparator(folder).Equals(directory, StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
