namespace Forma.Locali.Tests.Rules.Files;

public sealed class LocalizedTextHolesCheckerTests
{
    [Fact]
    public void Should_report_a_text_filling_a_hole_the_key_does_not_name()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored} of {total}.", "מתוך {total} נשמרו {totl}."));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.UnknownLocalizedTextHole], diagnostics.Codes());
    }

    [Fact]
    public void Should_accept_a_text_that_reorders_the_key_s_holes()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored} of {total}.", "מתוך {total} נשמרו {stored}."));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_accept_a_text_that_drops_a_hole()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored} of {total}.", "נשמרו {stored}."));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_accept_a_text_that_is_deliberately_the_key()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithNullLocalizationEntry("Stored {stored} of {total}."));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_not_read_the_metadata_entry_as_a_text()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithBracedMarker);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_accept_a_text_naming_the_key_s_hole_as_a_plural_argument()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(
                "{selected} selected",
                "[$ [selected] plural; one: נבחר אחד; other: # נבחרו; $]"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_plural_argument_the_key_does_not_name()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(
                "{selected} selected",
                "[$ [selectd] plural; one: נבחר אחד; other: # נבחרו; $]"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.UnknownLocalizedTextHole], diagnostics.Codes());
    }

    [Fact]
    public void Should_say_the_key_s_own_text_shows_where_a_plural_counts_a_name_the_key_does_not_name()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(
                "{selected} selected",
                "[$ [selectd] plural; one: נבחר אחד; other: # נבחרו; $]"));

        // Act
        var diagnostic = SchemaLinterTestFactory.Create().Lint(document).Single();

        // Assert
        Assert.EndsWith("counts 'selectd', which the key does not name, so the runtime shows the key's own text in its place.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_say_the_other_field_renders_where_a_gender_reads_a_name_the_key_does_not_name()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(
                "[$ [Rider] gender; female: She won; other: They won; $]",
                "[$ [Ridr] gender; female: היא ניצחה; other: ניצחו; $]"));

        // Act
        var diagnostic = SchemaLinterTestFactory.Create().Lint(document).Single();

        // Assert
        Assert.EndsWith("reads the gender of 'Ridr', which the key does not name, so the expression renders its 'other' field.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_say_a_hole_the_key_does_not_name_renders_as_written()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored}.", "נשמרו {stord}."));

        // Act
        var diagnostic = SchemaLinterTestFactory.Create().Lint(document).Single();

        // Assert
        Assert.EndsWith("fills 'stord', which the key does not name, so it renders as written.", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_accept_a_text_whose_key_names_its_hole_as_a_plural_argument()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(
                "[$ [count] plural; one: # file; other: # files; $]",
                "{count} קבצים"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_each_unknown_hole_once_however_often_it_appears()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored}.", "{totl} נשמרו {totl}."));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.UnknownLocalizedTextHole], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_hole_after_a_run_the_runtime_reads_through_its_first_closing_brace()
    {
        // Arrange — the runtime reads '{x{Count, plural, one {a}' as one run, so the expression inside it is no expression and '{b}' is a hole.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored}.", "{x{Count, plural, one {a} other {b}}}"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        var diagnostic = Assert.Single(diagnostics, diagnostic => diagnostic.Code == LintingCodes.UnknownLocalizedTextHole);
        Assert.Contains("fills 'b'", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_accept_escaped_braces_as_literal_text()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Use {{curly}} braces.", "השתמשו בסוגריים {{מסולסלים}}."));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_point_at_the_text_that_carries_the_hole()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("Stored {stored} of {total}.", "נשמרו {totl}."));

        // Act
        var diagnostic = SchemaLinterTestFactory.Create().Lint(document).Single();

        // Assert
        Assert.Equal(4, diagnostic.Line);
        Assert.Equal(34, diagnostic.Column);
    }
}
