namespace Forma.Locali.Projects;

using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;

using Forma.Framework.Localization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

/// <summary>The locale packs an application's runtime reads, as its build recorded them.</summary>
/// <remarks>
/// The runtime reads the packs recorded in the application and in each marked assembly loaded beside it, and its code may read
/// those any assembly records, through <see cref="LocalizationOptions.WithRecordedLocales"/>. An application reads, then, the
/// packs recorded in it and in each assembly it references. Code that writes <see cref="LocalizationOptions.LocalePacks"/> may
/// name any pack, and so may code the run can't read: a project whose code goes unread, an assembly whose reference assembly
/// keeps no code, or an assembly the application's compilation lacks.
/// </remarks>
internal static class ApplicationLocalePacks
{
    // The metadata a pack's build writes into the pack, naming the cultures it carries.
    private const string CultureMetadataKey = "LocalePackCulture";

    private const string PacksOption = nameof(LocalizationOptions.LocalePacks);

    // The accessor a write of the option calls, as an assembly's metadata names it.
    private const string PacksOptionSetter = "set_" + PacksOption;

    private static readonly string RecordName = typeof(LocalePackAttribute).FullName!;
    private static readonly string MetadataName = typeof(AssemblyMetadataAttribute).FullName!;
    private static readonly string ReferenceAssemblyName = typeof(ReferenceAssemblyAttribute).FullName!;
    private static readonly string OptionsName = typeof(LocalizationOptions).FullName!;
    private static readonly string OptionsNamespace = typeof(LocalizationOptions).Namespace!;
    private static readonly string LocalizationAssemblyName = typeof(LocalizationOptions).Assembly.GetName().Name!;

    /// <summary>The names of the packs the application's runtime reads, or null where it may read any, since code it runs writes the option naming packs, or may.</summary>
    /// <param name="application">The application's project, which the run compiled.</param>
    /// <param name="projects">Every project of the run.</param>
    public static IReadOnlySet<string>? ReadBy(LoadedProject application, IReadOnlyList<LoadedProject> projects)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(projects);

        if (application.Compilation is not { } compilation)
        {
            throw new ArgumentException($"'{application.Path}' wasn't compiled, so the packs its runtime reads can't be told.", nameof(application));
        }

        var referenced = ReferencedAssemblies(compilation).ToArray();
        var ofRun = projects
            .Where(project => NameOf(project) is not null)
            .ToLookup(project => NameOf(project)!, StringComparer.OrdinalIgnoreCase);

        if (!application.IsEveryReferenceRead || WritesPacks(compilation) || referenced.Any(assembly => MayWritePacks(compilation, assembly, ofRun)))
        {
            return null;
        }

        return RecordedBy(compilation.Assembly).Concat(referenced.SelectMany(RecordedBy)).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The name of each locale pack the application references that its runtime never reads, in ordinal order.</summary>
    /// <param name="application">The application's project, which the run compiled.</param>
    /// <param name="projects">Every project of the run, those declaring <c>IsLocalePack</c> being packs whatever metadata their assemblies carry.</param>
    public static IReadOnlyList<string> UnreadBy(LoadedProject application, IReadOnlyList<LoadedProject> projects)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(projects);

        if (ReadBy(application, projects) is not { } read)
        {
            return [];
        }

        var packs = NamesOfPacks(projects);

