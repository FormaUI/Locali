namespace Forma.Locali.Tests.Rules.Files;

public sealed class EntryValueCheckerTests
{
    [Theory]
    [InlineData("42")]
    [InlineData("true")]
    [InlineData("[\"שמור\", \"שמירה\"]")]
    [InlineData("[1]")]
    public void Should_report_an_entry_given_a_value_that_is_neither_text_nor_null(string value)
    {
        // Arrange
        var content = $$"""
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Save": {{value}}
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.InvalidEntryValue], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_an_entry_inside_a_section_or_a_shared_section()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$shared": { "Save": 1 },
              "Widget": { "Close": false }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.InvalidEntryValue, LintingCodes.InvalidEntryValue], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_metadata_entry_inside_a_section_that_is_not_text()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Widget": { "$localization": 1 }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.InvalidEntryValue], diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_text_and_null_alone()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Save": "שמור",
              "Email": null
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("\"$localization\": 1", "LOC0103")]
    [InlineData("\"$localization\": \"SchemaVersion: 1.0.0; Culture: he;\", \"$shared\": 1", "LOC0116")]
    [InlineData("\"$localization\": \"SchemaVersion: 1.0.0; Culture: he;\", \"$foo\": 1", "LOC0115")]
    public void Should_leave_an_entry_another_rule_reports_alone(string entries, string code)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, $$"""{ {{entries}} }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([code], diagnostics.Codes().Select(lintingCode => lintingCode.Id));
    }
}
