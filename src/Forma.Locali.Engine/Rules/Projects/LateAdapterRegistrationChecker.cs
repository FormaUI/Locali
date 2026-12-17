namespace Forma.Locali.Rules.Projects;

using Forma.Locali.Diagnostics;
using Forma.Locali.Flow;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

/// <summary>Checks that no call registering Forma's adapter for Microsoft's <c>IStringLocalizer</c> runs after a call registering Microsoft's localization on the same service collection.</summary>
public sealed class LateAdapterRegistrationChecker : IProjectRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.LateAdapterRegistration;

    /// <inheritdoc />
    public bool HoldsAcrossVersions
        => true;

    // Both register the factory only where nothing is registered yet, so the first call on a collection answers for it, and an order
    // the run can't establish on the same collection, or against an adapter call an application running the project can make
    // elsewhere, in itself or a project it references, is left alone.
    /// <inheritdoc />
    public void Check(ProjectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Project.IsTestProject || context.Project.Compilation is not { } compilation)
        {
            return;
        }

        var registrations = Read(compilation);
        if (registrations.Adapters.Count == 0)
        {
            return;
        }

        Compilation[] products = [.. context.Projects.Where(other => !other.IsTestProject && other.Compilation is not null).Select(other => other.Compilation!)];
        IReadOnlyList<IInvocationOperation>[] applications =
        [
            .. StringLocalizerRegistrations.ApplicationsOf(compilation, products.Contains(compilation) ? products : [.. products, compilation])
                .Select(application => application.Compilations.SelectMany(member => ReferenceEquals(member, compilation) ? registrations.Adapters : Read(member).Adapters).ToList()),
        ];
        foreach (var adapter in registrations.Adapters)
        {
            if (registrations.Microsofts.FirstOrDefault(microsoft => StringLocalizerRegistrations.RegistersBefore(microsoft, adapter)
                    && applications.All(adapters => adapters.All(other => StringLocalizerRegistrations.RegistersBefore(microsoft, other)))) is not { } microsoft)
            {
                continue;
            }

            context.Report(
                Code,
                adapter.Syntax.GetLocation().GetMappedLineSpan(),
                $"Forma's adapter is registered after '{microsoft.TargetMethod.Name}' on the same service collection, and each registers only where nothing is registered yet, so the adapter registers nothing and Microsoft's localizer answers every lookup through IStringLocalizer; register the adapter first.");
        }
    }

    // The registrations the trees of a compilation that name the adapter's registration write.
    private static StringLocalizerRegistrations Read(Compilation compilation)
    {
        var comparison = StringLocalizerRegistrations.Comparison(compilation);
        var trees = compilation.SyntaxTrees.Where(tree => tree.GetText().ToString().Contains(StringLocalizerRegistrations.AdapterRegistration, comparison));
        return StringLocalizerRegistrations.Read(compilation, trees, tree => compilation.GetSemanticModel(tree));
    }
}
