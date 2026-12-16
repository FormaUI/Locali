namespace Forma.Locali.Rules;

using Forma.Locali.Diagnostics;

/// <summary>Checks one thing about a project: its locale files read whole, its files no format reads, or the runtime it compiles against.</summary>
public interface IProjectRuleChecker
{
    /// <summary>The rule this checker reports under.</summary>
    LintingCode Code { get; }

    /// <summary>Whether what the checker finds holds whatever the project's files and lookups mean to the runtime the project takes, since it reads neither.</summary>
    bool HoldsAcrossVersions
        => false;

    /// <summary>Reads the context and reports whatever it finds wrong.</summary>
    /// <param name="context">What the checker reads, and what it reports through.</param>
    void Check(ProjectContext context);
}
