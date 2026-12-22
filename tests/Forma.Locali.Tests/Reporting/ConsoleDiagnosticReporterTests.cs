namespace Forma.Locali.Tests.Reporting;

public sealed class ConsoleDiagnosticReporterTests
{
    private const string Core = LocalizationRuntime.PackageId;

    private const string Json = "formaui-net.Framework.Localization.Json";

    [Fact]
    public async Task Should_write_a_clean_summary_when_nothing_was_found()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);

        // Act
        await reporter.ReportAsync(new LintingResult([], 3, [], 0), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("Linted 3 file(s); no diagnostics.", writer.ToString().Trim());
    }

    [Fact]
    public async Task Should_write_every_diagnostic_before_the_summary()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var diagnostic = new LintingDiagnostic("File.he.json", 2, 5, LintingSeverity.Error, LintingCodes.MissingMarker, "no marker");

        // Act
        await reporter.ReportAsync(new LintingResult([diagnostic], 1, [], 0), TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal([diagnostic.ToString(), "Linted 1 file(s); 1 diagnostic(s)."], lines);
    }

    [Fact]
    public async Task Should_write_each_obsolete_notice_after_the_diagnostics_without_counting_it_as_one()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var diagnostic = new LintingDiagnostic("File.he.json", 2, 5, LintingSeverity.Error, LintingCodes.MissingMarker, "no marker");
        var notice = new ObsoleteNotice(".locali.json", 1, 46, "'LOC0117' is retired.");

        // Act
        await reporter.ReportAsync(new LintingResult([diagnostic], 1, [], 0) { Obsolete = [notice] }, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal([diagnostic.ToString(), ".locali.json(1,46): obsolete: 'LOC0117' is retired.", "Linted 1 file(s); 1 diagnostic(s)."], lines);
    }

    [Fact]
    public async Task Should_count_the_lookups_that_went_unchecked_after_the_summary()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var coverage = LookupCoverage.None with { Lookups = 10, FullyChecked = 7, Unchecked = 3 };

        // Act
        await reporter.ReportAsync(new LintingResult([], 2, [], 0) { Coverage = coverage }, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(["Linted 2 file(s); no diagnostics.", "3 of 10 lookup(s) went unchecked; pass --verbose or --report to list each and why."], lines);
    }

    [Fact]
    public async Task Should_count_the_referenced_projects_read_other_than_through_their_reference_assembly_after_the_summary()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var result = new LintingResult([], 2, [], 0)
        {
            ReferencesReadFromBuiltAssembly = ["Alpha.csproj", "Beta.csproj"],
            ReferencesCompiledFromSource = ["Gamma.csproj"],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 2 file(s); no diagnostics.",
                "2 referenced project(s) were read from the assembly their build wrote, their reference assembly missing; pass --verbose or --report to list each.",
                "1 referenced project(s) were compiled from source, no assembly of their build on disk; pass --verbose or --report to list each.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_count_the_projects_whose_code_went_unread_after_the_summary()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var result = new LintingResult([], 2, [], 0) { ProjectsWithUnreadCode = ["Pricing.fsproj", "Rates.fsproj"] };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 2 file(s); no diagnostics.",
                "The code of 2 project(s) went unread, so none of their lookups was found or checked; pass --verbose or --report to list each.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_count_the_projects_whose_loading_build_reported_an_error_after_the_summary()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var result = new LintingResult([], 2, [], 0) { LoadingBuildErrors = [new LoadingBuildError("App.csproj", "The reference couldn't be resolved.")] };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 2 file(s); no diagnostics.",
                "The build loading 1 project(s) reported an error or left out a reference, so the run read each only as far as its build got; pass --verbose or --report to list each and why.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_list_each_project_whose_loading_build_reported_an_error_with_the_error_when_verbose()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer, verbose: true);
        var result = new LintingResult([], 2, [], 0) { LoadingBuildErrors = [new LoadingBuildError("App.csproj", "The reference couldn't be resolved.")] };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        Assert.Contains("App.csproj: the build loading it reported 'The reference couldn't be resolved.', so the run read it only as far as its build got.", writer.ToString().Split(Environment.NewLine));
    }

    [Fact]
    public async Task Should_count_the_projects_whose_runtime_Locali_cannot_verify_after_the_summary()
    {
        // Arrange — a package Locali reads the version of is held to the one it targets, so only the others are counted.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var result = new LintingResult([], 2, [], 0)
        {
            RuntimeCompatibility =
            [
                RuntimeCompatibilityTestFactory.Of("Alpha.csproj", LocalizationRuntimeSource.Package, LocalizationRuntime.Version),
                RuntimeCompatibilityTestFactory.Of("Beta.csproj", LocalizationRuntimeSource.Project, LocalizationRuntime.Version),
                RuntimeCompatibilityTestFactory.Of("Gamma.csproj", LocalizationRuntimeSource.Assembly, LocalizationRuntime.Version),
            ],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 2 file(s); no diagnostics.",
                $"2 project(s) compile against a build of Forma's localization runtime Locali cannot hold to the release it targets, Forma's {LocalizationRuntime.Version}; pass --verbose or --report to list each.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_say_once_for_each_package_and_version_projects_of_the_run_take_that_Locali_does_not_target()
    {
        // Arrange — two projects take one version, a release of Locali targeting it, and another takes one whose version cannot be read.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var result = new LintingResult([], 2, [], 0)
        {
            RuntimeCompatibility =
            [
                RuntimeCompatibilityTestFactory.Of("Alpha.csproj", LocalizationRuntimeSource.Package, "0.0.1") with { LocaliRelease = "1.0.0-preview.40" },
                RuntimeCompatibilityTestFactory.Of("Beta.csproj", LocalizationRuntimeSource.Package, "0.0.1") with { LocaliRelease = "1.0.0-preview.40" },
                RuntimeCompatibilityTestFactory.Of("Gamma.csproj", LocalizationRuntimeSource.Assembly, null),
            ],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 2 file(s); no diagnostics.",
                $"2 project(s) take 0.0.1 of {Core} while Locali targets {LocalizationRuntime.TargetVersionOf(Core)} of it, so a finding resting on what Locali's runtime does not define there is inconclusive; Locali 1.0.0-preview.40 targets the versions they take.",
                $"1 project(s) take a build of {Core} whose version cannot be read, so a finding resting on what Locali's runtime does not define there is inconclusive.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_say_a_package_beside_the_core_a_project_takes_at_another_version()
    {
        // Arrange — the core is the version Locali targets, and the JSON format another.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var result = new LintingResult([], 2, [], 0)
        {
            RuntimeCompatibility =
            [
                RuntimeCompatibilityTestFactory.Of(
                    "Alpha.csproj",
                    LocalizationRuntimeSource.Package,
                    LocalizationRuntime.TargetVersionOf(Core),
                    new Dictionary<string, LocalizationRuntimeReference> { [Json] = new(LocalizationRuntimeSource.Package, "0.0.2") }),
            ],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            $"1 project(s) take 0.0.2 of {Json} while Locali targets {LocalizationRuntime.TargetVersionOf(Json)} of it, so a finding resting on what Locali's runtime does not define there is inconclusive.",
            writer.ToString().TrimEnd().Split(Environment.NewLine)[^1]);
    }

    [Fact]
    public async Task Should_say_each_package_a_project_takes_at_another_version()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var result = new LintingResult([], 2, [], 0)
        {
            RuntimeCompatibility =
            [
                RuntimeCompatibilityTestFactory.Of(
                    "Alpha.csproj",
                    LocalizationRuntimeSource.Package,
                    "0.0.1",
                    new Dictionary<string, LocalizationRuntimeReference> { [Json] = new(LocalizationRuntimeSource.Package, "0.0.2") }),
            ],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                $"1 project(s) take 0.0.1 of {Core} while Locali targets {LocalizationRuntime.TargetVersionOf(Core)} of it, so a finding resting on what Locali's runtime does not define there is inconclusive.",
                $"1 project(s) take 0.0.2 of {Json} while Locali targets {LocalizationRuntime.TargetVersionOf(Json)} of it, so a finding resting on what Locali's runtime does not define there is inconclusive.",
            ],
            lines[1..]);
    }

    [Fact]
    public async Task Should_name_no_release_where_the_projects_taking_a_version_are_targeted_by_different_ones()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var result = new LintingResult([], 2, [], 0)
        {
            RuntimeCompatibility =
            [
                RuntimeCompatibilityTestFactory.Of("Alpha.csproj", LocalizationRuntimeSource.Package, "0.0.1") with { LocaliRelease = "1.0.0-preview.40" },
                RuntimeCompatibilityTestFactory.Of("Beta.csproj", LocalizationRuntimeSource.Package, "0.0.1") with { LocaliRelease = "1.0.0-preview.41" },
            ],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        Assert.EndsWith("there is inconclusive.", writer.ToString().TrimEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Should_count_each_inconclusive_finding_once_after_the_summary()
    {
        // Arrange — two projects on another version read the one file.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var finding = new LintingDiagnostic("he.json", 3, 3, LintingSeverity.Error, LintingCodes.ReservedShapedKey, "Unknown.") { IsUnrecognized = true };
        var result = new LintingResult([], 1, [], 0) { Inconclusive = [new("Alpha.csproj", finding), new("Beta.csproj", finding)] };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 1 file(s); no diagnostics.",
                "1 finding(s) were inconclusive, since they rest on what Locali's runtime does not define in a project on another version; pass --verbose or --report to list each.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_count_each_finding_an_unread_file_leaves_inconclusive_apart_after_the_summary()
    {
        // Arrange
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        var undefined = new LintingDiagnostic("he.json", 3, 3, LintingSeverity.Error, LintingCodes.ReservedShapedKey, "Unknown.") { IsUnrecognized = true };
        var missing = new LintingDiagnostic("Page.cs", 9, 31, LintingSeverity.Warning, LintingCodes.MissingLocalization, "Missing.") { RestsOnUnreadFiles = true };
        var result = new LintingResult([], 1, [], 0)
        {
            Inconclusive = [new("Alpha.csproj", undefined), new("Beta.csproj", missing) { Reason = InconclusiveReason.UnreadFiles }],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 1 file(s); no diagnostics.",
                "1 finding(s) were inconclusive, since they rest on what Locali's runtime does not define in a project on another version; pass --verbose or --report to list each.",
                "1 finding(s) were inconclusive, since a locale file the run left unread may supply what they find missing; pass --verbose or --report to list each.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_list_each_inconclusive_finding_under_the_reason_the_summary_counts_it_by_when_verbose()
    {
        // Arrange — the finding an unread file leaves inconclusive sorts first by path, and its count comes second.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer, verbose: true);
        var undefined = new LintingDiagnostic("he.json", 3, 3, LintingSeverity.Error, LintingCodes.ReservedShapedKey, "Unknown.") { IsUnrecognized = true };
        var missing = new LintingDiagnostic("Page.cs", 9, 31, LintingSeverity.Warning, LintingCodes.MissingLocalization, "Missing.") { RestsOnUnreadFiles = true };
        var result = new LintingResult([], 1, [], 0)
        {
            Inconclusive = [new("Beta.csproj", missing) { Reason = InconclusiveReason.UnreadFiles }, new("Alpha.csproj", undefined)],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(["he.json(3,3): inconclusive LOC0115: Unknown.", "Page.cs(9,31): inconclusive LOC0207: Missing."], lines[..2]);
    }
    [Fact]
    public async Task Should_count_each_project_whose_format_no_diagnostic_reports_and_each_file_left_unread_once_after_the_summary()
    {
        // Arrange — two applications read the one library, whose file goes unread in both readings.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        UnreadFile unread = new("he.yaml", "'Contoso.Yaml' has no runtime assembly");
        var result = new LintingResult([], 1, [], 0)
        {
            Formats =
            [
                Unavailable("App.csproj", [], []) with { IsNotice = true },
                Unavailable("Library.csproj", ["Alpha.csproj"], [unread]),
                Unavailable("Library.csproj", ["Beta.csproj"], [unread]),
            ],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 1 file(s); no diagnostics.",
                "1 project(s) read locale files through formats the run can't use or tell, which no diagnostic reports; pass --verbose or --report to list each and why.",
                "1 locale file(s) went unread; pass --verbose or --report to list each and why.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_list_each_item_every_count_stands_for_before_the_summary_in_its_order_when_verbose()
    {
        // Arrange — one item behind each count the summary makes.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer, verbose: true);
        var finding = new LintingDiagnostic("he.json", 3, 3, LintingSeverity.Error, LintingCodes.ReservedShapedKey, "Unknown.") { IsUnrecognized = true };
        var coverage = LookupCoverage.None with { Lookups = 1, Unchecked = 1 };
        var result = new LintingResult([], 2, [], 0)
        {
            Coverage = coverage with { UncheckedLookups = [new UncheckedLookup("Widget.cs", 4, 9, ["customFactory"], "No path reaches the type.")] },
            ReferencesReadFromBuiltAssembly = ["Built.csproj"],
            ReferencesCompiledFromSource = ["Source.csproj"],
            ProjectsWithUnreadCode = ["Pricing.fsproj"],
            RuntimeCompatibility =
            [
                RuntimeCompatibilityTestFactory.Of("Alpha.csproj", LocalizationRuntimeSource.Package, "0.0.1"),
                RuntimeCompatibilityTestFactory.Of("Beta.csproj", LocalizationRuntimeSource.Assembly, null),
                RuntimeCompatibilityTestFactory.Of("Gamma.csproj", LocalizationRuntimeSource.Project, LocalizationRuntime.Version),
            ],
            Inconclusive = [new("Alpha.csproj", finding)],
            Formats = [Unavailable("Yaml.csproj", [], [new("he.yaml", "'Contoso.Yaml' has no runtime assembly")]) with { IsNotice = true }],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Widget.cs(4,9): unchecked lookup: No path reaches the type.",
                "Built.csproj: read from the assembly its build wrote, its reference assembly missing.",
                "Source.csproj: compiled from source, no assembly of its build on disk.",
                "Pricing.fsproj: its code went unread, so none of its lookups was found or checked.",
                $"Alpha.csproj: takes 0.0.1 of {Core} while Locali targets {LocalizationRuntime.TargetVersionOf(Core)} of it.",
                $"Beta.csproj: takes a build of {Core} whose version cannot be read.",
                $"Gamma.csproj: compiles against a build of Forma's localization runtime Locali cannot hold to the release it targets, Forma's {LocalizationRuntime.Version}.",
                "he.json(3,3): inconclusive LOC0115: Unknown.",
                "Yaml.csproj: reads its '.yaml' files through a format the run can't use, since 'Contoso.Yaml' has no runtime assembly.",
                "he.yaml: unread, since 'Contoso.Yaml' has no runtime assembly.",
                "Linted 2 file(s); no diagnostics.",
                "1 of 1 lookup(s) went unchecked; each is listed above with why.",
                "1 referenced project(s) were read from the assembly their build wrote, their reference assembly missing; each is listed above.",
                "1 referenced project(s) were compiled from source, no assembly of their build on disk; each is listed above.",
                "The code of 1 project(s) went unread, so none of their lookups was found or checked; each is listed above.",
                $"1 project(s) take 0.0.1 of {Core} while Locali targets {LocalizationRuntime.TargetVersionOf(Core)} of it, so a finding resting on what Locali's runtime does not define there is inconclusive.",
                $"1 project(s) take a build of {Core} whose version cannot be read, so a finding resting on what Locali's runtime does not define there is inconclusive.",
                $"1 project(s) compile against a build of Forma's localization runtime Locali cannot hold to the release it targets, Forma's {LocalizationRuntime.Version}; each is listed above.",
                "1 finding(s) were inconclusive, since they rest on what Locali's runtime does not define in a project on another version; each is listed above.",
                "1 project(s) read locale files through formats the run can't use or tell, which no diagnostic reports; each is listed above with why.",
                "1 locale file(s) went unread; each is listed above with why.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_brief_the_diagnostics_the_severity_left_out()
    {
        // Arrange — a file rule and two callsite rules, so the brief has both families to line up.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);

        SuppressedRule[] suppressed =
        [
            new(LintingCodes.MarkerNotFirst, 2),
            new(LintingCodes.MissingLocalization, 4),
            new(LintingCodes.BareHoleKey, 1),
        ];

        // Act
        await reporter.ReportAsync(new LintingResult([], 3, suppressed, 0), TestContext.Current.CancellationToken);

        // Assert — the blank line is asserted too, so the brief keeps its distance from the summary.
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);

        Assert.Equal(
            [
                "Linted 3 file(s); no diagnostics.",
                string.Empty,
                "7 diagnostic(s) not shown:",
                "  - LOC0102 (2)",
                "  - LOC0207 (4), LOC0209 (1)",
                "Pass --severity warning to read them.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_brief_diagnostics_a_files_own_configuration_left_out()
    {
        // Arrange — every one of them was ignored, none by severity, so raising it would reveal nothing.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        SuppressedRule[] suppressed = [new(LintingCodes.InconsistentLocalization, 2)];

        // Act
        await reporter.ReportAsync(new LintingResult([], 1, suppressed, 2), TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);

        Assert.Equal(
            [
                "Linted 1 file(s); no diagnostics.",
                string.Empty,
                "2 diagnostic(s) not shown:",
                "  - LOC0113 (2)",
                "The linting configuration accounts for all of them.",
            ],
            lines);
    }

    [Fact]
    public async Task Should_brief_a_mix_of_severity_and_configuration()
    {
        // Arrange — a file rule for the severity-suppressed one, a callsite rule for the ignored one.
        await using var writer = new StringWriter();
        var reporter = new ConsoleDiagnosticReporter(writer);
        SuppressedRule[] suppressed = [new(LintingCodes.MarkerNotFirst, 1), new(LintingCodes.MissingLocalization, 1)];

        // Act
        await reporter.ReportAsync(new LintingResult([], 1, suppressed, 1), TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);

        Assert.Equal(
            [
                "Linted 1 file(s); no diagnostics.",
                string.Empty,
                "2 diagnostic(s) not shown:",
                "  - LOC0102 (1)",
                "  - LOC0207 (1)",
                "Pass --severity warning to read the rest; the linting configuration accounts for the others.",
            ],
            lines);
    }

    private static FormatReport Unavailable(string project, IReadOnlyList<string> applications, IReadOnlyList<UnreadFile> unreadFiles) =>
        new(project, applications, new("Contoso.Yaml.YamlFormat", "Contoso.Yaml"), ".yaml", "2.0.0", null, false, ProjectFormatStatus.Unavailable, "'Contoso.Yaml' has no runtime assembly", [], unreadFiles);
}
