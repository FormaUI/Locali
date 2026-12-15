namespace Forma.Locali.Tests.Configuration;

using System.Text;

using Forma.Locali.Configuration;

public sealed class LinterConfigFileTests
{
    [Fact]
    public void Should_read_the_hints_entrys_members()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""
            {
              "hints": {
                "localeMembers": [
                  { "assembly": "Forma.Blazor", "type": "Forma.Blazor.Components.FormaComponentBase", "member": "L", "typeMember": "LocaleSourceType" }
                ]
              }
            }
            """);

        // Assert
        var member = Assert.Single(document.LocaleMembers);
        Assert.Multiple(
            () => Assert.Equal(("Forma.Blazor", "Forma.Blazor.Components.FormaComponentBase", "L", "LocaleSourceType"), (member.Assembly, member.Type, member.Member, member.TypeMember)),
            () => Assert.Empty(document.MalformedValues));
    }

    [Fact]
    public void Should_flag_a_list_of_packages_as_an_entry_the_hints_entry_does_not_define()
    {
        // Arrange — a package's hints travel with it, so no configuration names packages to read them from.
        var document = LinterConfigFileTestFactory.Read("""{ "hints": { "packages": ["FormaUI.NET-Blazor"] } }""");

        // Assert
        Assert.StartsWith("'packages' is not an entry 'hints' defines", Assert.Single(document.MalformedValues).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_read_the_hints_entrys_key_hints()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""
            {
              "hints": {
                "localeKeys": [
                  { "assembly": "Contoso.Widgets", "type": "Contoso.Widgets.Component", "method": "T", "parameter": "key", "locale": "L" },
                  { "assembly": "Contoso.Widgets", "type": "Contoso.Widgets.Labels", "method": "Text", "parameter": "key", "typeParameter": "TSource" }
                ]
              }
            }
            """);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(
                [("T", "key", "L", null), ("Text", "key", null, "TSource")],
                document.LocaleKeys.Select(key => (key.Method, key.Parameter, key.Locale, key.TypeParameter))),
            () => Assert.Empty(document.MalformedValues));
    }

    [Fact]
    public void Should_flag_a_key_hint_naming_both_a_locale_and_a_type_parameter()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""
            { "hints": { "localeKeys": [{ "assembly": "Contoso", "type": "Contoso.Labels", "method": "Text", "parameter": "key", "locale": "L", "typeParameter": "TSource" }] } }
            """);

        // Assert
        Assert.Multiple(
            () => Assert.Empty(document.LocaleKeys),
            () => Assert.StartsWith("a method names both its 'locale' and its 'typeParameter'", Assert.Single(document.MalformedValues).Reason, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_flag_a_key_hint_naming_where_its_locale_comes_from_nowhere()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "hints": { "localeKeys": [{ "assembly": "Contoso", "type": "Contoso.Labels", "method": "Text", "parameter": "key" }] } }""");

        // Assert
        Assert.StartsWith("a method names neither its 'locale' nor its 'typeParameter'", Assert.Single(document.MalformedValues).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_flag_a_member_hint_naming_no_type_member()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "hints": { "localeMembers": [{ "assembly": "Contoso", "type": "Contoso.Component", "member": "L" }] } }""");

        // Assert
        Assert.Multiple(
            () => Assert.Empty(document.LocaleMembers),
            () => Assert.Equal("a member names no 'typeMember', so it relates nothing.", Assert.Single(document.MalformedValues).Reason));
    }

    [Fact]
    public void Should_flag_an_entry_the_hints_entry_does_not_define()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "hints": { "members": [] } }""");

        // Assert
        Assert.StartsWith("'members' is not an entry 'hints' defines", Assert.Single(document.MalformedValues).Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_read_a_globs_codes_with_their_offsets()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "ignoreDiagnostics": { "**/LocalizationPage.razor": ["LOC0207", "LOC0113"] } }""");

        // Assert
        var entry = Assert.Single(document.IgnoreDiagnostics);

        Assert.Multiple(
            () => Assert.Equal("**/LocalizationPage.razor", entry.Glob),
            () => Assert.Equal(["LOC0207", "LOC0113"], entry.Entries.Select(diagnostic => diagnostic.Id)));
    }

    [Fact]
    public void Should_read_the_exclude_files_globs()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "excludeFiles": ["*/Fixtures/*"] }""");

        // Assert
        Assert.Equal(["*/Fixtures/*"], document.ExcludeFiles);
    }

    [Fact]
    public void Should_read_each_locale_sources_line_in_order_with_its_sources_combined()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "localeSources": { "**": ["pack", "host"], "src/Forma.AddOns/*": ["embedded"] } }""");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(["**", "src/Forma.AddOns/*"], document.LocaleSources.Select(entry => entry.Glob)),
            () => Assert.Equal([LocaleSources.Pack | LocaleSources.Host, LocaleSources.Embedded], document.LocaleSources.Select(entry => entry.Allowed)),
            () => Assert.Empty(document.MalformedValues));
    }

    [Fact]
    public void Should_read_the_entries_written_after_locale_sources()
    {
        // Arrange — the object is read through to its end, so the entry after it is not lost.
        var document = LinterConfigFileTestFactory.Read("""{ "localeSources": { "**": ["pack"] }, "excludeFiles": ["*/Fixtures/*"] }""");

        // Assert
        Assert.Multiple(
            () => Assert.Single(document.LocaleSources),
            () => Assert.Single(document.ExcludeFiles),
            () => Assert.Empty(document.MalformedValues));
    }

    [Fact]
    public void Should_read_no_locale_sources_lines_when_the_file_names_none()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "excludeFiles": [] }""");

        // Assert
        Assert.Empty(document.LocaleSources);
    }

    [Fact]
    public void Should_flag_a_locale_source_the_linter_does_not_define()
    {
        // Arrange — the known sources still count, so the list is read to its end.
        var document = LinterConfigFileTestFactory.Read("""{ "localeSources": { "**": ["embedded", "package"] } }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Multiple(
            () => Assert.Contains("'package'", malformedValue.Reason, StringComparison.Ordinal),
            () => Assert.Equal(LocaleSources.Embedded, Assert.Single(document.LocaleSources).Allowed));
    }

    [Fact]
    public void Should_flag_locale_sources_that_are_not_an_object()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "localeSources": ["pack"] }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Multiple(
            () => Assert.Contains("'localeSources'", malformedValue.Reason, StringComparison.Ordinal),
            () => Assert.Empty(document.LocaleSources));
    }

    [Fact]
    public void Should_flag_a_locale_sources_line_whose_sources_are_not_a_list()
    {
        // Arrange — the line after the bad one is still read.
        var document = LinterConfigFileTestFactory.Read("""{ "localeSources": { "src/**": "pack", "**": ["host"] } }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Multiple(
            () => Assert.Contains("'src/**'", malformedValue.Reason, StringComparison.Ordinal),
            () => Assert.Equal(["**"], document.LocaleSources.Select(entry => entry.Glob)));
    }

    [Fact]
    public void Should_read_each_formats_line_with_the_format_it_chooses_for_each_extension()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "formats": { "**": { ".json": "Vendor.CustomJson" }, "src/App/*": { ".yaml": "Vendor.Yaml, Vendor.Yaml.Core", ".json": "Vendor.Json" } } }""");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(["**", "src/App/*", "src/App/*"], document.Formats.Select(entry => entry.Glob)),
            () => Assert.Equal([".json", ".yaml", ".json"], document.Formats.Select(entry => entry.Extension)),
            () => Assert.Equal(["Vendor.CustomJson", "Vendor.Yaml, Vendor.Yaml.Core", "Vendor.Json"], document.Formats.Select(entry => entry.Name)),
            () => Assert.Empty(document.MalformedValues));
    }

    [Fact]
    public void Should_flag_formats_that_are_not_an_object()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "formats": [".json"] }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Multiple(
            () => Assert.Contains("'formats'", malformedValue.Reason, StringComparison.Ordinal),
            () => Assert.Empty(document.Formats));
    }

    [Fact]
    public void Should_flag_a_formats_line_that_is_not_an_object()
    {
        // Arrange — the line after the bad one is still read.
        var document = LinterConfigFileTestFactory.Read("""{ "formats": { "src/**": "Vendor.Json", "**": { ".json": "Vendor.Json" } } }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Multiple(
            () => Assert.Contains("'src/**'", malformedValue.Reason, StringComparison.Ordinal),
            () => Assert.Equal(["**"], document.Formats.Select(entry => entry.Glob)));
    }

    [Fact]
    public void Should_flag_an_empty_formats_glob()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "formats": { "": { ".json": "Vendor.Json" } } }""");

        // Assert
        Assert.Multiple(
            () => Assert.Single(document.MalformedValues),
            () => Assert.Empty(document.Formats));
    }

    [Theory]
    [InlineData("json")]
    [InlineData(".")]
    [InlineData("*.json")]
    [InlineData(".locales/he.json")]
    public void Should_flag_a_formats_extension_that_ends_no_files_name(string extension)
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read($$"""{ "formats": { "**": { "{{extension}}": "Vendor.Json", ".yaml": "Vendor.Yaml" } } }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Multiple(
            () => Assert.Contains($"'{extension}'", malformedValue.Reason, StringComparison.Ordinal),
            () => Assert.Equal([".yaml"], document.Formats.Select(entry => entry.Extension)));
    }

    [Theory]
    [InlineData("5")]
    [InlineData("\"\"")]
    [InlineData("[\"Vendor.Json\"]")]
    public void Should_flag_a_format_that_names_no_type(string name)
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read($$"""{ "formats": { "**": { ".json": {{name}} } } }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Multiple(
            () => Assert.Contains("'.json'", malformedValue.Reason, StringComparison.Ordinal),
            () => Assert.Empty(document.Formats));
    }

    [Fact]
    public void Should_read_more_than_one_glob_under_ignore_diagnostics()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read(
            """{ "ignoreDiagnostics": { "One.he.json": ["LOC0113"], "Two.he.json": ["LOC0207"] } }""");

        // Assert
        Assert.Equal(["One.he.json", "Two.he.json"], document.IgnoreDiagnostics.Select(entry => entry.Glob));
    }

    [Fact]
    public void Should_skip_a_comment_in_the_file()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read(
            """
            {
              // ignore the showcase page's missing entry on purpose
              "ignoreDiagnostics": { "Widget.he.json": ["LOC0113"] }
            }
            """);

        // Assert
        Assert.Single(document.IgnoreDiagnostics);
    }

    [Fact]
    public void Should_allow_a_trailing_comma()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "excludeFiles": ["*/Fixtures/*"], }""");

        // Assert
        Assert.Single(document.ExcludeFiles);
    }

    [Fact]
    public void Should_report_a_top_level_that_is_not_an_object()
    {
        // Act
        var read = LinterConfigFile.TryRead(".locali.json", Encoding.UTF8.GetBytes("[]"), out var document, out var error);

        // Assert
        Assert.Multiple(
            () => Assert.False(read),
            () => Assert.Null(document),
            () => Assert.NotNull(error));
    }

    [Fact]
    public void Should_report_text_that_is_not_readable_json()
    {
        // Act
        var read = LinterConfigFile.TryRead(".locali.json", Encoding.UTF8.GetBytes("{ not json"), out var document, out var error);

        // Assert
        Assert.Multiple(
            () => Assert.False(read),
            () => Assert.Null(document),
            () => Assert.NotNull(error));
    }

    [Fact]
    public void Should_flag_an_unknown_top_level_entry()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "included": [] }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Contains("'included'", malformedValue.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_flag_an_ignore_diagnostics_entry_that_is_not_an_object()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "ignoreDiagnostics": ["LOC0113"] }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Contains("'ignoreDiagnostics'", malformedValue.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_flag_an_exclude_files_entry_that_is_not_an_array()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "excludeFiles": "*/Fixtures/*" }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Contains("'excludeFiles'", malformedValue.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_flag_a_glob_whose_rules_are_not_a_list()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "ignoreDiagnostics": { "Widget.he.json": "LOC0113" } }""");

        // Assert
        Assert.Empty(document.IgnoreDiagnostics);
        var malformedValue = Assert.Single(document.MalformedValues);
        Assert.Contains("'Widget.he.json'", malformedValue.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_flag_a_rule_identifier_that_is_not_text()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "ignoreDiagnostics": { "Widget.he.json": ["LOC0113", 5] } }""");

        // Assert
        var entry = Assert.Single(document.IgnoreDiagnostics);
        Assert.Equal(["LOC0113"], entry.Entries.Select(diagnostic => diagnostic.Id));
        Assert.Single(document.MalformedValues);
    }

    [Fact]
    public void Should_flag_a_glob_that_is_not_text()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "excludeFiles": ["*/Fixtures/*", 5] }""");

        // Assert
        Assert.Equal(["*/Fixtures/*"], document.ExcludeFiles);
        Assert.Single(document.MalformedValues);
    }

    [Fact]
    public void Should_flag_an_empty_exclude_files_glob()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "excludeFiles": ["", "*/Fixtures/*"] }""");

        // Assert
        Assert.Equal(["*/Fixtures/*"], document.ExcludeFiles);
        Assert.Single(document.MalformedValues);
    }

    [Fact]
    public void Should_flag_an_empty_ignore_diagnostics_glob()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "ignoreDiagnostics": { "": ["LOC0113"], "Widget.he.json": ["LOC0113"] } }""");

        // Assert
        Assert.Equal(["Widget.he.json"], document.IgnoreDiagnostics.Select(entry => entry.Glob));
        Assert.Single(document.MalformedValues);
    }

    [Fact]
    public void Should_flag_an_empty_locale_sources_glob()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "localeSources": { "": ["pack"], "**": ["host"] } }""");

        // Assert
        Assert.Equal(["**"], document.LocaleSources.Select(entry => entry.Glob));
        Assert.Single(document.MalformedValues);
    }

    [Fact]
    public void Should_recover_after_a_malformed_entry_to_read_what_follows()
    {
        // Arrange — a stray key in the middle should not stop the ignore entry after it from being read.
        var document = LinterConfigFileTestFactory.Read(
            """{ "stray": 1, "ignoreDiagnostics": { "Widget.he.json": ["LOC0113"] } }""");

        // Assert
        Assert.Multiple(
            () => Assert.Single(document.MalformedValues),
            () => Assert.Equal(["Widget.he.json"], document.IgnoreDiagnostics.Select(entry => entry.Glob)));
    }

    [Fact]
    public void Should_name_every_entry_the_file_defines_when_one_is_unknown()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read("""{ "layout": [] }""");

        // Assert
        var malformedValue = Assert.Single(document.MalformedValues);

        Assert.All(
            ["'ignoreDiagnostics'", "'excludeFiles'"],
            key => Assert.Contains(key, malformedValue.Reason, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_locate_a_diagnostic_at_the_offset_given()
    {
        // Arrange
        var document = LinterConfigFileTestFactory.Read(
            """
            {
              "ignoreDiagnostics": { "Widget.he.json": ["LOC0113"] }
            }
            """);

        var entry = Assert.Single(document.IgnoreDiagnostics);

        // Act
        var diagnostic = document.Diagnose(entry.Offset, LintingCodes.StaleConfigurationEntry, "test");

        // Assert
        Assert.Equal(2, diagnostic.Line);
    }
}
