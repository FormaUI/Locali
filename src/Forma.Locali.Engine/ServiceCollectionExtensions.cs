namespace Forma.Locali;

using Forma.Locali.Cli;
using Forma.Locali.Documents;
using Forma.Locali.Formats;
using Forma.Locali.Linting;
using Forma.Locali.Projects;
using Forma.Locali.Rules;
using Forma.Locali.Rules.Files;
using Forma.Locali.Rules.Projects;
using Forma.Locali.Rules.Sources;
using Forma.Locali.Sources;

using Microsoft.Extensions.DependencyInjection;

/// <summary>Registers the linting engine in a service collection.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Registers the locale format, the backends a project resolves, target resolution, project loading, the record of Locali's releases, every rule, and the linters that run them; the host supplies the <see cref="LinterOptions"/> and the <see cref="Configuration.ILintingConfiguration"/> a run applies, and the runtime's format, which inspects the files it reads, as the <see cref="Framework.Localization.Files.ILocaleFileFormat"/>.</summary>
    public static IServiceCollection AddLocaliEngine(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<ILocaleFormat, LocaleFormat>();
        services.AddSingleton<ILocaleFormats, LocaleFormats>();
        services.AddSingleton<ILocaleBackends, LocaleBackends>();
        services.AddSingleton<ILintingTargetResolver, LintingTargetResolver>();
        services.AddSingleton<ILocalizationFileLinter, LocalizationFileLinter>();
        services.AddSingleton<IProjectLoader, MSBuildProjectLoader>();
        services.AddSingleton(_ => LocaliReleases.ReadShipped());
        // The finders are asked in this order, so the semantic one answers wherever the contract binds.
        services.AddSingleton<ILocalizerCallsiteFinder, SemanticCallsiteFinder>();
        services.AddSingleton<ILocalizerCallsiteFinder, CSharpSyntacticCallsiteFinder>();
        services.AddSingleton<ILocalizerCallsiteFinder, VisualBasicSyntacticCallsiteFinder>();

        services.AddSingleton<ILocalizationFileRuleChecker, RequiredFieldOrderChecker>();
        services.AddSingleton<ILocalizationFileRuleChecker, UnknownFieldChecker>();
        services.AddSingleton<ILocalizationFileRuleChecker, SchemaVersionChecker>();
        services.AddSingleton<ILocalizationFileRuleChecker, LocalizedTextHolesChecker>();
        services.AddSingleton<ILocalizationFileRuleChecker, LocalizedTextHoleShapeChecker>();
        services.AddSingleton<ILocalizationFileRuleChecker, DuplicateKeyChecker>();
        services.AddSingleton<ILocalizationFileRuleChecker, InconsistentLocalizationChecker>();
        services.AddSingleton<ILocalizationFileRuleChecker, ReservedEntryOrderChecker>();

        services.AddSingleton<ICallsiteRuleChecker, MalformedExpressionChecker>();
        services.AddSingleton<ICallsiteRuleChecker, ValueCountChecker>();
        services.AddSingleton<ICallsiteRuleChecker, PluralArgumentChecker>();
        services.AddSingleton<ICallsiteRuleChecker, GenderArgumentChecker>();
        services.AddSingleton<ICallsiteRuleChecker, SoleArgumentChecker>();
        services.AddSingleton<ICallsiteRuleChecker, PluralOtherFieldChecker>();
        services.AddSingleton<ICallsiteRuleChecker, GenderOtherFieldChecker>();
        services.AddSingleton<ICallsiteRuleChecker, HoleShapeChecker>();
        services.AddSingleton<ICallsiteRuleChecker, BareHoleKeyChecker>();
        services.AddSingleton<ICallsiteRuleChecker, BareExpressionKeyChecker>();
        services.AddSingleton<ICallsiteRuleChecker, ReservedLookupShapeChecker>();
        services.AddSingleton<ICallsiteRuleChecker, ReformattedLookupChecker>();

        services.AddSingleton<IProjectRuleChecker, LocaleConfigPlacementChecker>();
        services.AddSingleton<IProjectRuleChecker, RootNamespaceWithoutTypesChecker>();
        services.AddSingleton<IProjectRuleChecker, UnreachableLocalizationChecker>();
        services.AddSingleton<IProjectRuleChecker, LocalizationCoverageChecker>();
        services.AddSingleton<IProjectRuleChecker, TypeLocalizationChecker>();
        services.AddSingleton<IProjectRuleChecker, TypeNamedFolderChecker>();
        services.AddSingleton<IProjectRuleChecker, CultureCoverageChecker>();
        services.AddSingleton<IProjectRuleChecker, EntryConflictChecker>();
        services.AddSingleton<IProjectRuleChecker, AmbiguousNameChecker>();
        services.AddSingleton<IProjectRuleChecker, CultureInAnotherCaseChecker>();
        services.AddSingleton<IProjectRuleChecker, SecondCultureInNameChecker>();
        services.AddSingleton<IProjectRuleChecker, CultureOutsideSatelliteChecker>();
        services.AddSingleton<IProjectRuleChecker, LocalePackAssemblyChecker>();
        services.AddSingleton<IProjectRuleChecker, LocaleSourceChecker>();
        services.AddSingleton<IProjectRuleChecker, CultureInRootNamespaceChecker>();
        services.AddSingleton<IProjectRuleChecker, RuntimeVersionChecker>();
        services.AddSingleton<IProjectRuleChecker, LocaleFileWithoutFormatChecker>();
        services.AddSingleton<IProjectRuleChecker, UnrecordedLocalePackChecker>();
        services.AddSingleton<IProjectRuleChecker, CompiledLocaleFileChecker>();
        services.AddSingleton<IProjectRuleChecker, LateAdapterRegistrationChecker>();
        services.AddSingleton<IProjectRuleChecker, LoadingBuildErrorChecker>();

        services.AddSingleton<ISchemaLinter, SchemaLinter>();
        services.AddSingleton<ISourceLinter, SourceLinter>();
        services.AddSingleton<IProjectLinter, ProjectLinter>();
        services.AddSingleton<ILintingService, LintingService>();

        return services;
    }
}
