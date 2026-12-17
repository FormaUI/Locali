namespace Forma.Locali.Flow;

using System.Collections.Concurrent;

using Forma.Locali.Configuration;
using Forma.Locali.Diagnostics;
using Forma.Locali.Projects;
using Forma.Locali.Sources;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

/// <summary>Follows the locale each lookup reads back to where the localization runtime decided its type, across the projects of a run.</summary>
public sealed class LocaleFlow
{
    private readonly FlowRun _run;
    private readonly ConcurrentDictionary<(SymbolKey Member, SymbolKey? Instance, Compilation? Test), IReadOnlyList<FlowValue>> _memo = new();
    private readonly ConcurrentDictionary<(SymbolKey Member, SymbolKey? Instance, Compilation? Test), IReadOnlyList<FlowValue>> _analysisMemo = new();

    /// <summary>Reads the run's projects and binds the hints it reads.</summary>
    /// <param name="projects">Every project the run loaded.</param>
    /// <param name="hints">Every member hint the run reads.</param>
    /// <param name="keyHints">Every key hint the run reads.</param>
    public LocaleFlow(IReadOnlyList<LoadedProject> projects, IReadOnlyList<LocaleMemberHint> hints, IReadOnlyList<LocaleKeyHint> keyHints)
    {
        ArgumentNullException.ThrowIfNull(projects);
        ArgumentNullException.ThrowIfNull(hints);
        ArgumentNullException.ThrowIfNull(keyHints);

        _run = new FlowRun(projects, hints, keyHints);
        KeyedMethods = _run.KeyHints.IsEmpty
            ? KeyedMethods.None
            : new KeyedMethods(_run.KeyHints.Compiled.Select(keyed => keyed.Method.Name).ToHashSet(StringComparer.Ordinal), method => _run.KeyHints.Of(method)?.KeyOrdinal);
    }

    /// <summary>The methods a key hint binds that no project of the run builds, each call to which is a lookup of its key.</summary>
    public KeyedMethods KeyedMethods { get; }

    /// <summary>Whether Forma's adapter answers a project's lookups through Microsoft's <c>IStringLocalizer</c> in an application running them, or null where the run can't tell.</summary>
    /// <param name="project">The project, one of the run's.</param>
    public bool? AdapterAnswersStringLocalizer(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        return project.Compilation is { } compilation ? _run.StringLocalizerAnswer(compilation).Answers : false;
    }

    /// <summary>Why the run can't tell whether Forma's adapter answers a project's lookups through Microsoft's <c>IStringLocalizer</c>, in a clause, or null where it can.</summary>
    /// <param name="project">The project, one of the run's.</param>
    public string? AdapterAnswerUnknown(LoadedProject project)
    {
        ArgumentNullException.ThrowIfNull(project);

        return project.Compilation is { } compilation ? _run.StringLocalizerAnswer(compilation).Unknown : null;
    }

    /// <summary>What is wrong in the hints, and where the flow or a method's body contradicts one, as far as the lookups resolved so far tell.</summary>
    public IReadOnlyList<LintingDiagnostic> GetDiagnostics()
        => [.. _run.Hints.GetDiagnostics(), .. _run.KeyHints.GetDiagnostics()];

    /// <summary>The lookups a project's callsites made, each with the types its locale reads and the paths that ended before reaching one.</summary>
    /// <param name="project">The project, one of the run's.</param>
    /// <param name="lookups">The lookups its callsites made.</param>
    public IReadOnlyList<LocalizerLookup> Resolve(LoadedProject project, IReadOnlyList<LocalizerLookup> lookups)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(lookups);

        if (project.Compilation is not { } compilation)
        {
            return lookups;
        }

        // A lookup through Microsoft's localizer reads Forma's entries only where an application running it has Forma's adapter answer it.
        var usesStringLocalizer = lookups.Any(lookup => lookup.UsesStringLocalizer) && _run.StringLocalizerAnswer(compilation).Answers == true;

