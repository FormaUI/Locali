namespace Forma.Locali.Flow;

using Microsoft.CodeAnalysis;

/// <summary>An application that can run a compilation's code: the product compilation no other references, and every product compilation it references.</summary>
/// <param name="Root">The compilation the application is.</param>
/// <param name="Compilations">The application's compilations, the root among them.</param>
internal sealed record StringLocalizerApplication(Compilation Root, IReadOnlyList<Compilation> Compilations);
