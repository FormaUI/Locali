namespace Forma.Locali.Sources;

using Microsoft.CodeAnalysis;

/// <summary>The localization lookups one syntax tree writes.</summary>
/// <param name="Lookups">The lookups whose key a rule can read.</param>
/// <param name="UnreadableKeys">Where a lookup writes its key as an expression no rule can read.</param>
/// <param name="InterpolatedKeys">Where a lookup writes its key as an interpolated string with holes.</param>
public sealed record LocalizerLookups(
    IReadOnlyList<LocalizerLookup> Lookups,
    IReadOnlyList<FileLinePositionSpan> UnreadableKeys,
    IReadOnlyList<FileLinePositionSpan> InterpolatedKeys)
{
    /// <summary>The lookups taking their key from a parameter of their own method, whose calls write the key.</summary>
    public IReadOnlyList<ForwardedKey> ForwardedKeys { get; init; } = [];

    /// <summary>The lookups the compilation can't bind.</summary>
    public IReadOnlyList<UncompiledLookup> UncompiledLookups { get; init; } = [];

    /// <summary>Where a lookup through Microsoft's <c>IStringLocalizer</c> writes its key as anything but text, which no rule reads.</summary>
    public IReadOnlyList<FileLinePositionSpan> UnreadStringLocalizerKeys { get; init; } = [];

    /// <summary>A tree that looks nothing up.</summary>
    public static LocalizerLookups Empty { get; } = new([], [], []);
}
