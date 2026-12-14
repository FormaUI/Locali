namespace Forma.Locali.Tests.Documents;

using System.Text;

using Forma.Framework.Localization.Files;
using Forma.Framework.Localization.Json;
using Forma.Locali.Documents;

public sealed class LocaleFormatTests
{
    [Fact]
    public void Should_read_the_entries_inside_a_section_with_its_name()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(LocalizationFileFakeData.WithSections(("Widget", "Today", "היום"), ("Bars.Toolbar", "Bold", "מודגש")));

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        Assert.Equal(
            [("", "$localization"), ("Widget", "Today"), ("Bars.Toolbar", "Bold")],
            document.Entries.Select(entry => (entry.Section, entry.Name)));
    }

    [Fact]
    public void Should_name_a_nested_section_by_the_keys_above_it()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Bars": { "Toolbar": { "Bold": "מודגש" } } }""");

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        var entry = Assert.Single(document.Entries, entry => !entry.IsTopLevel);

        Assert.Multiple(
            () => Assert.Equal("Bars.Toolbar", entry.Section),
            () => Assert.Equal("Bold", entry.Name),
            () => Assert.Equal("מודגש", entry.Value));
    }

    [Fact]
    public void Should_keep_every_section_with_the_sections_above_it()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Bars": { "Toolbar": { "Bold": "מודגש" } }, "Empty": {} }""");

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        Assert.Equal(
            [("", "Bars"), ("Bars", "Toolbar"), ("", "Empty")],
            document.Sections.Select(section => (section.Section, section.Name)));
    }

    [Fact]
    public void Should_number_an_entry_by_the_top_level_property_it_sits_under()
    {
        // Arrange — the section is the file's second property, however many entries it holds.
        var content = Encoding.UTF8.GetBytes(LocalizationFileFakeData.WithSections(("Widget", "Today", "היום"), ("Gallery", "Bold", "מודגש")));

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        Assert.Equal([0, 1, 2], document.Entries.Select(entry => entry.PropertyIndex));
    }

    [Fact]
    public void Should_place_an_entry_by_the_line_and_the_column_an_editor_shows()
    {
        // Arrange — the column counts the Hebrew name's characters rather than its bytes.
        var content = Encoding.UTF8.GetBytes(
            """
            {
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "שלום": "היום"
            }
            """);

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        var entry = document.Entries[1];

        Assert.Multiple(
            () => Assert.Equal(new LocaleFilePosition(3, 3), entry.NamePosition),
            () => Assert.Equal(new LocaleFilePosition(3, 11), entry.ValuePosition));
    }

    [Fact]
    public void Should_skip_a_comment_in_the_file()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(
            """
            {
              // metadata comes first
              "$localization": "SchemaVersion: 1.0.0; Culture: he;",
              "Today": "היום"
            }
            """);

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LocaleFileAcceptance.Accepted, document.Inspection.Acceptance),
            () => Assert.Equal(["$localization", "Today"], document.Entries.Select(entry => entry.Name)));
    }

    [Fact]
    public void Should_allow_a_trailing_comma()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Today": "היום", }""");

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LocaleFileAcceptance.Accepted, document.Inspection.Acceptance),
            () => Assert.Equal(["$localization", "Today"], document.Entries.Select(entry => entry.Name)));
    }

    [Theory]
    [InlineData("""{ "Extra": "x" }""")]
    [InlineData("""]""")]
    [InlineData("""text""")]
    public void Should_hold_a_file_writing_something_after_its_object_refused(string after)
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes($$"""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Today": "היום" } {{after}}""");

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        Assert.Equal(LocaleFileAcceptance.Refused, document.Inspection.Acceptance);
    }

    [Fact]
    public void Should_allow_a_comment_after_the_files_object()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Today": "היום" } // the end""");

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        Assert.Equal(LocaleFileAcceptance.Accepted, document.Inspection.Acceptance);
    }

    [Fact]
    public void Should_keep_the_marker_at_the_top_level()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(LocalizationFileFakeData.Valid);

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        Assert.True(document.Entries[0].IsTopLevel);
    }

    [Fact]
    public void Should_give_an_array_value_no_text()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Widget": { "list": ["first", "second"], "next": "x" } }""");

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.he.json", content, "he");

        // Assert
        var entries = document.Entries.Where(entry => entry.Section == "Widget").ToList();

        Assert.Multiple(
            () => Assert.Equal((LocaleFileValueKind.Other, false, null), (entries[0].Kind, entries[0].IsText, entries[0].Value)),
            () => Assert.Equal(("next", "x"), (entries[1].Name, entries[1].Value)));
    }

    [Fact]
    public void Should_inspect_a_file_under_the_culture_given()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(LocalizationFileFakeData.Valid);

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.es.json", content, "es");

        // Assert
        Assert.Multiple(
            () => Assert.Equal("es", document.Culture),
            () => Assert.Equal(LocaleFileAcceptance.Refused, document.Inspection.Acceptance));
    }

    [Fact]
    public void Should_leave_the_culture_unchecked_where_none_is_given()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(LocalizationFileFakeData.Valid);

        // Act
        var document = LocaleFormatTestFactory.Json.Inspect("Scratch.json", content, null);

        // Assert
        Assert.Equal(LocaleFileAcceptance.CultureUnchecked, document.Inspection.Acceptance);
    }

    [Fact]
    public void Should_take_the_runtimes_format()
    {
        // Arrange
        var runtimeFormat = new JsonLocaleFileFormat();

        // Act
        var format = new LocaleFormat(runtimeFormat);

        // Assert
        Assert.Same(runtimeFormat, format.RuntimeFormat);
    }

    [Fact]
    public void Should_refuse_a_runtime_format_that_does_not_inspect_its_files()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new LocaleFormat(new StubLocaleFormat(".json")));
    }
}
