namespace Forma.Locali.Tests.Documents;

using System.Text;

using Forma.Locali.Documents;

public sealed class JsonLocaleFormatTests
{
    [Fact]
    public void Should_read_the_entries_inside_a_section_with_its_name()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(LocalizationFileFakeData.WithSections(("Widget", "Today", "היום"), ("Bars.Toolbar", "Bold", "מודגש")));

        // Act
        var read = LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out _);

        // Assert
        Assert.True(read);
        Assert.Equal(
            [("", "$localization"), ("Widget", "Today"), ("Bars.Toolbar", "Bold")],
            document!.Entries.Select(entry => (entry.Section, entry.Name)));
    }

    [Fact]
    public void Should_name_a_nested_section_by_the_keys_above_it()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Bars": { "Toolbar": { "Bold": "מודגש" } } }""");

        // Act
        LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out _);

        // Assert
        var entry = Assert.Single(document!.Entries, entry => !entry.IsTopLevel);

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
        LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out _);

        // Assert
        Assert.Equal(
            [("", "Bars"), ("Bars", "Toolbar"), ("", "Empty")],
            document!.Sections.Select(section => (section.Section, section.Name)));
    }

    [Fact]
    public void Should_number_an_entry_by_the_top_level_property_it_sits_under()
    {
        // Arrange — the section is the file's second property, however many entries it holds.
        var content = Encoding.UTF8.GetBytes(LocalizationFileFakeData.WithSections(("Widget", "Today", "היום"), ("Gallery", "Bold", "מודגש")));

        // Act
        LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out _);

        // Assert
        Assert.Equal([0, 1, 2], document!.Entries.Select(entry => entry.PropertyIndex));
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
        var read = LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out _);

        // Assert
        Assert.True(read);
        Assert.Equal(["$localization", "Today"], document!.Entries.Select(entry => entry.Name));
    }

    [Fact]
    public void Should_allow_a_trailing_comma()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Today": "היום", }""");

        // Act
        var read = LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out _);

        // Assert
        Assert.True(read);
        Assert.Equal(["$localization", "Today"], document!.Entries.Select(entry => entry.Name));
    }

    [Theory]
    [InlineData("""{ "Extra": "x" }""")]
    [InlineData("""]""")]
    [InlineData("""text""")]
    public void Should_refuse_a_file_writing_something_after_its_object(string after)
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes($$"""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Today": "היום" } {{after}}""");

        // Act
        var read = LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out var error);

        // Assert
        Assert.Multiple(
            () => Assert.False(read),
            () => Assert.Null(document),
            () => Assert.NotNull(error));
    }

    [Fact]
    public void Should_allow_a_comment_after_the_files_object()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Today": "היום" } // the end""");

        // Act
        var read = LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out _, out _);

        // Assert
        Assert.True(read);
    }

    [Fact]
    public void Should_keep_the_marker_at_the_top_level()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(LocalizationFileFakeData.Valid);

        // Act
        LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out _);

        // Assert
        Assert.True(document!.Entries[0].IsTopLevel);
    }

    [Fact]
    public void Should_read_the_strings_of_an_array_value()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("""{ "$localization": "SchemaVersion: 1.0.0; Culture: he;", "Widget": { "list": ["first", "second"], "mixed": ["first", 1], "next": "x" } }""");

        // Act
        LocaleFormatTestFactory.Json.TryRead("Scratch.he.json", content, out var document, out _);

        // Assert
        var entries = document!.Entries.Where(entry => entry.Section == "Widget").ToList();

        Assert.Multiple(
            () => Assert.Equal(["first", "second"], entries[0].Items),
            () => Assert.False(entries[0].IsText),
            () => Assert.Null(entries[1].Items),
            () => Assert.Equal(("next", "x"), (entries[2].Name, entries[2].Value)));
    }

    [Fact]
    public void Should_take_the_runtimes_reader_for_json_files()
    {
        // Arrange
        var runtimeFormat = new StubLocaleFormat(".JSON");

        // Act
        var format = new JsonLocaleFormat(runtimeFormat);

        // Assert
        Assert.Same(runtimeFormat, format.RuntimeFormat);
    }

    [Fact]
    public void Should_refuse_the_runtimes_reader_for_another_format()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new JsonLocaleFormat(new StubLocaleFormat(".yaml")));
    }
}
