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
