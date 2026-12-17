namespace Forma.Locali.Projects;

/// <summary>The SDK's F# compiler as an F# project's build would run it.</summary>
/// <param name="ProjectPath">The F# project's full path.</param>
/// <param name="Host">The dotnet host the compiler runs on.</param>
/// <param name="Compiler">The compiler's assembly.</param>
/// <param name="Arguments">The arguments the project's build hands the compiler, relative paths among them starting from the project's folder.</param>
/// <param name="OutputFileName">The file name the project's build writes its assembly under, which names the assembly.</param>
internal sealed record FSharpCompilerCall(string ProjectPath, string Host, string Compiler, IReadOnlyList<string> Arguments, string OutputFileName);
