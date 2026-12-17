namespace Forma.Locali.Flow;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

using CSharp = Microsoft.CodeAnalysis.CSharp.Syntax;
using VisualBasic = Microsoft.CodeAnalysis.VisualBasic.Syntax;

/// <summary>The calls code writes registering Forma's adapter for Microsoft's <c>IStringLocalizer</c> and registering Microsoft's localization.</summary>
/// <param name="Adapters">Each call registering Forma's adapter.</param>
/// <param name="Microsofts">Each call of Microsoft's that registers its localizer factory: <c>AddLocalization</c>, and <c>AddViewLocalization</c>, <c>AddMvcLocalization</c> and <c>AddDataAnnotationsLocalization</c> on an MVC builder.</param>
/// <param name="HasUnboundAdapter">Whether a call written as the adapter's registration doesn't compile, so what it registers can't be told.</param>
internal sealed record StringLocalizerRegistrations(IReadOnlyList<IInvocationOperation> Adapters, IReadOnlyList<IInvocationOperation> Microsofts, bool HasUnboundAdapter)
{
    /// <summary>The name of the call registering Forma's adapter.</summary>
    public const string AdapterRegistration = "AddFormaStringLocalizerAdapter";

    private const string AdapterNamespace = "Forma.Framework.Localization.StringLocalizerAdapter";
    private const string LocalizationSuffix = "Localization";
    private const string DependencyInjectionNamespace = "Microsoft.Extensions.DependencyInjection";

    // Microsoft's calls that register its localizer factory, each by the type declaring it.
    private static readonly HashSet<(string Type, string Method)> MicrosoftRegistrations =
    [
        ("LocalizationServiceCollectionExtensions", "AddLocalization"),
        ("MvcLocalizationMvcBuilderExtensions", "AddViewLocalization"),
        ("MvcLocalizationMvcBuilderExtensions", "AddMvcLocalization"),
        ("MvcLocalizationMvcCoreBuilderExtensions", "AddViewLocalization"),
        ("MvcLocalizationMvcCoreBuilderExtensions", "AddMvcLocalization"),
        ("MvcDataAnnotationsMvcBuilderExtensions", "AddDataAnnotationsLocalization"),
        ("MvcDataAnnotationsMvcCoreBuilderExtensions", "AddDataAnnotationsLocalization"),
    ];

    // The calls that take a registration out of a service collection, or put another in its place.
    private static readonly HashSet<string> Removals = ["Remove", "RemoveAll", "RemoveAt", "Replace", "Clear"];

    /// <summary>Reads the registrations the trees write.</summary>
    /// <param name="compilation">The compilation holding the trees.</param>
    /// <param name="trees">The trees to read.</param>
    /// <param name="modelOf">The semantic model of a tree.</param>
    public static StringLocalizerRegistrations Read(Compilation compilation, IEnumerable<SyntaxTree> trees, Func<SyntaxTree, SemanticModel> modelOf)
    {
        ArgumentNullException.ThrowIfNull(compilation);
        ArgumentNullException.ThrowIfNull(trees);
        ArgumentNullException.ThrowIfNull(modelOf);

        var adapters = new List<IInvocationOperation>();
        var microsofts = new List<IInvocationOperation>();
        var hasUnboundAdapter = false;
        var comparison = Comparison(compilation);
        foreach (var tree in trees)
        {
            SemanticModel? model = null;
            foreach (var token in tree.GetRoot().DescendantTokens())
            {
                var isAdapter = string.Equals(token.ValueText, AdapterRegistration, comparison);
                if (!isAdapter && !token.ValueText.EndsWith(LocalizationSuffix, comparison))
                {
                    continue;
                }

                switch (CallAbove(model ??= modelOf(tree), token))
                {
                    case IInvocationOperation { TargetMethod: var method } invocation when method.Name == AdapterRegistration && method.ContainingNamespace?.ToDisplayString() == AdapterNamespace:
                        adapters.Add(invocation);
                        break;
                    case IInvocationOperation { TargetMethod: var method } invocation when IsMicrosoftRegistration(method):
                        microsofts.Add(invocation);
                        break;
                    case IInvalidOperation when isAdapter:
                        hasUnboundAdapter = true;
                        break;
                }
            }
        }

        return new StringLocalizerRegistrations(adapters, microsofts, hasUnboundAdapter);
    }

