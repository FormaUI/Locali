namespace Forma.Locali.Formats;

/// <summary>An implementation of a locale file format: its type and the assembly declaring the type.</summary>
/// <param name="TypeName">The type's full metadata name, a nested type's after a <c>+</c>.</param>
/// <param name="AssemblyName">The simple name of the assembly declaring the type, or null where the run found none that does.</param>
public sealed record LocaleFormatIdentity(string TypeName, string? AssemblyName)
{
    /// <summary>The implementation a loaded type is.</summary>
    /// <param name="type">The format's type.</param>
    public static LocaleFormatIdentity Of(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return new LocaleFormatIdentity(type.FullName ?? type.Name, type.Assembly.GetName().Name ?? string.Empty);
    }

    /// <inheritdoc />
    public override string ToString()
        => AssemblyName is { } assemblyName ? $"{TypeName}, {assemblyName}" : TypeName;
}
