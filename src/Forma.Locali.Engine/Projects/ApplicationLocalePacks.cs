namespace Forma.Locali.Projects;

using System.Reflection;

using Forma.Framework.Localization;

using Microsoft.CodeAnalysis;

/// <summary>The locale packs an application's compilation references that its build doesn't record, which its runtime never reads.</summary>
internal static class ApplicationLocalePacks
{
    // The metadata a pack's build writes into the pack, naming the cultures it carries.
    private const string CultureMetadataKey = "LocalePackCulture";

    private static readonly string RecordName = typeof(LocalePackAttribute).FullName!;
    private static readonly string MetadataName = typeof(AssemblyMetadataAttribute).FullName!;

    /// <summary>The name of each locale pack the application references that its build doesn't record, in ordinal order.</summary>
    /// <param name="application">The application's compilation.</param>
    /// <param name="packs">The assembly names of the run's projects that are locale packs, which may not carry the metadata a built pack does.</param>
    public static IReadOnlyList<string> UnrecordedBy(Compilation application, IReadOnlySet<string> packs)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(packs);

        var recorded = application.Assembly.GetAttributes()
            .Where(attribute => attribute.AttributeClass?.ToDisplayString() == RecordName)
            .Select(attribute => attribute.ConstructorArguments is [{ Value: string name }] ? name : null)
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return
        [
            .. application.References
                .Select(application.GetAssemblyOrModuleSymbol)
                .OfType<IAssemblySymbol>()
                .Where(assembly => !recorded.Contains(assembly.Name) && (packs.Contains(assembly.Name) || CarriesPackCultures(assembly)))
                .Select(assembly => assembly.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.Ordinal),
        ];
    }

    private static bool CarriesPackCultures(IAssemblySymbol assembly)
        => assembly.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == MetadataName && attribute.ConstructorArguments is [{ Value: CultureMetadataKey }, _]);
}