    /// <summary>How a compilation's language compares the names code writes.</summary>
    /// <param name="compilation">The compilation.</param>
    public static StringComparison Comparison(Compilation compilation)
        => compilation?.Language == LanguageNames.VisualBasic ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>The applications that can run a compilation's code: each product compilation no other references, that is the compilation or references it, with every product compilation it references; or, where none is, the compilation with those it references.</summary>
    /// <param name="compilation">The compilation whose code runs.</param>
    /// <param name="products">The run's compilations of product code.</param>
    public static IReadOnlyList<StringLocalizerApplication> ApplicationsOf(Compilation compilation, IReadOnlyList<Compilation> products)
    {
        ArgumentNullException.ThrowIfNull(compilation);
        ArgumentNullException.ThrowIfNull(products);

        StringLocalizerApplication Of(Compilation root)
        {
            return new(root, [.. products.Where(product => ReferenceEquals(product, root) || References(root, product))]);
        }

        List<StringLocalizerApplication> applications =
        [
            .. products
                .Where(root => !products.Any(other => !ReferenceEquals(other, root) && References(other, root)))
                .Where(root => ReferenceEquals(root, compilation) || References(root, compilation))
                .Select(Of),
        ];

        return applications.Count > 0 ? applications : [Of(compilation)];
    }

    /// <summary>Whether one call runs before another: it is a call the other is chained on, or a call its statement always makes, where that statement comes first in the same block.</summary>
    /// <param name="earlier">The call that may run first.</param>
    /// <param name="later">The call that may run after it.</param>
    public static bool RunsBefore(IInvocationOperation earlier, IInvocationOperation later)
        => IsChainedOn(later, earlier)
            || (Statement(earlier) is { Parent: IBlockOperation block } first
                && Statement(later) is { Parent: IBlockOperation laterBlock } second
                && block.Syntax == laterBlock.Syntax
                && first.Syntax.SpanStart < second.Syntax.SpanStart
                && RunsWithItsStatement(earlier));

    /// <summary>Whether a call of Microsoft's registers its localizer factory before a call registering Forma's adapter, so the adapter's registers nothing: it runs before it, on the same collection, and nothing between them takes a registration out or puts another in its place.</summary>
    /// <param name="microsoft">The call of Microsoft's.</param>
    /// <param name="adapter">The call registering Forma's adapter.</param>
    public static bool RegistersBefore(IInvocationOperation microsoft, IInvocationOperation adapter)
        => RunsBefore(microsoft, adapter) && OnSameCollection(microsoft, adapter) && !RemovesBetween(microsoft, adapter);

