namespace Forma.Locali.Linting;

using Forma.Locali.Diagnostics;
using Forma.Locali.Documents;

/// <summary>Checks a file against what its format finds wrong with it, and against the schema strictly where the runtime is permissive.</summary>
public interface ISchemaLinter
{
    /// <summary>Everything the file's format and the rules find wrong with the file, what the format finds first.</summary>
    /// <param name="document">The file to check, inspected under the culture its name gives it.</param>
    IReadOnlyList<LintingDiagnostic> Lint(LocalizationDocument document);
}
