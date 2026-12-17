namespace Forma.Locali.Flow;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

using CSharp = Microsoft.CodeAnalysis.CSharp.Syntax;
using VisualBasic = Microsoft.CodeAnalysis.VisualBasic.Syntax;

/// <summary>The calls code writes registering Forma's adapter for Microsoft's <c>IStringLocalizer</c> and registering Microsoft's localization on a service collection.</summary>
/// <param name="Adapters">Each call registering Forma's adapter.</param>
/// <param name="Microsofts">Each call registering Microsoft's localization on a service collection, <c>AddLocalization</c> and <c>AddViewLocalization</c> among them.</param>
/// <param name="HasUnboundAdapter">Whether a call written as the adapter's registration doesn't compile, so what it registers can't be told.</param>
internal sealed record StringLocalizerRegistrations(IReadOnlyList<IInvocationOperation> Adapters, IReadOnlyList<IInvocationOperation> Microsofts, bool HasUnboundAdapter)
{
    /// <summary>The name of the call registering Forma's adapter.</summary>
    public const string AdapterRegistration = "AddFormaStringLocalizerAdapter";

    private const string AdapterNamespace = "Forma.Framework.Localization.StringLocalizerAdapter";
    private const string LocalizationSuffix = "Localization";
    private const string DependencyInjectionNamespace = "Microsoft.Extensions.DependencyInjection";
    private const string ServiceCollectionName = "IServiceCollection";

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
            foreach (var token in tree.GetRoot().DescendantTokens())
            {
                var isAdapter = string.Equals(token.ValueText, AdapterRegistration, comparison);
                if (!isAdapter && !token.ValueText.EndsWith(LocalizationSuffix, comparison))
                {
                    continue;
                }

                switch (CallAbove(modelOf(tree), token))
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

    /// <summary>Whether one call runs before another: it is a call the other is chained on, or its statement comes first in the same block.</summary>
    /// <param name="earlier">The call that may run first.</param>
    /// <param name="later">The call that may run after it.</param>
    public static bool RunsBefore(IInvocationOperation earlier, IInvocationOperation later)
        => IsChainedOn(later, earlier)
            || (Statement(earlier) is { Parent: IBlockOperation block } first
                && Statement(later) is { Parent: IBlockOperation laterBlock } second
                && block.Syntax == laterBlock.Syntax
                && first.Syntax.SpanStart < second.Syntax.SpanStart);

    /// <summary>Whether a call registering Microsoft's localization runs before every call registering Forma's adapter that can run in its application: one in its compilation, or in a project its compilation references.</summary>
    /// <param name="microsoft">The call registering Microsoft's localization.</param>
    /// <param name="adapters">The calls registering Forma's adapter that the run's code writes.</param>
    public static bool RunsBeforeEveryAdapter(IInvocationOperation microsoft, IEnumerable<IInvocationOperation> adapters)
        => adapters.Where(adapter => MayRunWith(microsoft, adapter)).All(adapter => RunsBefore(microsoft, adapter));

    /// <summary>Whether two calls register on the same service collection: the collection each is chained from is written alike and names the same member, local or parameter.</summary>
    /// <param name="first">One call.</param>
    /// <param name="second">The other call.</param>
    public static bool OnSameCollection(IInvocationOperation first, IInvocationOperation second)
        => Collection(first) is { } one
            && Collection(second) is { } other
            && string.Equals(one.Syntax.ToString(), other.Syntax.ToString(), one.Language == LanguageNames.VisualBasic ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
            && Named(one) is { } symbol
            && SymbolEqualityComparer.Default.Equals(symbol, Named(other));

    // A call of Microsoft's whose name ends in Localization, written on a service collection or on a builder carrying one.
    private static bool IsMicrosoftRegistration(IMethodSymbol method)
        => method.Name.EndsWith(LocalizationSuffix, StringComparison.Ordinal)
            && method.ContainingNamespace?.ToDisplayString().StartsWith("Microsoft.", StringComparison.Ordinal) == true
            && (method.ReducedFrom ?? method) is { IsExtensionMethod: true, Parameters: [var receiver, ..] }
            && (IsServiceCollection(receiver.Type) || receiver.Type.GetMembers("Services").OfType<IPropertySymbol>().Any(services => IsServiceCollection(services.Type)));

    // A call can run in the application of another call in the same compilation, or in a project that compilation references.
    private static bool MayRunWith(IOperation call, IOperation other)
        => call.SemanticModel?.Compilation is not { } compilation
            || other.SemanticModel?.Compilation is not { } otherCompilation
            || ReferenceEquals(compilation, otherCompilation)
            || compilation.ReferencedAssemblyNames.Any(name => string.Equals(name.Name, otherCompilation.AssemblyName, StringComparison.OrdinalIgnoreCase));

    private static bool IsServiceCollection(ITypeSymbol type)
        => IsCollectionInterface(type) || type.AllInterfaces.Any(IsCollectionInterface);

    private static bool IsCollectionInterface(ITypeSymbol type)
        => type.Name == ServiceCollectionName && type.ContainingNamespace?.ToDisplayString() == DependencyInjectionNamespace;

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
