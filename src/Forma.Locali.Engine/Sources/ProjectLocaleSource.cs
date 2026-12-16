namespace Forma.Locali.Sources;

using Forma.Framework.Localization.Files;

/// <summary>A project's locale and config files, read from its source tree and served under the names the build embeds them by, so the runtime's own walk finds them as it would in the built assembly.</summary>
public sealed class ProjectLocaleSource : LocaleSource
{
    private readonly Dictionary<string, ProjectLocaleFile> _files = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, string> _configPaths = [with(StringComparer.Ordinal)];

    /// <summary>Indexes the files by the name the build embeds each under.</summary>
    /// <param name="files">The project's locale files.</param>
    /// <param name="configPaths">The full path of each config file the project embeds, keyed by the name the build embeds it under.</param>
    /// <param name="formats">The formats the files are written in, each file read through the one whose extension its name ends with.</param>
    public ProjectLocaleSource(IReadOnlyList<ProjectLocaleFile> files, IReadOnlyDictionary<string, string> configPaths, IReadOnlyList<ILocaleFileFormat> formats)
        : base(formats)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(configPaths);

        foreach (var file in files)
        {
            _files[file.Name] = file;
        }

        foreach (var (name, path) in configPaths)
        {
            _configPaths[name] = path;
        }
    }

    /// <summary>The full path of every config file the project embeds.</summary>
    public IReadOnlyCollection<string> ConfigPaths
        => _configPaths.Values;

    /// <summary>The file the source serves under a name, or null when none answers to it.</summary>
    /// <param name="name">The name, as the source's entries report it.</param>
    public ProjectLocaleFile? GetFile(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        return _files.GetValueOrDefault(name);
    }

    /// <summary>Whether the source holds a config file for an assembly.</summary>
    /// <param name="assemblyName">The assembly's name.</param>
    /// <exception cref="LocaleConfigException">The source holds more than one config file.</exception>
    public bool HasConfig(string assemblyName)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblyName);

        return GetConfig(assemblyName) is not null;
    }

    /// <inheritdoc />
    protected override IEnumerable<string> EnumerateNames()
        => _files.Keys.Concat(_configPaths.Keys);

    /// <inheritdoc />
    protected override string GetDefaultRootDir(string assemblyName)
        => assemblyName;

    // The build puts a namespace at the front of every name, so a type outside the root namespace is spelled from the start.
    /// <inheritdoc />
    protected override string GetRootDirOutsideRootNamespace(string rootDir)
        => string.Empty;

    // A config file is named by its path in anything the walk throws; a locale file keeps the name the walk's entries report it by.
    /// <inheritdoc />
    protected override string GetDisplayName(string name)
        => _configPaths.GetValueOrDefault(name) ?? name;

    /// <inheritdoc />
    protected override LocaleFile? ReadFile(string name, string cultureName)
        => _files.GetValueOrDefault(name)?.File;

    // What is wrong with a config file is its own diagnostics' business, and the walk goes on as if it said nothing.
    /// <inheritdoc />
    protected override LocaleConfig ReadConfig(string name)
    {
        try
        {
            return base.ReadConfig(name);
        }
        catch (LocaleConfigException)
        {
            return LocaleConfig.Empty;
        }
    }

    /// <inheritdoc />
    protected override Stream? OpenFile(string name)
    {
        if (!_configPaths.TryGetValue(name, out var path))
        {
            return null;
        }

        try
        {
            return File.OpenRead(path);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
