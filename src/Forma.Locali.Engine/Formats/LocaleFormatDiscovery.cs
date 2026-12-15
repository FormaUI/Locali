namespace Forma.Locali.Formats;

using Forma.Framework.Localization.Files;

using Microsoft.CodeAnalysis;

/// <summary>Finds the formats a project's references declare through the core's <see cref="LocaleFileFormatAttribute"/>, from their metadata alone.</summary>
public static class LocaleFormatDiscovery
{
    private static readonly string AttributeName = typeof(LocaleFileFormatAttribute).FullName!;
    private static readonly string CoreName = typeof(LocaleFileFormatAttribute).Assembly.GetName().Name!;

    /// <summary>Every format an assembly the compilation references declares, each implementation once for each extension it gives.</summary>
    /// <param name="compilation">The project's compilation.</param>
    public static IReadOnlyList<LocaleFormatDeclaration> Discover(Compilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        var declarations = new List<LocaleFormatDeclaration>();
        var seen = new HashSet<(LocaleFormatIdentity Identity, string Extension)>();

        foreach (var reference in compilation.References)
        {
            // Only an assembly referencing the core can carry the core's attribute, so no other is asked for its attributes.
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly || !ReferencesCore(assembly))
            {
                continue;
            }

            foreach (var attribute in assembly.GetAttributes())
            {
                if (!IsFormatAttribute(attribute.AttributeClass)
                    || attribute.ConstructorArguments is not [{ Value: INamedTypeSymbol type }, { Value: string extension }])
                {
                    continue;
                }

                var identity = new LocaleFormatIdentity(MetadataName(type), type.ContainingAssembly?.Name ?? assembly.Name);
                if (seen.Add((identity, extension)))
                {
                    declarations.Add(new LocaleFormatDeclaration(identity, extension, (reference as PortableExecutableReference)?.FilePath));
                }
            }
        }

        return declarations;
    }

    private static bool ReferencesCore(IAssemblySymbol assembly)
        => assembly.Modules.Any(module => module.ReferencedAssemblies.Any(identity => identity.Name.Equals(CoreName, StringComparison.Ordinal)));

    private static bool IsFormatAttribute(INamedTypeSymbol? type)
        => type is not null
            && type.ContainingAssembly?.Name == CoreName
            && type.ToDisplayString().Equals(AttributeName, StringComparison.Ordinal);

    // The name a loaded type's FullName gives: its namespace, then each type containing it after a '+', with each generic's arity.
    private static string MetadataName(INamedTypeSymbol type)
    {
        var name = type.MetadataName;
        for (var containing = type.ContainingType; containing is not null; containing = containing.ContainingType)
        {
            name = $"{containing.MetadataName}+{name}";
        }

        return type.ContainingNamespace is { IsGlobalNamespace: false } space ? $"{space.ToDisplayString()}.{name}" : name;
    }
}
