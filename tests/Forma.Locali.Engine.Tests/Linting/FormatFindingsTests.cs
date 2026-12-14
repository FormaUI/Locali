namespace Forma.Locali.Tests.Linting;

using Forma.Framework.Localization.Files;

public sealed class FormatFindingsTests
{
    [Theory]
    [InlineData("\"text\"")]
    [InlineData("null")]
    [InlineData("[\"Save\"]")]
    [InlineData("1")]
    public void Should_report_a_shared_entry_that_is_not_an_object(string value)
    {
        // Arrange
        var content = $$"""
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$shared": {{value}}
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.MalformedShared], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_shared_entry_inside_a_section_that_is_not_an_object()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Widget": { "$shared": "text", "Today": "היום" }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.MalformedShared], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_section_nested_inside_a_shared_section()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$shared": { "Save": "שמור", "Sub": { "Close": "סגור" } }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.MalformedShared, diagnostic.Code),
            () => Assert.Contains("nests 'Sub'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_report_an_empty_section_nested_inside_a_shared_section()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$shared": { "Toolbar": {} }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.MalformedShared], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_shared_section_nested_inside_another()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$shared": { "$shared": { "Open": "פתח" } }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Multiple(
            () => Assert.Equal([LintingCodes.MalformedShared], diagnostics.Codes()),
            () => Assert.Contains("nests '$shared'", diagnostics[0].Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_report_an_empty_shared_section_nested_inside_another()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "$shared": { "$shared": {} } }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.MalformedShared], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_each_section_a_shared_section_nests_at_its_own_name()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$shared": {
                "Toolbar": { "Bold": "מודגש" },
                "Save": "שמור",
                "Menu": {}
              }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal(
            [
                (LintingCodes.MalformedShared, 4, 5, "'$shared' nests 'Toolbar', so the file does not load; a shared section holds entries alone."),
                (LintingCodes.MalformedShared, 6, 5, "'$shared' nests 'Menu', so the file does not load; a shared section holds entries alone."),
            ],
            diagnostics.Select(static diagnostic => (diagnostic.Code, diagnostic.Line, diagnostic.Column, diagnostic.Message)));
    }

    [Fact]
    public void Should_report_a_nested_section_once_however_many_entries_it_holds()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$shared": { "Sub": { "Close": "סגור", "Open": "פתח", "Deeper": { "Save": "שמור" } } }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.MalformedShared], diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_a_shared_section_holding_entries_alone_alone()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithReservedOrder("$localization", "$shared", "Widget"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_shared_section_inside_a_section_alone()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Widget": { "$shared": { "Save": "שמור" }, "Today": "היום" }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("$import")]
    [InlineData("$shraed")]
    [InlineData("$x")]
    public void Should_report_a_key_shaped_like_a_reserved_entry(string key)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(key, "משהו"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.ReservedShapedKey], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_key_shaped_like_a_reserved_entry_as_one_another_version_may_define()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry("$fallback", "en"));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.True(diagnostic.IsUnrecognized);
    }

    [Theory]
    [InlineData("$")]
    [InlineData("$ per month")]
    [InlineData("$5 off")]
    [InlineData("$0.00")]
    [InlineData("$USD")]
    [InlineData("$camelCase")]
    [InlineData("$_private")]
    [InlineData("$tools.x")]
    [InlineData("$import something")]
    [InlineData("$price/month")]
    [InlineData("Costs $5")]
    public void Should_leave_a_key_that_is_not_one_lowercase_word_alone(string key)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(key, "משהו"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("$$price")]
    [InlineData("$$import")]
    public void Should_leave_an_escaped_key_alone(string key)
    {
        // Arrange — a doubled sign keeps the rest as text.
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithLocalizationEntry(key, "משהו"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_a_section_shaped_like_a_reserved_entry()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithSection("$shraed", "Save", "שמור"));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.ReservedShapedKey, diagnostic.Code),
            () => Assert.StartsWith("Section '$shraed'", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_report_an_empty_section_shaped_like_a_reserved_entry()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$foo": {}
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.ReservedShapedKey], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_section_once_however_many_entries_it_holds()
    {
        // Arrange
        var content = """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "$shraed": { "Save": "שמור", "Cancel": "בטל", "Nested": { "Close": "סגור" } }
            }
            """;
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, content);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.ReservedShapedKey], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_shaped_key_inside_a_section()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithSection("Widget", "$import", "ייבוא"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.ReservedShapedKey], diagnostics.Codes());
    }

    [Fact]
    public void Should_leave_the_reserved_entries_the_runtime_defines_alone()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            LocalizationFileFakeData.WithReservedOrder("$localization", "$shared", "Widget"));

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.DoesNotContain(LintingCodes.ReservedShapedKey, diagnostics.Codes());
    }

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
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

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
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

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
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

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
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_a_shared_entry_given_a_value_that_is_not_an_object_to_its_own_rule()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, """{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "$shared": 1 }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.MalformedShared], diagnostics.Codes());
    }

    [Theory]
    [InlineData("1")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "Culture": "he" }""")]
    public void Should_report_a_marker_given_a_value_that_is_not_text_as_malformed_metadata_alone(string value)
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, $$"""{ "$localization": {{value}}, "Save": "שמור" }""");

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Multiple(
            () => Assert.Equal((LintingCodes.MalformedMetadata, 1, 20), (diagnostic.Code, diagnostic.Line, diagnostic.Column)),
            () => Assert.Equal("'$localization' is given a value that is not text, so the file cannot be read as a localization file.", diagnostic.Message));
    }

    [Fact]
    public void Should_report_a_key_shaped_like_a_reserved_entry_given_a_value_that_is_not_text_for_both()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, """{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "$foo": 1 }""");

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.ReservedShapedKey, LintingCodes.InvalidEntryValue], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_value_the_file_writes_after_its_object_where_it_is_written()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;"
            }
            { "Extra": "x" }
            """);

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Equal((LintingCodes.InvalidJson, 4, 1), (diagnostic.Code, diagnostic.Line, diagnostic.Column));
    }

    [Fact]
    public void Should_report_json_that_does_not_read_on_the_line_parsing_stops()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Today": not json
            }
            """);

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Equal((LintingCodes.InvalidJson, 3), (diagnostic.Code, diagnostic.Line));
    }

    [Fact]
    public void Should_report_what_the_format_found_before_parsing_stopped()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(
            LocalizationFileFakeData.HebrewName,
            """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Count": 5,
              "Today": not json
            """);

        // Act
        var diagnostics = SchemaLinterTestFactory.Create().Lint(document);

        // Assert
        Assert.Equal([LintingCodes.InvalidJson, LintingCodes.InvalidEntryValue], diagnostics.Codes());
    }

    [Fact]
    public void Should_report_a_schema_version_that_is_not_three_numbers_as_an_error_the_runtime_refuses_whatever_its_version()
    {
        // Arrange
        var document = LocalizationDocumentTestFactory.Read(LocalizationFileFakeData.HebrewName, LocalizationFileFakeData.WithMarker("SchemaVersion: 1.0; Culture: he;"));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Equal((LintingCodes.SchemaVersionMismatch, LintingSeverity.Error, false), (diagnostic.Code, diagnostic.Severity, diagnostic.IsUnrecognized));
    }

    [Fact]
    public void Should_report_a_finding_no_rule_names_that_refuses_the_file_as_the_runtime_refusing_it()
    {
        // Arrange
        var document = WithFinding(new LocaleFileFinding("Yaml.TabIndent", LocaleFileFindingKind.Structure, RefusesFile: true, "'Colocated.he.yaml' indents with a tab.", Span(2, 3)));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Multiple(
            () => Assert.Equal((LintingCodes.UnknownFormatFinding, LintingSeverity.Error, 2, 3), (diagnostic.Code, diagnostic.Severity, diagnostic.Line, diagnostic.Column)),
            () => Assert.Equal("The runtime refuses the file: 'Colocated.he.yaml' indents with a tab.", diagnostic.Message));
    }

    [Fact]
    public void Should_report_a_finding_no_rule_names_that_the_runtime_reads_past_as_a_warning()
    {
        // Arrange
        var document = WithFinding(new LocaleFileFinding("Yaml.Anchor", LocaleFileFindingKind.Structure, RefusesFile: false, "'Colocated.he.yaml' writes an anchor the read expands.", Span(2, 3)));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Equal((LintingCodes.UnknownFormatFinding, LintingSeverity.Warning), (diagnostic.Code, diagnostic.Severity));
    }

    [Theory]
    [InlineData(LocaleFileFindingKind.Unrecognized, true)]
    [InlineData(LocaleFileFindingKind.Unsupported, true)]
    [InlineData(LocaleFileFindingKind.Invalid, false)]
    public void Should_hold_a_finding_no_rule_names_unrecognized_where_it_is_of_what_the_runtime_does_not_define(LocaleFileFindingKind kind, bool isUnrecognized)
    {
        // Arrange
        var document = WithFinding(new LocaleFileFinding("Yaml.Directive", kind, RefusesFile: true, "'Colocated.he.yaml' writes a directive.", Span(1, 1)));

        // Act
        var diagnostic = Assert.Single(SchemaLinterTestFactory.Create().Lint(document));

        // Assert
        Assert.Equal(isUnrecognized, diagnostic.IsUnrecognized);
    }

    private static LocalizationDocument WithFinding(LocaleFileFinding finding)
        => new(
            "Colocated.he.yaml",
            "he",
            new LocaleFileInspection([], [finding], IsComplete: true, finding.RefusesFile ? LocaleFileAcceptance.Refused : LocaleFileAcceptance.Accepted, File: null));

    private static LocaleFileSpan Span(int line, int column)
        => new(new LocaleFilePosition(line, column), new LocaleFilePosition(line, column + 1));
}
