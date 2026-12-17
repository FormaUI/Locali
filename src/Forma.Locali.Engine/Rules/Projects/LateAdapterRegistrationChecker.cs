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
    // the run can't establish on the same collection, or against an adapter call the application can run elsewhere, in the project or
    // a project it references, is left alone.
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

        HashSet<string> referenced = [with(StringComparer.OrdinalIgnoreCase), .. compilation.ReferencedAssemblyNames.Select(name => name.Name)];
        IInvocationOperation[] adapters =
        [
            .. registrations.Adapters,
            .. context.Projects
                .Where(other => !other.IsTestProject && other.Compilation is { AssemblyName: { } name } && referenced.Contains(name) && !ReferenceEquals(other.Compilation, compilation))
                .SelectMany(other => Read(other.Compilation!).Adapters),
        ];
        foreach (var adapter in registrations.Adapters)
        {
            if (registrations.Microsofts.FirstOrDefault(microsoft => StringLocalizerRegistrations.RunsBefore(microsoft, adapter)
                    && StringLocalizerRegistrations.OnSameCollection(microsoft, adapter)
                    && StringLocalizerRegistrations.RunsBeforeEveryAdapter(microsoft, adapters)) is not { } microsoft)
            {
                continue;
            }

            context.Report(
                Code,
                adapter.Syntax.GetLocation().GetLineSpan(),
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
