namespace Forma.Locali.Tests.Reporting;

public sealed class ConsoleDiagnosticReporterTests
{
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
        Assert.Equal(["Linted 2 file(s); no diagnostics.", "3 of 10 lookup(s) went unchecked; pass --report to list each and why."], lines);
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
                "2 referenced project(s) were read from the assembly their build wrote, their reference assembly missing; pass --report to list each.",
                "1 referenced project(s) were compiled from source, no assembly of their build on disk; pass --report to list each.",
            ],
            lines);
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
                new("Alpha.csproj", LocalizationRuntimeSource.Package, LocalizationRuntime.Version, RuntimeCompatibilityStatus.Matched),
                new("Beta.csproj", LocalizationRuntimeSource.Project, LocalizationRuntime.Version, RuntimeCompatibilityStatus.Unverified),
                new("Gamma.csproj", LocalizationRuntimeSource.Assembly, null, RuntimeCompatibilityStatus.Unverified),
            ],
        };

        // Act
        await reporter.ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var lines = writer.ToString().TrimEnd().Split(Environment.NewLine);
        Assert.Equal(
            [
                "Linted 2 file(s); no diagnostics.",
                $"2 project(s) compile against a build of Forma's localization runtime Locali cannot hold to the {LocalizationRuntime.Version} it targets; pass --report to list each.",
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
}
