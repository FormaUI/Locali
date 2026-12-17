namespace Forma.Locali.Tests.Rules.Files;

public sealed class LocalizedTextHoleShapeCheckerTests
{
    [Theory]
    [InlineData("נשמרו {0}")]
    [InlineData("נשמרו {stored.Value}")]
    public void Should_report_a_text_writing_something_shaped_like_a_hole(string text)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored}.", text));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.LocalizedTextHoleShapedText], diagnostics.Codes());
    }

    [Theory]
    [InlineData("Invoice {0}", "חשבונית {0}")]
    [InlineData("Total: {0:N2}", "סה״כ: {0:N2}")]
    [InlineData("{0,8} left of {1}", "נותרו {0,8} מתוך {1}")]
    public void Should_leave_a_placeholder_its_composite_key_writes_alone(string key, string text)
    {
        // Arrange — Forma's adapter for Microsoft's localizer fills a composite key's text with string.Format.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(key, text));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics.Codes());
    }

    [Theory]
    [InlineData("Invoice {0}", "חשבונית {1}")]
    [InlineData("Invoice {0} for {customer}", "חשבונית {0} עבור {customer}")]
    [InlineData("Invoice {{0}}", "חשבונית {0}")]
    public void Should_report_a_placeholder_no_composite_key_writes(string key, string text)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(key, text));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.LocalizedTextHoleShapedText], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_text_inside_a_section()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithSection("Widget", "Stored {stored}.", "נשמרו {0}"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.LocalizedTextHoleShapedText], diagnostics.Codes());
    }

    [Theory]
    [InlineData("{Count, plural, one {פריט אחד} other {# פריטים}}")]
    [InlineData("נשארו {Count, plural, =0 {אין פריטים} one {פריט אחד} other {# פריטים}} בעגלה")]
    [InlineData("{Gender, select, female {היא שמרה} other {הוא שמר}}")]
    [InlineData("{Place, selectordinal, one {#st} other {#th}}")]
    [InlineData("{Gender, select, female {She} male {He} other {They}}")]
    [InlineData("{Count, plural, one {item} other {items}}")]
    public void Should_report_a_text_writing_an_ICU_expression_once(string text)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored}.", text));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.LocalizedTextHoleShapedText], diagnostics.Codes());
    }

    [Fact]
    public void Should_name_the_ICU_expression_a_text_writes_and_Formas_form_for_it()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored}.", "{Count, plural, one {פריט אחד} other {# פריטים}}"));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Multiple(
            () => Assert.Contains("'{Count, plural, …}'", diagnostic.Message, StringComparison.Ordinal),
            () => Assert.Contains("'[$ [Count] plural; …; $]'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_name_no_Forma_form_for_an_ICU_expression_whose_argument_is_no_name()
    {
        // Arrange — Forma's form names its argument, and '0' is no name it reads.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored}.", "{0, plural, one {פריט אחד} other {# פריטים}}"));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.EndsWith("which the runtime doesn't read, so it renders as written.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_leave_a_hole_whose_format_is_shaped_like_an_ICU_expression_alone()
    {
        // Arrange — the runtime splits on the first colon, so it reads 'Date' as a hole whose format holds the rest.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored on {Date} by {y}.", "{Date:yyyy, plural, one {x} other {y}}"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.DoesNotContain(LintingCodes.LocalizedTextHoleShapedText, diagnostics.Codes());
    }

    [Theory]
    [InlineData("נשמרו {stored}.")]
    [InlineData("השתמשו ב {{curly}}")]
    [InlineData("body { color: red }")]
    [InlineData("{Count, plural}")]
    [InlineData("{see plural, one {below}}")]
    public void Should_leave_a_text_the_runtime_reads_as_written_alone(string text)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored}.", text));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }
}
