namespace Forma.Locali.Formats;

/// <summary>An implementation of a locale file format: its type and the assembly declaring the type.</summary>
/// <param name="TypeName">The type's full metadata name, a nested type's after a <c>+</c>.</param>
/// <param name="AssemblyName">The simple name of the assembly declaring the type.</param>
public sealed record LocaleFormatIdentity(string TypeName, string AssemblyName)
{
    /// <summary>The implementation a loaded type is.</summary>
    /// <param name="type">The format's type.</param>
    public static LocaleFormatIdentity Of(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return new LocaleFormatIdentity(type.FullName ?? type.Name, type.Assembly.GetName().Name ?? string.Empty);
    }

    /// <summary>Whether a name a configuration writes names this implementation: its type's full name, followed by a comma and its assembly's name where written.</summary>
    /// <param name="name">The name as written.</param>
    public bool IsNamedBy(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var parts = name.Split(',', 2, StringSplitOptions.TrimEntries);

        return parts[0].Equals(TypeName, StringComparison.Ordinal)
            && (parts.Length == 1 || parts[1].Equals(AssemblyName, StringComparison.Ordinal));
    }

    /// <inheritdoc />
    public override string ToString()
        => $"{TypeName}, {AssemblyName}";
}
