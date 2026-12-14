namespace Forma.Locali.Rules.Files;

using Forma.Framework.Localization.Files;
using Forma.Locali.Diagnostics;

/// <summary>Checks that a file of the schema major this build defines declares the very version it defines, since the runtime reads another minor or patch as its own.</summary>
public sealed class SchemaVersionChecker : ILocalizationFileRuleChecker
{
    /// <inheritdoc />
    public LintingCode Code
        => LintingCodes.SchemaVersionMismatch;

    /// <inheritdoc />
    public bool ReadsMetadata
        => true;

    /// <inheritdoc />
    public void Check(LocalizationFileContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The runtime refuses another major, or a version that is not three numbers, and the file's format reports that.
        if (context.ReadSchemaVersion() is not { } schema
            || schema.Major != LocalizationSchema.SupportedMajor
            || context.Field(LocalizationSchema.SchemaVersionField) is not { } written
            || string.Equals(written, LocalizationSchema.CurrentVersion, StringComparison.Ordinal))
        {
            return;
        }

        context.ReportUnrecognized(
            Code,
            context.Marker.ValuePosition,
            $"The file declares schema {written}; this build defines {LocalizationSchema.CurrentVersion}.",
            LintingSeverity.Warning);
    }
}