        return [.. lookups
            .Where(lookup => !lookup.UsesStringLocalizer || usesStringLocalizer)
            .AsParallel()
            .AsOrdered()
            .Select(lookup => lookup.Receiver is null ? lookup : Resolve(compilation, lookup))];
    }

    private LocalizerLookup Resolve(Compilation compilation, LocalizerLookup lookup)
    {
        var node = lookup.Receiver!;
        var model = _run.ModelOf(compilation, node.SyntaxTree);
        var operation = model.GetOperation(node);

        // A hinted call reads its locale where the hint says, and any other lookup through its receiver.
        var isHinted = operation is IInvocationOperation called && _run.KeyHints.Of(called.TargetMethod) is not null;
        var receiver = operation switch
        {
            IPropertyReferenceOperation indexer => indexer.Instance,
            IInvocationOperation invocation => invocation.Instance,
            _ => null,
        };

        if (operation is null || receiver is null && !isHinted || Enclosing(model, node.SpanStart) is not { } enclosing)
        {
            return lookup with { Receiver = null, Gaps = [new LocaleGap(LocaleGapKind.Unsupported, node.ToString())] };
        }

        var evaluator = new FlowEvaluator(_run, _memo, _analysisMemo, _run.IsTest(compilation) ? compilation : null);
        var values = evaluator.EntryFrames(compilation, enclosing, 0).SelectMany(frame => isHinted ? evaluator.LocaleOf(operation, frame) : evaluator.Evaluate(receiver, frame)).ToArray();
        if (values.Length == 0)
        {
            return lookup with { Receiver = null };
        }

        var (origins, gaps) = Settle(values);

        return lookup with { Receiver = null, Origins = origins, Gaps = gaps };
    }

    /// <summary>The lookups keys passed through parameters make where the calls of their methods write them as text, by the project holding each call, and the keys some call writes otherwise or no call of the run writes at all.</summary>
    /// <param name="keys">Every key the run's callsites take from a parameter, with the project holding it.</param>
    public ForwardedLookups Forward(IReadOnlyList<(LoadedProject Project, ForwardedKey Key)> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);

        var byCall = new Dictionary<(string Project, FileLinePositionSpan Key), (LocalizerLookup Site, List<FlowValue> Values)>();
        var unforwarded = new List<ForwardedKey>();
        foreach (var (project, key) in keys)
        {
            if (project.Compilation is not { } compilation
                || _run.ModelOf(compilation, key.Lookup.SyntaxTree).GetOperation(key.Lookup) is not { } lookup
                || KeyParameter(lookup) is not { } parameter)
            {
                unforwarded.Add(key);
                continue;
            }

            var calls = new List<ForwardedCall>();
            if (!new FlowEvaluator(_run, _memo, _analysisMemo).Forward(lookup, parameter, calls))
            {
                unforwarded.Add(key with { IsCalledFromOutside = parameter.ContainingSymbol is IMethodSymbol method && FlowEvaluator.IsLibraryMember(method, compilation) });
            }

            // A call reaching several lookups is one lookup of its key, in every type they read.
            foreach (var call in calls)
            {
                if (SemanticCallsiteReader.Read(call.Call, call.Call.Arguments, call.KeyOrdinal) is not { } site || _run.ProjectOf(call.Compilation) is not { } caller)
                {
                    continue;
                }

                var entry = (caller.Path, site.Key.Location);
                if (!byCall.TryGetValue(entry, out var known))
                {
                    known = (site with { Arguments = LocalizerArguments.Unknown, IsFormatString = false }, []);
                    byCall[entry] = known;
                }

                known.Values.AddRange(call.Values);
            }
        }

        var byProject = byCall
            .GroupBy(entry => entry.Key.Project, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                IReadOnlyList<LocalizerLookup> (group) => [.. group.Select(entry => Settled(entry.Value.Site, entry.Value.Values))],
                StringComparer.OrdinalIgnoreCase);

        return new ForwardedLookups(byProject, unforwarded);
    }

    private static LocalizerLookup Settled(LocalizerLookup site, List<FlowValue> values)
    {
        var (origins, gaps) = Settle(values);

        return site with { Origins = origins, Gaps = gaps };
    }

    // Locales group into the types they read, and every other value is where a path ended.
    private static (LocaleOrigin[] Origins, LocaleGap[] Gaps) Settle(IReadOnlyList<FlowValue> values)
    {
        var origins = values
            .OfType<FlowValue.Locale>()
            .GroupBy(locale => (SymbolKey.Of(locale.Type), locale.IsApproximate, locale.Evidence, locale.Hint))
            .Select(group => new LocaleOrigin(group.First().Type, group.First().Root, group.Key.IsApproximate, group.Key.Evidence, group.Key.Hint))
            .ToArray();
        var gaps = values
            .Select(value => value switch
            {
                FlowValue.Gap gap => new LocaleGap(gap.Kind, gap.Detail),
                FlowValue.Locale => null,
                _ => new LocaleGap(LocaleGapKind.Unsupported, $"a value that is not a locale, {value.GetType().Name}"),
            })
            .OfType<LocaleGap>()
            .Distinct()
            .ToArray();

        return (origins, gaps);
    }

    // The parameter a lookup writes as its key: its first argument, or the one a hint names.
    private IParameterSymbol? KeyParameter(IOperation lookup)
    {
        IOperation? key = lookup switch
        {
            IPropertyReferenceOperation indexer => indexer.Arguments.FirstOrDefault(argument => argument.Parameter?.Ordinal == 0)?.Value,
            IInvocationOperation invocation when (_run.KeyHints.Of(invocation.TargetMethod)?.KeyOrdinal ?? 0) is var ordinal
                => invocation.Arguments.FirstOrDefault(argument => argument.Parameter?.Ordinal == ordinal)?.Value,
            _ => null,
        };
        while (key is IConversionOperation conversion)
        {
            key = conversion.Operand;
        }

        return (key as IParameterReferenceOperation)?.Parameter;
    }

    // A lambda or a local function runs as part of the member holding it.
    private static ISymbol? Enclosing(SemanticModel model, int position)
    {
        var symbol = model.GetEnclosingSymbol(position);
        while (symbol is IMethodSymbol { MethodKind: MethodKind.AnonymousFunction or MethodKind.LocalFunction })
        {
            symbol = symbol.ContainingSymbol;
        }

        return symbol;
    }
}
