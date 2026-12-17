namespace Forma.Locali.Sources;

using Microsoft.CodeAnalysis;

/// <summary>A lookup written through a localizer's member that the compilation can't bind, so no rule reads it.</summary>
/// <param name="Location">Where the lookup is written.</param>
/// <param name="Error">The compiler's first error at the lookup, or null where it reports none there.</param>
/// <param name="UsesStringLocalizer">Whether the lookup goes through Microsoft's <c>IStringLocalizer</c>.</param>
public sealed record UncompiledLookup(FileLinePositionSpan Location, string? Error, bool UsesStringLocalizer);