        return
        [
            .. ReferencedAssemblies(application.Compilation!)
                .Where(assembly => !read.Contains(assembly.Name) && (packs.Contains(assembly.Name) || CarriesPackCultures(assembly)))
                .Select(assembly => assembly.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>The assembly names of the run's projects that declare <c>IsLocalePack</c>.</summary>
    /// <param name="projects">Every project of the run.</param>
    public static HashSet<string> NamesOfPacks(IEnumerable<LoadedProject> projects)
    {
        ArgumentNullException.ThrowIfNull(projects);

        return projects
            .Where(project => project.IsLocalePack)
            .Select(NameOf)
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static string? NameOf(LoadedProject project)
        => (project.Compilation ?? project.ReferenceCompilation)?.AssemblyName;

    private static IEnumerable<IAssemblySymbol> ReferencedAssemblies(Compilation application)
        => application.References.Select(application.GetAssemblyOrModuleSymbol).OfType<IAssemblySymbol>();

    private static IEnumerable<string> RecordedBy(IAssemblySymbol assembly)
        => assembly.GetAttributes()
            .Where(attribute => attribute.AttributeClass?.ToDisplayString() == RecordName)
            .Select(attribute => attribute.ConstructorArguments is [{ Value: string name }] ? name : null)
            .OfType<string>();

    private static bool CarriesPackCultures(IAssemblySymbol assembly)
        => assembly.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == MetadataName && attribute.ConstructorArguments is [{ Value: CultureMetadataKey }, _]);

    // A project of the run is read as its code, or, where its code goes unread, may write the option wherever it can see it.
    // Any other assembly is read as its metadata.
    private static bool MayWritePacks(Compilation application, IAssemblySymbol assembly, ILookup<string, LoadedProject> ofRun)
        => ofRun.Contains(assembly.Name)
            ? ofRun[assembly.Name].Any(project => project.Compilation is { } compilation ? WritesPacks(compilation) : SeesOptions(project.ReferenceCompilation!))
            : MetadataMayWritePacks(application, assembly);

    private static bool SeesOptions(Compilation compilation)
        => compilation.ReferencedAssemblyNames.Any(identity => identity.Name.Equals(LocalizationAssemblyName, StringComparison.OrdinalIgnoreCase));

    // An assembly writes the option where its metadata refers to the option's setter. A reference assembly keeps no code to tell.
    private static bool MetadataMayWritePacks(Compilation application, IAssemblySymbol assembly)
    {
        if (!assembly.Modules.Any(module => module.ReferencedAssemblies.Any(identity => identity.Name.Equals(LocalizationAssemblyName, StringComparison.OrdinalIgnoreCase))))
        {
            return false;
        }

        if (assembly.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == ReferenceAssemblyName))
        {
            return true;
        }

        var modules = (application.GetMetadataReference(assembly) as PortableExecutableReference)?.GetMetadata() switch
        {
            AssemblyMetadata metadata => metadata.GetModules(),
            ModuleMetadata module => [module],
            _ => default,
        };

        return modules.IsDefault || modules.Any(module => RefersToPacksOptionSetter(module.GetMetadataReader()));
    }

    private static bool RefersToPacksOptionSetter(MetadataReader reader)
        => reader.MemberReferences.Select(reader.GetMemberReference).Any(member => reader.StringComparer.Equals(member.Name, PacksOptionSetter)
            && member.Parent.Kind == HandleKind.TypeReference
            && reader.GetTypeReference((TypeReferenceHandle)member.Parent) is var type
            && reader.StringComparer.Equals(type.Name, nameof(LocalizationOptions))
            && reader.StringComparer.Equals(type.Namespace, OptionsNamespace));

    // The localization core, which references no other copy of itself, writes the option with the packs its builds recorded.
    // A file not naming the option, in any case, as Visual Basic may, is never bound.
    private static bool WritesPacks(Compilation compilation)
    {
        if (!SeesOptions(compilation))
        {
            return false;
        }

        foreach (var tree in compilation.SyntaxTrees)
        {
            if (!tree.GetText().ToString().Contains(PacksOption, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var model = compilation.GetSemanticModel(tree);
            if (tree.GetRoot().DescendantTokens().Any(token => token.ValueText.Equals(PacksOption, StringComparison.OrdinalIgnoreCase) && IsPacksWrite(model, token)))
            {
                return true;
            }
        }

        return false;
    }

    // The innermost operation holding the name says what the code does with it: an assignment targeting the option writes it.
    private static bool IsPacksWrite(SemanticModel model, SyntaxToken token)
    {
        for (var node = token.Parent; node is not null; node = node.Parent)
        {
            switch (model.GetOperation(node))
            {
                case null:
                    continue;
                case IPropertyReferenceOperation reference:
                    return IsPacksOption(reference.Property) && reference.Parent is ISimpleAssignmentOperation assignment && assignment.Target == reference;
                case ISimpleAssignmentOperation { Target: IPropertyReferenceOperation reference }:
                    return IsPacksOption(reference.Property) && reference.Syntax.Span.Contains(token.Span);
                default:
                    return false;
            }
        }

        return false;
    }

    private static bool IsPacksOption(IPropertySymbol property)
        => property.Name == PacksOption && property.ContainingType.ToDisplayString() == OptionsName;
}
