namespace Forma.Locali.Tests.Reporting;

public sealed class JsonDiagnosticReporterTests
{
    [Fact]
    public async Task Should_write_a_report_naming_every_diagnostic()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        var diagnostic = new LintingDiagnostic("File.he.json", 2, 20, LintingSeverity.Error, LintingCodes.CultureMismatch, "Wrong.");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([diagnostic], 4, [], 0),
            TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));

        Assert.Multiple(
            () => Assert.Equal(4, written.FileCount),
            () => Assert.Equal(1, written.DiagnosticCount),
            () => Assert.Equal(LintingCodes.CultureMismatch.Id, written.Diagnostics[0].Code),
            () => Assert.Equal("error", written.Diagnostics[0].Severity));
    }

    [Fact]
    public async Task Should_write_each_obsolete_notice_apart_from_the_diagnostics()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        var notice = new ObsoleteNotice(".locali.json", 1, 46, "'LOC0117' is retired.");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 1, [], 0) { Obsolete = [notice] },
            TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));

        Assert.Multiple(
            () => Assert.Equal(0, written.DiagnosticCount),
            () => Assert.Equal([notice], written.Obsolete));
    }

    [Fact]
    public async Task Should_write_how_many_diagnostics_the_severity_left_out()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 4, [new SuppressedRule(LintingCodes.MissingLocalization, 2)], 0),
            TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));

        Assert.Equal(2, written.SuppressedCount);
    }

    [Fact]
    public async Task Should_write_how_many_diagnostics_a_files_own_configuration_left_out()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 4, [new SuppressedRule(LintingCodes.InconsistentLocalization, 3)], 3),
            TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));

        Assert.Equal(3, written.IgnoredCount);
    }

    [Fact]
    public async Task Should_write_how_far_the_run_checked_its_lookups()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        var coverage = new LookupCoverage(3, 1, 1, 1, new LookupEvidence(1, 0, 1), new Dictionary<string, int> { ["customFactory"] = 1, ["externalCallers"] = 1 });

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 2, [], 0) { Coverage = coverage },
            TestContext.Current.CancellationToken);

        // Assert
        var text = await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken);
        var written = LintReportTestReader.Read(text);
        Assert.Multiple(
            () => Assert.Equal((3, 1, 1, 1), (written.Coverage.Lookups, written.Coverage.FullyChecked, written.Coverage.PartiallyChecked, written.Coverage.Unchecked)),
            () => Assert.Equal(new LookupEvidence(1, 0, 1), written.Coverage.Evidence),
            () => Assert.Equal(1, written.Coverage.Reasons["customFactory"]),
            () => Assert.Contains("\"verifiedHint\": 0", text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_write_each_referenced_project_read_other_than_through_its_reference_assembly()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 2, [], 0) { ReferencesReadFromBuiltAssembly = ["Alpha.csproj"], ReferencesCompiledFromSource = ["Beta.csproj"] },
            TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        Assert.Multiple(
            () => Assert.Equal(["Alpha.csproj"], written.ReferencesReadFromBuiltAssembly),
            () => Assert.Equal(["Beta.csproj"], written.ReferencesCompiledFromSource));
    }

    [Fact]
    public async Task Should_write_each_project_whose_code_went_unread()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 2, [], 0) { ProjectsWithUnreadCode = ["Pricing.fsproj"] },
            TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        Assert.Equal(["Pricing.fsproj"], written.ProjectsWithUnreadCode);
    }

    [Fact]
    public async Task Should_write_each_project_whose_loading_build_reported_an_error_with_the_error()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        var error = new LoadingBuildError("App.csproj", "The reference couldn't be resolved.");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 2, [], 0) { LoadingBuildErrors = [error] },
            TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        Assert.Equal([error], written.LoadingBuildErrors);
    }

    [Fact]
    public async Task Should_write_the_runtime_Locali_targets_and_how_each_project_stands_to_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        RuntimeCompatibility[] compatibility =
        [
            RuntimeCompatibilityTestFactory.Of("Alpha.csproj", LocalizationRuntimeSource.Package, "0.0.1"),
            RuntimeCompatibilityTestFactory.Of("Beta.csproj", LocalizationRuntimeSource.Assembly, null),
        ];

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 2, [], 0) { RuntimeCompatibility = compatibility },
            TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        Assert.Multiple(
            () => Assert.Equal(LocalizationRuntime.Version, written.LocalizationRuntime),
            () => Assert.Equal(
                [
                    ("Alpha.csproj", "package", "0.0.1", "mismatched", "partial"),
                    ("Beta.csproj", "assembly", null, "unverified", "partial"),
                ],
                written.RuntimeCompatibility.Select(entry => (entry.Project, entry.Source, entry.Version, entry.Status, entry.Analysis))));
    }

    [Fact]
    public async Task Should_write_the_version_Locali_targets_of_each_package_it_bundles_the_core_first()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(new LintingResult([], 0, [], 0), TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        Assert.Equal(
            LocalizationRuntime.Packages.Select(package => (package.Id, LocalizationRuntime.TargetVersionOf(package.Id))),
            written.LocalizationPackages.Select(package => (package.Key, package.Value)));
    }

    [Fact]
    public async Task Should_write_how_each_package_a_project_compiles_against_stands_to_the_version_Locali_targets()
    {
        // Arrange — the core is the version Locali targets, and the JSON format another.
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        const string Json = "formaui-net.Framework.Localization.Json";
        var compatibility = RuntimeCompatibilityTestFactory.Of(
            "Alpha.csproj",
            LocalizationRuntimeSource.Package,
            LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId),
            new Dictionary<string, LocalizationRuntimeReference> { [Json] = new(LocalizationRuntimeSource.Package, "0.0.2") });

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 1, [], 0) { RuntimeCompatibility = [compatibility] },
            TestContext.Current.CancellationToken);

        // Assert
        var entry = Assert.Single(LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken)).RuntimeCompatibility);
        Assert.Equal(
            [
                new RuntimePackageEntry(LocalizationRuntime.PackageId, "package", LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId), "matched"),
                new RuntimePackageEntry(Json, "package", "0.0.2", "mismatched"),
            ],
            entry.Packages);
    }

    [Fact]
    public async Task Should_write_each_inconclusive_finding_under_each_project_it_was_held_inconclusive_in()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        var finding = new LintingDiagnostic("he.json", 3, 3, LintingSeverity.Error, LintingCodes.ReservedShapedKey, "Unknown.") { IsUnrecognized = true };
        var result = new LintingResult([], 1, [], 0)
        {
            RuntimeCompatibility =
            [
                RuntimeCompatibilityTestFactory.Of("Alpha.csproj", LocalizationRuntimeSource.Package, "0.0.1") with { LocaliRelease = "1.0.0-preview.40" },
                RuntimeCompatibilityTestFactory.Of("Beta.csproj", LocalizationRuntimeSource.Package, LocalizationRuntime.Version),
            ],
            Inconclusive = [new("Alpha.csproj", finding)],
        };

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        var (alpha, beta) = (written.RuntimeCompatibility[0], written.RuntimeCompatibility[1]);
        Assert.Multiple(
            () => Assert.Equal(1, written.InconclusiveCount),
            () => Assert.Equal([LintReportEntry.From(finding)], alpha.Inconclusive),
            () => Assert.Equal("1.0.0-preview.40", alpha.LocaliRelease),
            () => Assert.Equal(("full", 0), (beta.Analysis, beta.Inconclusive.Count)));
    }

    [Fact]
    public async Task Should_leave_a_finding_an_unread_file_leaves_inconclusive_out_of_the_projects_runtime()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        var finding = new LintingDiagnostic("Page.cs", 9, 31, LintingSeverity.Warning, LintingCodes.MissingLocalization, "Missing.") { RestsOnUnreadFiles = true };
        var result = new LintingResult([], 1, [], 0)
        {
            RuntimeCompatibility = [RuntimeCompatibilityTestFactory.Of("Alpha.csproj", LocalizationRuntimeSource.Package, LocalizationRuntime.Version)],
            Inconclusive = [new("Alpha.csproj", finding) { Reason = InconclusiveReason.UnreadFiles }],
        };

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        Assert.Multiple(
            () => Assert.Equal(1, written.InconclusiveCount),
            () => Assert.Empty(Assert.Single(written.RuntimeCompatibility).Inconclusive));
    }

    [Fact]
    public async Task Should_write_each_reading_of_a_projects_formats_under_the_project_with_its_files_and_what_their_absence_leaves_inconclusive()
    {
        // Arrange — an application reads its library through a format the run can't use.
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "report.json");
        var finding = new LintingDiagnostic("Widget.cs", 9, 31, LintingSeverity.Warning, LintingCodes.MissingLocalization, "Missing.") { RestsOnUnreadFiles = true };
        UnreadFile unread = new("he.yaml", "'App.csproj' reads it, and 'Contoso.Yaml' has no runtime assembly");
        var result = new LintingResult([], 1, [], 0)
        {
            Formats =
            [
                new("App.csproj", [], new("Contoso.Yaml.YamlFormat", "Contoso.Yaml"), ".yaml", "2.0.0", null, false, ProjectFormatStatus.Unavailable, "'Contoso.Yaml' has no runtime assembly", [], []) { IsNotice = true },
                new("Library.csproj", ["App.csproj"], new("Contoso.Yaml.YamlFormat", "Contoso.Yaml"), ".yaml", "2.0.0", null, false, ProjectFormatStatus.Unavailable, "'Contoso.Yaml' has no runtime assembly", [], [unread]),
            ],
            Inconclusive = [new("Library.csproj", finding) { Reason = InconclusiveReason.UnreadFiles }],
        };

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(result, TestContext.Current.CancellationToken);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken));
        var (app, library) = (written.Formats[0], written.Formats[1]);
        var reading = Assert.Single(library.Readings);
        Assert.Multiple(
            () => Assert.Equal(("App.csproj", "Library.csproj"), (app.Project, library.Project)),
            () => Assert.Equal((true, 0), (Assert.Single(app.Readings).Notice, app.Inconclusive.Count)),
            () => Assert.Equal(["App.csproj"], reading.Applications),
            () => Assert.Equal(("Contoso.Yaml.YamlFormat", "Contoso.Yaml", "2.0.0", null), (reading.Type, reading.Assembly, reading.Version, reading.LocaliVersion)),
            () => Assert.Equal((".yaml", "unavailable", false), (reading.Extension, reading.Status, reading.Notice)),
            () => Assert.Equal([unread], reading.UnreadFiles),
            () => Assert.Equal([LintReportEntry.From(finding)], library.Inconclusive));
    }

    [Fact]
    public async Task Should_create_the_directory_the_report_goes_into()
    {
        // Arrange
        using var directory = new TempDirectory();
        var report = Path.Combine(directory.Root, "nested", "deeper", "report.json");

        // Act
        await new JsonDiagnosticReporter(report).ReportAsync(
            new LintingResult([], 0, [], 0),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(File.Exists(report));
    }

    [Fact]
    public void Should_refuse_a_report_with_nowhere_to_go()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new JsonDiagnosticReporter("  "));
    }
}