    /// <summary>Whether two calls register on the same service collection: the collection each is chained from is written alike and names the same member, local or parameter.</summary>
    /// <param name="first">One call.</param>
    /// <param name="second">The other call.</param>
    public static bool OnSameCollection(IInvocationOperation first, IInvocationOperation second)
        => Collection(first) is { } one
            && Collection(second) is { } other
            && string.Equals(one.Syntax.ToString(), other.Syntax.ToString(), one.Language == LanguageNames.VisualBasic ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
            && Named(one) is { } symbol
            && SymbolEqualityComparer.Default.Equals(symbol, Named(other));

    // One of Microsoft's calls that register its localizer factory, by the type declaring it.
    private static bool IsMicrosoftRegistration(IMethodSymbol method)
        => method.ContainingType is { } type
            && type.ContainingNamespace?.ToDisplayString() == DependencyInjectionNamespace
            && MicrosoftRegistrations.Contains((type.Name, method.Name));

    // An application references a compilation where its own references name the compilation's assembly.
    private static bool References(Compilation referencing, Compilation referenced)
        => referenced.AssemblyName is { } name && referencing.ReferencedAssemblyNames.Any(identity => string.Equals(identity.Name, name, StringComparison.OrdinalIgnoreCase));

    // The call a name is written in: the nearest invocation above it, or one the compilation can't bind.
    private static IOperation? CallAbove(SemanticModel model, SyntaxToken token)
    {
        var node = token.Parent;
        for (var level = 0; node is not null && level < 4; level++, node = node.Parent)
        {
            switch (model.GetOperation(node))
            {
                case IInvocationOperation invocation:
                    return invocation;
                case IInvalidOperation invalid when node is CSharp.InvocationExpressionSyntax or VisualBasic.InvocationExpressionSyntax:
                    return invalid;
            }
        }

        return null;
    }

    private static bool IsChainedOn(IInvocationOperation later, IInvocationOperation earlier)
    {
        for (var receiver = Receiver(later); receiver is IInvocationOperation chained; receiver = Receiver(chained))
        {
            if (chained.Syntax == earlier.Syntax)
            {
                return true;
            }
        }

        return false;
    }

    // A call runs whenever its statement does where nothing between them chooses whether it runs: no condition, coalescing, conditional
    // access, loop or function.
    private static bool RunsWithItsStatement(IOperation call)
    {
        for (var current = call; current.Parent is { } parent; current = parent)
        {
            switch (parent)
            {
                case IBlockOperation:
                    return true;
                case IInvocationOperation or IArgumentOperation or IConversionOperation or IParenthesizedOperation or IPropertyReferenceOperation or IAwaitOperation
                    or IExpressionStatementOperation or ISimpleAssignmentOperation or IReturnOperation
                    or IVariableInitializerOperation or IVariableDeclaratorOperation or IVariableDeclarationOperation or IVariableDeclarationGroupOperation:
                    continue;
                default:
                    return false;
            }
        }

        return false;
    }

    // Whether a call taking a registration out of a collection, or putting another in its place, is made from the statement of the first
    // call to that of the second.
    private static bool RemovesBetween(IInvocationOperation first, IInvocationOperation second)
    {
        if (Statement(first) is not { Parent: IBlockOperation block } from || Statement(second) is not { } to)
        {
            return true;
        }

        var statements = block.Operations.Select(statement => statement.Syntax).ToList();
        var start = statements.IndexOf(from.Syntax);
        var end = statements.IndexOf(to.Syntax);

        return start < 0 || end < start
            || block.Operations.Skip(start).Take(end - start + 1).Any(statement => statement.DescendantsAndSelf().OfType<IInvocationOperation>().Any(call => Removals.Contains(call.TargetMethod.Name)));
    }

    // The collection a registration is chained from: its receiver, through each call chained before it.
    private static IOperation? Collection(IInvocationOperation invocation)
    {
        var receiver = Receiver(invocation);
        while (receiver is IInvocationOperation chained && Receiver(chained) is { } inner)
        {
            receiver = inner;
        }

        return receiver;
    }

    private static IOperation? Receiver(IInvocationOperation invocation)
    {
        var receiver = invocation.Instance ?? (invocation.TargetMethod.IsExtensionMethod && invocation.Arguments.Length > 0 ? invocation.Arguments[0].Value : null);
        while (receiver is IConversionOperation { IsImplicit: true } conversion)
        {
            receiver = conversion.Operand;
        }

        return receiver;
    }

    private static ISymbol? Named(IOperation operation)
        => operation switch
        {
            IPropertyReferenceOperation property => property.Property,
            ILocalReferenceOperation local => local.Local,
            IParameterReferenceOperation parameter => parameter.Parameter,
            IFieldReferenceOperation field => field.Field,
            _ => null,
        };

    private static IOperation? Statement(IOperation operation)
    {
        for (var current = operation; current.Parent is { } parent; current = parent)
        {
            if (parent is IBlockOperation)
            {
                return current;
            }
        }

        return null;
    }
}
