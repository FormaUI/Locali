namespace Forma.Locali.Rules;

using Forma.Locali.Diagnostics;

/// <summary>Checks one thing about a localization file.</summary>
public interface ILocalizationFileRuleChecker
{
    /// <summary>The rule this checker reports under.</summary>
    LintingCode Code { get; }

    /// <summary>Whether the checker reads the metadata's fields, so it runs only on a file whose metadata parses.</summary>
    bool ReadsMetadata { get; }

    /// <summary>Whether what the checker finds holds whatever version of the runtime reads the file, since it reads the file's JSON alone.</summary>
    bool HoldsAcrossVersions
        => false;

    /// <summary>Reads the context and reports whatever it finds wrong.</summary>
    /// <param name="context">What the checker reads, and what it reports through.</param>
    void Check(LocalizationFileContext context);
}
