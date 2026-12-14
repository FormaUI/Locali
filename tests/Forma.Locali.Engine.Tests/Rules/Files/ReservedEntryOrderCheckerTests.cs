namespace Forma.Locali.Tests.Rules.Files;

public sealed class ReservedEntryOrderCheckerTests
{
    [Theory]
    [InlineData("$localization", "$shared", "Widget")]
    [InlineData("$localization", "Widget")]
    public void Should_leave_reserved_entries_in_their_order_alone(params string[] order)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.WithReservedOrder(order));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.DoesNotContain(LintingCodes.ReservedEntryOutOfOrder, diagnostics.Codes());
    }

    [Fact]
    public void Should_report_the_shared_section_after_a_reserved_entry_the_runtime_does_not_define_as_resting_on_it()
    {
        // Arrange — another version may define '$fallback' to come before it.
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.WithReservedOrder("$localization", "$fallback", "$shared", "Widget"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.True(Assert.Single(diagnostics, diagnostic => diagnostic.Code == LintingCodes.ReservedEntryOutOfOrder).IsUnrecognized);
    }

    [Fact]
    public void Should_report_the_shared_section_after_an_entry_as_its_own_beside_a_reserved_entry_the_runtime_does_not_define()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.WithReservedOrder("$localization", "$fallback", "Widget", "$shared"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.False(Assert.Single(diagnostics, diagnostic => diagnostic.Code == LintingCodes.ReservedEntryOutOfOrder).IsUnrecognized);
    }

    [Theory]
    [InlineData("$localization", "Widget", "$shared")]
    public void Should_report_a_reserved_entry_after_one_it_has_to_precede(params string[] order)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.WithReservedOrder(order));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Contains(LintingCodes.ReservedEntryOutOfOrder, diagnostics.Codes());
    }
}
