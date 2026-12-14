namespace Forma.Locali.Tests.Linting;

public sealed class SchemaLinterTests
{
    [Fact]
    public void Should_report_a_marker_that_is_not_the_first_entry()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithTrailingMarker("SchemaVersion: 1.0.0; Culture: he;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.MarkerNotFirst], diagnostics.Codes());
    }

    [Fact]
    public void Should_count_a_section_as_one_entry_before_the_marker()
    {
        // Arrange — the section holds two entries but is one property of the file.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """{ "Widget": { "Today": "היום", "Tomorrow": "מחר" }, "$localization": "SchemaVersion: 1.0.0; Culture: he;" }""");

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document, "he"));

        // Assert
        Assert.Contains("is entry 2;", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_report_a_marker_that_follows_an_empty_section()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """{ "Widget": { }, "$localization": "SchemaVersion: 1.0.0; Culture: he;" }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.MarkerNotFirst], diagnostics.Codes());
    }

    [Fact]
    public void Should_check_the_last_of_two_markers_as_the_runtime_reads_it()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Today": "היום",
              "$localization": "SchemaVersion: 1.0.0; Culture: es;"
            }
            """);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Contains(LintingCodes.CultureMismatch, diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_alone_a_first_marker_the_runtime_does_not_read()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """
            {
              "$localization": "SchemaVersion: 9; Culture: es;",
              "Today": "היום",
              "$localization": "SchemaVersion: 1.0.0; Culture: he;"
            }
            """);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.MarkerNotFirst, LintingCodes.DuplicateKey], diagnostics.Codes());
    }

    [Fact]
    public void Should_treat_a_marker_out_of_first_place_as_a_warning()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithTrailingMarker("SchemaVersion: 1.0.0; Culture: he;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal(LintingSeverity.Warning, diagnostics.SoleSeverity());
    }

    [Fact]
    public void Should_report_a_malformed_marker()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion 1.0.0"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.MalformedMetadata], diagnostics.Codes());
    }

    [Fact]
    public void Should_check_the_entries_of_a_file_whose_metadata_is_malformed()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """
            {
              "$localization": "SchemaVersion 1.0.0",
              "Today": "היום",
              "Today": "היום"
            }
            """);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.MalformedMetadata, LintingCodes.DuplicateKey], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_last_marker_that_is_not_text_and_the_repeat()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Today": "היום",
              "$localization": 1
            }
            """);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.MarkerNotFirst, LintingCodes.MalformedMetadata, LintingCodes.DuplicateKey], diagnostics.Codes());
    }

    [Fact]
    public void Should_check_nothing_more_in_a_file_carrying_no_marker()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """{ "Today": "היום", "Today": "היום" }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.MissingMarker], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_missing_required_field()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.0.0;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.MissingRequiredField], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_required_fields_written_out_of_order()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("Culture: he; SchemaVersion: 1.0.0;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.RequiredFieldOutOfOrder], diagnostics.Codes());
    }

    [Fact]
    public void Should_treat_required_fields_out_of_order_as_a_warning()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("Culture: he; SchemaVersion: 1.0.0;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal(LintingSeverity.Warning, diagnostics.SoleSeverity());
    }

    [Fact]
    public void Should_report_a_schema_version_this_build_does_not_define()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.1.0; Culture: he;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.SchemaVersionMismatch], diagnostics.Codes());
    }

    [Fact]
    public void Should_treat_a_differing_minor_version_as_a_warning()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.1.0; Culture: he;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal(LintingSeverity.Warning, diagnostics.SoleSeverity());
    }

    [Fact]
    public void Should_treat_a_differing_major_version_as_an_error()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 2.0.0; Culture: he;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal(LintingSeverity.Error, diagnostics.SoleSeverity());
    }

    [Fact]
    public void Should_report_a_field_the_schema_does_not_define()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.0.0; Culture: he; Translator: Dana;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.UnknownMetadataField], diagnostics.Codes());
    }

    [Theory]
    [InlineData("SchemaVersion: 1.1.0; Culture: he;")]
    [InlineData("SchemaVersion: 2.0.0; Culture: he;")]
    [InlineData("SchemaVersion: 1.0.0; Culture: he; Fallback: en;")]
    public void Should_report_a_schema_version_or_a_field_this_build_does_not_define_as_one_another_version_may(string marker)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker(marker));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document, "he"));

        // Assert
        Assert.True(diagnostic.IsUnrecognized);
    }

    [Fact]
    public void Should_treat_an_unknown_field_as_a_warning()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.0.0; Culture: he; Translator: Dana;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal(LintingSeverity.Warning, diagnostics.SoleSeverity());
    }

    [Fact]
    public void Should_accept_the_optional_fields()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.0.0; Culture: he; Author: Dana; Revision: 3;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_culture_the_file_name_does_not_give_it()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.0.0; Culture: es;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal([LintingCodes.CultureMismatch], diagnostics.Codes());
    }

    [Fact]
    public void Should_treat_a_culture_mismatch_as_an_error()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.0.0; Culture: es;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal(LintingSeverity.Error, diagnostics.SoleSeverity());
    }

    [Fact]
    public void Should_point_at_the_line_the_marker_sits_on()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.0.0; Culture: es;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Equal(2, diagnostics.Single().Line);
    }

    [Fact]
    public void Should_write_a_diagnostic_an_editor_can_navigate_to()
    {
        // Arrange
        var diagnostic = new LintingDiagnostic("C:/x/Colocated.he.json", 2, 20, LintingSeverity.Error, LintingCodes.CultureMismatch, "Wrong.");

        // Act
        var written = diagnostic.ToString();

        // Assert
        Assert.Equal("C:/x/Colocated.he.json(2,20): error LOC0108: Wrong.", written);
    }

    [Fact]
    public void Should_count_what_a_rule_finds_beneath_a_reserved_entry_the_runtime_does_not_define_as_resting_on_it()
    {
        // Arrange — another version may define what '$fallback' holds, numbers among it.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "$fallback": { "Count": 5 } }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.ReservedShapedKey, LintingCodes.InvalidEntryValue], diagnostics.Codes().OrderBy(code => code.Id, StringComparer.Ordinal)),
            () => Assert.All(diagnostics, diagnostic => Assert.True(diagnostic.IsUnrecognized)));
    }

    [Fact]
    public void Should_count_what_a_rule_finds_beside_a_reserved_entry_the_runtime_does_not_define_as_its_own()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "$fallback": "en", "Count": 5 }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.False(Assert.Single(diagnostics, diagnostic => diagnostic.Code == LintingCodes.InvalidEntryValue).IsUnrecognized);
    }

    [Fact]
    public void Should_count_what_a_rule_finds_in_a_file_of_another_schema_major_as_resting_on_it()
    {
        // Arrange — the file's culture differs from its name's, which the schema it declares may not hold it to.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 2.0.0; Culture: en;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.SchemaVersionMismatch, LintingCodes.CultureMismatch], diagnostics.Codes().OrderBy(code => code.Id, StringComparer.Ordinal)),
            () => Assert.All(diagnostics, diagnostic => Assert.True(diagnostic.IsUnrecognized)));
    }

    [Fact]
    public void Should_count_a_key_declared_twice_as_its_own_whatever_the_schema()
    {
        // Arrange — the file reads as JSON whatever schema it declares, and keeps its last text.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """{ "$localization": "SchemaVersion: 2.0.0; Culture: he;", "Today": "ראשון", "Today": "אחרון" }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.False(Assert.Single(diagnostics, diagnostic => diagnostic.Code == LintingCodes.DuplicateKey).IsUnrecognized);
    }

    [Fact]
    public void Should_count_what_a_rule_finds_in_a_file_of_another_schema_minor_as_its_own()
    {
        // Arrange — the runtime loads a file of another minor.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithMarker("SchemaVersion: 1.9.0; Culture: en;"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document, "he");

        // Assert
        Assert.False(Assert.Single(diagnostics, diagnostic => diagnostic.Code == LintingCodes.CultureMismatch).IsUnrecognized);
    }
}
