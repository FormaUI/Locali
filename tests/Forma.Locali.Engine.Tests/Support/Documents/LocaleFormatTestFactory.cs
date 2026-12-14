namespace Forma.Locali.Tests.Support.Documents;

using Forma.Framework.Localization.Json;
using Forma.Locali.Documents;

/// <summary>Hands out the locale format the linter ships with.</summary>
public static class LocaleFormatTestFactory
{
    /// <summary>The JSON format, inspected through the runtime's JSON backend, as the tool registers it.</summary>
    public static ILocaleFormat Json { get; } = new LocaleFormat(new JsonLocaleFileFormat());
}
