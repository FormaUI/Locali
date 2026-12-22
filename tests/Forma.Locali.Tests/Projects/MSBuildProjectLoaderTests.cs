namespace Forma.Locali.Tests.Projects;

using System.Runtime.InteropServices;

using Forma.Framework.Localization;
using Forma.Framework.Localization.Files;
using Forma.Framework.Localization.Json;
using Forma.Framework.Localization.Runtime;
using Forma.Locali.Tests.Support.Cli;
using Forma.Locali.Tests.Support.Formats;

public sealed class MSBuildProjectLoaderTests
{
    // Forma's build, in the checkout the tests compile against, which a package of Forma's imports into each project referencing it.
    private static readonly string FormaLocalizationTargets = typeof(MSBuildProjectLoaderTests).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), inherit: false)
        .Cast<System.Reflection.AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "FormaLocalizationTargets").Value!;

    // The package of the runtime's JSON format, one of those Locali bundles beside the core.
    private const string JsonPackageId = "formaui-net.Framework.Localization.Json";

    // The locale file is embedded only under Release, and no type is named for its folder, so LOC0112 speaks exactly when the load sees it embedded.
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
          </PropertyGroup>
          <ItemGroup>
            <EmbeddedResource Include="Shipped\.locales\*.json" WithCulture="false" Condition="'$(Configuration)' == 'Release'" />
          </ItemGroup>
        </Project>
        """;

    // A pack embeds every locale file under its path, as the runtime's build does, for an assembly the pack itself never declares; this one's folder names no project, which only a solution run can tell.
    private const string LocalePack = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <IsLocalePack>true</IsLocalePack>
            <LocalePackCulture>he</LocalePackCulture>
            <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
          </PropertyGroup>
          <ItemGroup>
            <EmbeddedResource Include="Contoso.Widgetz\Bars\he.json" WithCulture="false" LogicalName="Contoso.Widgetz/Bars/he.json" />
          </ItemGroup>
        </Project>
        """;

    [Fact]
    public async Task Should_leave_an_applications_file_named_for_an_assembly_to_that_assembly()
    {
        // Arrange — an executable is the application, which reads a file whose name starts with an assembly's for that assembly's types, here its own by its name, where a library's own reading reaches no type.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.Host.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <OutputType>Exe</OutputType>
              </PropertyGroup>
              <ItemGroup>
                <EmbeddedResource Include=".locales\Contoso.Host\Bars\he.json" WithCulture="false" LogicalName="Contoso.Host/.locales/Contoso.Host/Bars/he.json" />
              </ItemGroup>
            </Project>
            """);
        directory.Write("Widget.cs", "namespace Contoso.Host.Bars; public sealed class Widget;");
        directory.Write(Path.Combine(".locales", "Contoso.Host", "Bars", "he.json"), LocalizationFileFakeData.WithSection("Widget", "Today", "היום"));

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.DoesNotContain(LintingCodes.UnreachableLocalization.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_compile_the_class_the_SDK_generates_for_a_resource()
    {
        // Arrange — the locale file localizes the class the SDK generates for the designer's resources, so LOC0112 speaks exactly
        // when the compilation lacks it.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.Widgets.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <EmbeddedResource Include=".locales\Properties\he.json" WithCulture="false" />
                <EmbeddedResource Update="Properties\Resources.resx" StronglyTypedLanguage="CSharp" StronglyTypedNamespace="Contoso.Widgets.Properties" StronglyTypedClassName="Resources" StronglyTypedFileName="$(IntermediateOutputPath)Resources.Designer.cs" />
              </ItemGroup>
            </Project>
            """);
        directory.Write("Widget.cs", "namespace Contoso.Widgets; public sealed class Widget;");
        directory.Write(Path.Combine("Properties", "Resources.resx"), """
            <?xml version="1.0" encoding="utf-8"?>
            <root>
              <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
              <resheader name="version"><value>2.0</value></resheader>
              <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
              <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
              <data name="Today" xml:space="preserve"><value>Today</value></data>
            </root>
            """);
        directory.Write(Path.Combine(".locales", "Properties", "he.json"), LocalizationFileFakeData.WithSection("Resources", "Today", "היום"));

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.DoesNotContain(LintingCodes.UnreachableLocalization.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_reference_the_loading_build_cannot_resolve()
    {
        // Arrange — the project fails its build on MSBuild's warnings, among them a reference left unresolved, which a design-time
        // build leaves out without a word.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.Widgets.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <MSBuildTreatWarningsAsErrors>true</MSBuildTreatWarningsAsErrors>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Contoso.Gadgets" HintPath="missing/Contoso.Gadgets.dll" />
              </ItemGroup>
            </Project>
            """);
        directory.Write("Widget.cs", "namespace Contoso.Widgets; public sealed class Widget;");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project, "--severity", "warning");

        // Assert
        var reported = output.Split('\n').SingleOrDefault(line => line.Contains($"warning {LintingCodes.LoadingBuildError.Id}:", StringComparison.Ordinal));
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.NotNull(reported),
            () => Assert.Contains("Contoso.Gadgets", reported, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_reference_the_loading_build_leaves_out_with_a_warning()
    {
        // Arrange — the build warns of the reference it can't resolve and compiles the project without it.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.Widgets.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Contoso.Gadgets" HintPath="missing/Contoso.Gadgets.dll" />
              </ItemGroup>
            </Project>
            """);
        directory.Write("Widget.cs", "namespace Contoso.Widgets; public sealed class Widget;");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project, "--severity", "warning");

        // Assert
        var reported = output.Split('\n').SingleOrDefault(line => line.Contains($"warning {LintingCodes.LoadingBuildError.Id}:", StringComparison.Ordinal));
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.NotNull(reported),
            () => Assert.Contains("Contoso.Gadgets", reported, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_a_file_a_satellite_holds_under_another_cultures_name_unread()
    {
        // Arrange — the SDK moves the file into the 'he' satellite for the culture its file name ends in, under a name whose culture is 'es'.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.Widgets.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <EmbeddedResource Include=".locales\es\Gadget.he.json" LogicalName="Contoso.Widgets/.locales/es/Gadget.he.json" />
              </ItemGroup>
            </Project>
            """);
        directory.Write("Widget.cs", "namespace Contoso.Widgets; public sealed class Widget;");
        directory.Write(Path.Combine(".locales", "es", "Gadget.he.json"), LocalizationFileFakeData.ForCulture("es", "Today", "Hoy"));

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project);

        // Assert
        Assert.Multiple(
            () => Assert.Contains(LintingCodes.CultureOutsideSatellite.Id, output, StringComparison.Ordinal),
            () => Assert.DoesNotContain(LintingCodes.SecondCultureInName.Id, output, StringComparison.Ordinal),
            () => Assert.DoesNotContain(LintingCodes.UnreachableLocalization.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_load_a_locale_pack_as_a_pack_rather_than_as_the_owner_of_its_files()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = WritePack(directory);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project);

        // Assert — the file is embedded, and no type of the pack reads it, which is what a pack is rather than a fault of it.
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.DoesNotContain(LintingCodes.UnreachableLocalization.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_pack_folder_naming_no_project_of_a_solution()
    {
        // Arrange — the solution lists the pack alone, so the folder names an assembly built nowhere it reaches.
        using var directory = new TempDirectory();
        WritePack(directory);
        var solution = directory.Write("Scratch.slnx", """
            <Solution>
              <Project Path="Contoso.Widgets.Locales.Hebrew.csproj" />
            </Solution>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", solution);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains(LintingCodes.UnknownLocalePackAssembly.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_stand_a_project_in_another_language_in_for_what_it_builds()
    {
        // Arrange — a Visual Basic project may build the assembly the folder names, and the linter cannot read it to say.
        using var directory = new TempDirectory();
        WritePack(directory);
        directory.Write(Path.Combine("Contoso.Widgetz", "Contoso.Widgetz.vbproj"), """<Project Sdk="Microsoft.NET.Sdk" />""");
        var solution = directory.Write("Scratch.slnx", """
            <Solution>
              <Project Path="Contoso.Widgets.Locales.Hebrew.csproj" />
              <Project Path="Contoso.Widgetz/Contoso.Widgetz.vbproj" />
            </Solution>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", solution);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.DoesNotContain(LintingCodes.UnknownLocalePackAssembly.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_hold_a_packs_file_to_the_types_of_the_project_its_folder_names()
    {
        // Arrange — the pack names a project of the solution, so its file's sections are held to that project's types.
        using var directory = new TempDirectory();
        directory.Write(Path.Combine("Widgets", "Widget.cs"), "namespace Contoso.Widgets; public sealed class Widget;");
        directory.Write(Path.Combine("Widgets", "Contoso.Widgets.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);
        var file = directory.Write(Path.Combine("Packs", "Contoso.Widgets", "he.json"), LocalizationFileFakeData.WithSections(("Widget", "Today", "היום"), ("Gadget", "Today", "היום")));
        directory.Write(Path.Combine("Packs", "Contoso.Widgets.Locales.Hebrew.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <IsLocalePack>true</IsLocalePack>
                <LocalePackCulture>he</LocalePackCulture>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
              </PropertyGroup>
              <ItemGroup>
                <EmbeddedResource Include="Contoso.Widgets\he.json" WithCulture="false" LogicalName="Contoso.Widgets/he.json" />
              </ItemGroup>
            </Project>
            """);
        var solution = directory.Write("Scratch.slnx", """
            <Solution>
              <Project Path="Widgets/Contoso.Widgets.csproj" />
              <Project Path="Packs/Contoso.Widgets.Locales.Hebrew.csproj" />
            </Solution>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", solution);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains($"{file}(1,1): error {LintingCodes.UnreachableLocalization.Id}: Section 'Gadget'", output, StringComparison.Ordinal),
            () => Assert.DoesNotContain(LintingCodes.UnknownLocalePackAssembly.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_pack_an_application_references_as_a_project_and_its_build_does_not_record()
    {
        // Arrange
        using var directory = new TempDirectory();
        var (solution, application) = WriteApplicationReferencingPack(directory, record: string.Empty);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", solution);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains($"{application}(1,1): error {LintingCodes.UnrecordedLocalePack.Id}: 'Contoso.App.csproj' references the locale pack 'Contoso.App.Locales.Hebrew'", output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_a_pack_the_applications_build_records_alone()
    {
        // Arrange — the application's build writes the attribute a pack's package writes into it.
        using var directory = new TempDirectory();
        var (solution, _) = WriteApplicationReferencingPack(directory, """
            <ItemGroup>
              <AssemblyAttribute Include="Forma.Framework.Localization.LocalePackAttribute">
                <_Parameter1>Contoso.App.Locales.Hebrew</_Parameter1>
              </AssemblyAttribute>
            </ItemGroup>
            """);

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", solution);

        // Assert
        Assert.DoesNotContain(LintingCodes.UnrecordedLocalePack.Id, output, StringComparison.Ordinal);
    }

    // An application referencing a Hebrew pack's project, with the build items given, and a solution listing both.
    private static (string Solution, string Application) WriteApplicationReferencingPack(TempDirectory directory, string record)
    {
        directory.Write(Path.Combine("App", "Program.cs"), "public static class Program { public static void Main() { } }");
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <OutputType>Exe</OutputType>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{typeof(IStringLocale).Assembly.Location}" />
                <ProjectReference Include="..\Packs\Contoso.App.Locales.Hebrew.csproj" />
              </ItemGroup>
              {record}
            </Project>
            """);
        directory.Write(Path.Combine("Packs", "Contoso.App", "he.json"), LocalizationFileFakeData.Valid);
        directory.Write(Path.Combine("Packs", "Contoso.App.Locales.Hebrew.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <IsLocalePack>true</IsLocalePack>
                <LocalePackCulture>he</LocalePackCulture>
                <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
              </PropertyGroup>
              <ItemGroup>
                <EmbeddedResource Include="Contoso.App\he.json" WithCulture="false" LogicalName="Contoso.App/he.json" />
              </ItemGroup>
            </Project>
            """);
        var solution = directory.Write("Scratch.slnx", """
            <Solution>
              <Project Path="App/Contoso.App.csproj" />
              <Project Path="Packs/Contoso.App.Locales.Hebrew.csproj" />
            </Solution>
            """);

        return (solution, application);
    }

    private static string WritePack(TempDirectory directory)
    {
        directory.Write(Path.Combine("Contoso.Widgetz", "Bars", "he.json"), LocalizationFileFakeData.Valid);

        return directory.Write("Contoso.Widgets.Locales.Hebrew.csproj", LocalePack);
    }

    [Fact]
    public async Task Should_load_a_project_as_its_default_build_when_no_property_is_named()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = Write(directory);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project);

        // Assert — the file is not embedded under the default build, so it reads as a host's and no type-bound rule judges it.
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.DoesNotContain(LintingCodes.UnreachableLocalization.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_load_a_project_with_the_properties_the_command_line_names()
    {
        // Arrange
        using var directory = new TempDirectory();
        var project = Write(directory);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project, "--property", "Configuration=Release");

        // Assert — under Release the file is embedded, and nothing reads it.
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains(LintingCodes.UnreachableLocalization.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_load_a_Visual_Basic_project_and_read_its_types()
    {
        // Arrange — the file is embedded and no type is named for its folder, so LOC0112 speaks only once the project's own compiler has handed its types over.
        using var directory = new TempDirectory();
        directory.Write("Widget.vb", """
            Namespace Scratch
                Public NotInheritable Class Widget
                End Class
            End Namespace
            """);
        directory.Write(Path.Combine("Shipped", ".locales", "he.json"), LocalizationFileFakeData.Valid);
        var project = directory.Write("Scratch.vbproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <EmbeddedResource Include="Shipped\.locales\*.json" WithCulture="false" />
              </ItemGroup>
            </Project>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains(LintingCodes.UnreachableLocalization.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_load_every_project_of_a_solution_in_one_run()
    {
        // Arrange — each project embeds a file nothing reads under Release, so each one loaded is one LOC0112 reported.
        using var directory = new TempDirectory();
        foreach (var name in new[] { "Alpha", "Beta", "Gamma" })
        {
            directory.Write(Path.Combine(name, "Widget.cs"), $"namespace {name}; public sealed class Widget;");
            directory.Write(Path.Combine(name, "Shipped", ".locales", "he.json"), LocalizationFileFakeData.Valid);
            directory.Write(Path.Combine(name, $"{name}.csproj"), Project);
        }

        var solution = directory.Write("Scratch.slnx", """
            <Solution>
              <Project Path="Alpha/Alpha.csproj" />
              <Project Path="Beta/Beta.csproj" />
              <Project Path="Gamma/Gamma.csproj" />
            </Solution>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", solution, "--property", "Configuration=Release");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Equal(3, output.Split(LintingCodes.UnreachableLocalization.Id).Length - 1));
    }

    [Fact]
    public async Task Should_read_the_hints_a_package_carries_where_its_consumer_restored_it()
    {
        // Arrange — a library ships the hint for its compiled locale member in its package, and an application compiling against
        // the package reads it unasked.
        using var directory = new TempDirectory();
        var localization = typeof(IStringLocale).Assembly.Location;
        var token = TestContext.Current.CancellationToken;
        WriteJsonFormat(directory);
        Directory.CreateDirectory(Path.Combine(directory.Root, "feed"));
        directory.Write("nuget.config", """
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="feed" />
              </packageSources>
            </configuration>
            """);
        var library = directory.Write(Path.Combine("Library", "Contoso.Widgets.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <Version>1.0.0</Version>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{localization}" />
                <None Include=".locali-hints.json" Pack="true" PackagePath="" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Library", "Component.cs"), """
            namespace Contoso.Widgets;

            using System;

            using Forma.Framework.Localization;

            public abstract class Component
            {
                protected virtual Type LocaleSourceType => GetType();

                protected IStringLocale L => null!;

                protected string T(string key) => L[key].Value;
            }
            """);
        directory.Write(Path.Combine("Library", ".locali-hints.json"), """
            {
              "localeMembers": [
                { "assembly": "Contoso.Widgets", "type": "Contoso.Widgets.Component", "member": "L", "typeMember": "LocaleSourceType" }
              ],
              "localeKeys": [
                { "assembly": "Contoso.Widgets", "type": "Contoso.Widgets.Component", "method": "T", "parameter": "key", "locale": "L" }
              ]
            }
            """);
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <RestorePackagesPath>$(MSBuildThisFileDirectory)..\packages</RestorePackagesPath>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Contoso.Widgets" Version="1.0.0" />
                <Reference Include="Forma.Framework.Localization" HintPath="{localization}" />
                <EmbeddedResource Include=".locales\Widget.he.json" WithCulture="false" LogicalName="Contoso.App/.locales/Widget.he.json" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("App", "Widget.cs"), """
            namespace Contoso.App;

            public sealed class Widget : Contoso.Widgets.Component
            {
                public string Show() => L["Tomorrow"].Value;

                public string Label() => T("Yesterday");
            }
            """);
        directory.Write(Path.Combine("App", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);

        var packed = await DotnetRunner.RunAsync(directory.Root, token, "pack", library, "--output", "feed");
        Assert.True(packed.ExitCode == 0, packed.Output);
        var restored = await DotnetRunner.RunAsync(directory.Root, token, "restore", application);
        Assert.True(restored.ExitCode == 0, restored.Output);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains(LintingCodes.MissingLocalization.Id, output, StringComparison.Ordinal),
            () => Assert.Contains("'Tomorrow' has no entry", output, StringComparison.Ordinal),
            () => Assert.Contains("'Yesterday' has no entry", output, StringComparison.Ordinal),
            () => Assert.Contains(Path.Combine("contoso.widgets", "1.0.0", ".locali-hints.json") + ":3'", output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_read_a_referenced_project_from_the_assembly_its_build_wrote_where_its_reference_assembly_is_missing()
    {
        // Arrange — design-time builds keep their intermediate files apart from a build's, so the reference assembly the compiler is
        // handed was never written, and only the assembly the build wrote holds the type the lookup reads.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        directory.Write("Directory.Build.props", """
            <Project>
              <PropertyGroup Condition="'$(DesignTimeBuild)' == 'true'">
                <IntermediateOutputPath>$(MSBuildProjectDirectory)\obj\design\</IntermediateOutputPath>
              </PropertyGroup>
            </Project>
            """);
        var (library, application) = WriteReferencingProjects(directory);
        var report = Path.Combine(directory.Root, "report.json");

        var built = await DotnetRunner.RunAsync(directory.Root, token, "build", application);
        Assert.True(built.ExitCode == 0, built.Output);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning", "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains("'Tomorrow' has no entry", output, StringComparison.Ordinal),
            () => Assert.Contains("1 referenced project(s) were read from the assembly their build wrote", output, StringComparison.Ordinal),
            () => Assert.Equal([library], written.ReferencesReadFromBuiltAssembly, StringComparer.OrdinalIgnoreCase),
            () => Assert.Empty(written.ReferencesCompiledFromSource));
    }

    [Fact]
    public async Task Should_compile_a_referenced_project_from_source_where_no_assembly_of_its_build_is_on_disk()
    {
        // Arrange — the tree was never built, so only the referenced project's own compilation holds the type the lookup reads.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var (library, application) = WriteReferencingProjects(directory);
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning", "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains("'Tomorrow' has no entry", output, StringComparison.Ordinal),
            () => Assert.Contains("1 referenced project(s) were compiled from source", output, StringComparison.Ordinal),
            () => Assert.Equal([library], written.ReferencesCompiledFromSource, StringComparer.OrdinalIgnoreCase),
            () => Assert.Empty(written.ReferencesReadFromBuiltAssembly));
    }

    [Fact]
    public async Task Should_compile_the_reference_assembly_of_an_F_sharp_project_no_build_has_written()
    {
        // Arrange — the tree was never built, so only the reference assembly the SDK's F# compiler writes holds the type the lookup reads.
        // The run reads the folder holding both projects, since a run given the application reads no file beside its folder, and
        // its temporary files go to a folder of their own.
        using var directory = new TempDirectory();
        using var temporary = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var (library, _) = WriteApplicationReferencingFSharp(directory, "type Widget() = class end");
        var report = Path.Combine(directory.Root, "report.json");
        var environment = new Dictionary<string, string> { ["TMP"] = temporary.Root, ["TEMP"] = temporary.Root, ["TMPDIR"] = temporary.Root };

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(environment, token, "--path", directory.Root, "--severity", "warning", "--report", report);

        // Assert — the compiler wrote nothing beside the project, and nothing it wrote stays behind.
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains("'Tomorrow' has no entry", output, StringComparison.Ordinal),
            () => Assert.Equal([library], written.ReferencesCompiledFromSource, StringComparer.OrdinalIgnoreCase),
            () => Assert.Empty(written.LoadingBuildErrors),
            () => Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(library)!, "*.dll", SearchOption.AllDirectories)),
            () => Assert.Empty(Directory.GetDirectories(temporary.Root, "locali-*")));
    }

    [Fact]
    public async Task Should_leave_the_lookups_on_an_F_sharp_reference_unchecked_where_its_compiler_fails()
    {
        // Arrange — a build of the application fails on the library's error too, which the run, whose inputs may be out of date where
        // a build's aren't, leaves to the build.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var (library, application) = WriteApplicationReferencingFSharp(directory, "type Widget() = member _.Size = undefinedSize");
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning", "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.DoesNotContain(LintingCodes.LoadingBuildError.Id, output, StringComparison.Ordinal),
            () => Assert.Equal((1, 1), (written.Coverage.Lookups, written.Coverage.Unchecked)),
            () => Assert.Contains("notCompiled", written.Coverage.Reasons.Keys),
            () => Assert.DoesNotContain(library, written.ReferencesCompiledFromSource, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Should_leave_an_F_sharp_reference_uncompiled_where_an_assembly_it_references_was_never_built()
    {
        // Arrange — the library's compiler would be handed the core's assembly, which no build has written, so a build of the
        // application builds the core first, which the run can't; the lookup goes unchecked rather than reported.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var (library, application) = WriteApplicationReferencingFSharp(directory, "type Widget() = member _.Size = Contoso.Core.Sizes.Default", "namespace Contoso.Core; public static class Sizes { public const int Default = 1; }");
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning", "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.DoesNotContain(LintingCodes.LoadingBuildError.Id, output, StringComparison.Ordinal),
            () => Assert.Equal((1, 1), (written.Coverage.Lookups, written.Coverage.Unchecked)),
            () => Assert.Contains("notCompiled", written.Coverage.Reasons.Keys),
            () => Assert.DoesNotContain(library, written.ReferencesCompiledFromSource, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Should_read_an_F_sharp_reference_from_the_assembly_its_build_wrote_beside_a_reference_compiled_from_source()
    {
        // Arrange — the library and the core it references are built, and the core's output removed, so the application lacks the
        // core's assembly alone, which its compilation stands in for, and reads the library's from disk.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var (library, application) = WriteApplicationReferencingFSharp(directory, "type Widget() = member _.Size = Contoso.Core.Sizes.Default", "namespace Contoso.Core; public static class Sizes { public const int Default = 1; }");
        var built = await DotnetRunner.RunAsync(directory.Root, token, "build", library);
        Assert.True(built.ExitCode == 0, built.Output);
        var core = Path.Combine(directory.Root, "Core");
        Directory.Delete(Path.Combine(core, "bin"), recursive: true);
        Directory.Delete(Path.Combine(core, "obj"), recursive: true);
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning", "--report", report);

        // Assert — the library was never loaded into the run, so its compiler never ran.
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        Assert.Multiple(
            () => Assert.DoesNotContain(LintingCodes.LoadingBuildError.Id, output, StringComparison.Ordinal),
            () => Assert.Equal([Path.Combine(core, "Contoso.Core.csproj")], written.ReferencesCompiledFromSource, StringComparer.OrdinalIgnoreCase),
            () => Assert.DoesNotContain(library, written.ProjectsWithUnreadCode, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Should_name_the_project_of_a_built_reference_beyond_the_folder_the_run_reads_at_a_lookup_on_its_types()
    {
        // Arrange — the run reads the application's folder, and the assembly the library's build wrote beside it.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var (library, application) = WriteApplicationReferencingFSharp(directory, "type Widget() = class end");
        var built = await DotnetRunner.RunAsync(directory.Root, token, "build", library);
        Assert.True(built.ExitCode == 0, built.Output);
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        var (exitCode, _) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning", "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        var lookup = Assert.Single(written.Coverage.UncheckedLookups);
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.Equal(["unreadProject"], lookup.Reasons),
            () => Assert.Contains("'Contoso.Widgets.fsproj'", lookup.Explanation, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_leave_the_files_of_a_project_whose_formats_target_fails_unread_naming_its_error()
    {
        // Arrange — the project's build has Forma's GetLocaleFileFormats target, which fails, so it says none of its formats.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        directory.Write("Directory.Build.targets", """
            <Project>
              <Target Name="GetLocaleFileFormats">
                <Error Text="The formats can't be resolved." />
              </Target>
            </Project>
            """);
        directory.Write("Widget.cs", "namespace Scratch; public sealed class Widget;");
        directory.Write(Path.Combine(".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unreadable);
        var project = directory.Write("Scratch.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{typeof(IStringLocale).Assembly.Location}" />
              </ItemGroup>
            </Project>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", project, "--severity", "warning", "--verbose");

        // Assert — the build's error is the one diagnostic.
        var diagnostic = Assert.Single(output.Split('\n'), line => line.Contains(": warning ", StringComparison.Ordinal) || line.Contains(": error ", StringComparison.Ordinal));
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains($"warning {LintingCodes.LoadingBuildError.Id}: The build loading the project reported 'The formats can't be resolved.'", diagnostic, StringComparison.Ordinal),
            () => Assert.Contains("GetLocaleFileFormats target couldn't say its formats: The formats can't be resolved", output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_warn_of_a_json_locale_file_no_format_of_its_project_reads_unless_its_project_copies_it()
    {
        // Arrange — the project's build gives no format, so it embeds neither JSON file, and it copies one of them beside its output.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        directory.Write("Directory.Build.targets", """
            <Project>
              <Target Name="GetLocaleFileFormats" Returns="@(LocaleFileFormat)" />
            </Project>
            """);
        directory.Write("Widget.cs", "namespace Scratch; public sealed class Widget;");
        var unread = directory.Write(Path.Combine(".locales", "he.json"), LocalizationFileFakeData.Valid);
        var copied = directory.Write(Path.Combine(".locales", "Copied.he.json"), LocalizationFileFakeData.Valid);
        var project = directory.Write("Scratch.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{typeof(IStringLocale).Assembly.Location}" />
                <None Include=".locales/Copied.he.json" CopyToOutputDirectory="PreserveNewest" />
              </ItemGroup>
            </Project>
            """);

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(token, "--path", project, "--severity", "warning");

        // Assert
        var warning = Assert.Single(output.Split('\n'), line => line.Contains(LintingCodes.LocaleFileWithoutFormat.Id, StringComparison.Ordinal));
        Assert.Multiple(
            () => Assert.Contains(unread, warning, StringComparison.OrdinalIgnoreCase),
            () => Assert.DoesNotContain(copied, output, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Should_read_every_reference_of_a_Visual_Basic_project_its_compiler_is_handed_together()
    {
        // Arrange — the build hands the compiler every reference in one argument; only a project reading them all finds the core's
        // attribute declaring the JSON format its build gives, and reads its files through it.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        WriteJsonFormat(directory);
        directory.Write("Widget.vb", """
            Namespace Scratch
                Public NotInheritable Class Widget
                End Class
            End Namespace
            """);
        directory.Write(Path.Combine(".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unreadable);
        var project = directory.Write("Scratch.vbproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{typeof(IStringLocale).Assembly.Location}" />
              </ItemGroup>
            </Project>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", project, "--severity", "warning");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains(LintingCodes.InvalidJson.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_read_the_locale_files_of_an_F_sharp_project_through_the_formats_its_build_gives()
    {
        // Arrange — the run compiles no F#, so only a project whose build is asked for its formats, and whose references are read for
        // the core's attribute declaring JSON, reads its file through it.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        WriteJsonFormat(directory);
        directory.Write("Library.fs", """
            namespace Scratch

            type Widget() = class end
            """);
        directory.Write(Path.Combine(".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unreadable);
        var project = directory.Write("Scratch.fsproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <DisableImplicitFSharpCoreReference>true</DisableImplicitFSharpCoreReference>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Library.fs" />
                <Reference Include="Forma.Framework.Localization" HintPath="{typeof(IStringLocale).Assembly.Location}" />
              </ItemGroup>
            </Project>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", project, "--severity", "warning");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains(LintingCodes.InvalidJson.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_list_an_F_sharp_project_as_one_whose_code_went_unread()
    {
        // Arrange
        using var directory = new TempDirectory();
        directory.Write("Library.fs", """
            namespace Scratch

            type Widget() = class end
            """);
        var project = directory.Write("Scratch.fsproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <DisableImplicitFSharpCoreReference>true</DisableImplicitFSharpCoreReference>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Library.fs" />
              </ItemGroup>
            </Project>
            """);

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project, "--verbose");

        // Assert
        Assert.Contains($"{project}: its code went unread, so none of its lookups was found or checked.", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Should_leave_the_files_of_an_F_sharp_project_whose_build_fails_before_its_compiler_unread()
    {
        // Arrange — the project compiles against no runtime, so a build reaching its compiler would read its file through Forma's JSON.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        directory.Write("Directory.Build.targets", """
            <Project>
              <Target Name="FailBeforeCompiling" BeforeTargets="CoreCompile">
                <Error Text="The build fails before its compiler." />
              </Target>
            </Project>
            """);
        directory.Write("Library.fs", """
            namespace Scratch

            type Widget() = class end
            """);
        directory.Write(Path.Combine(".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unreadable);
        var project = directory.Write("Scratch.fsproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <DisableImplicitFSharpCoreReference>true</DisableImplicitFSharpCoreReference>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Library.fs" />
              </ItemGroup>
            </Project>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", project, "--severity", "warning");

        // Assert — the build's error is the one diagnostic.
        var diagnostic = Assert.Single(output.Split('\n'), line => line.Contains(": warning ", StringComparison.Ordinal) || line.Contains(": error ", StringComparison.Ordinal));
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains($"warning {LintingCodes.LoadingBuildError.Id}: The build loading the project reported 'The build fails before its compiler.'", diagnostic, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_read_a_reference_the_compiler_is_handed_under_an_alias()
    {
        // Arrange — only a project reading the core under its alias finds the core's attribute declaring the JSON format its build
        // gives, and reads its files through it.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        WriteJsonFormat(directory);
        directory.Write("Widget.cs", "namespace Scratch; public sealed class Widget;");
        directory.Write(Path.Combine(".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.Unreadable);
        var project = directory.Write("Scratch.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{typeof(IStringLocale).Assembly.Location}" Aliases="FormaCore" />
              </ItemGroup>
            </Project>
            """);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", project, "--severity", "warning");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains(LintingCodes.InvalidJson.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_report_a_project_referencing_packages_that_was_never_restored()
    {
        // Arrange — the package is never fetched, so the project's assets file is never written.
        using var directory = new TempDirectory();
        var project = directory.Write("Contoso.App.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Contoso.Widgets" Version="1.0.0" />
              </ItemGroup>
            </Project>
            """);
        directory.Write("Widget.cs", "namespace Contoso.App; public sealed class Widget;");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(TestContext.Current.CancellationToken, "--path", project);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains(LintingCodes.NotRestored.Id, output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_say_a_project_takes_a_package_of_the_runtimes_core_at_another_version_without_failing_the_run()
    {
        // Arrange
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var application = await RestoreApplicationOnPackagedCoreAsync(directory, token);
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        var entry = Assert.Single(written.RuntimeCompatibility);
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.Contains($"1 project(s) take 9.9.9 of {LocalizationRuntime.PackageId} while Locali targets {LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId)} of it", output, StringComparison.Ordinal),
            () => Assert.Equal(application, entry.Project, ignoreCase: true),
            () => Assert.Equal(("package", "9.9.9", "mismatched", "partial"), (entry.Source, entry.Version, entry.Status, entry.Analysis)));
    }

    [Fact]
    public async Task Should_say_a_project_takes_another_package_of_the_runtime_at_another_version_without_failing_the_run()
    {
        // Arrange — the core is the version Locali targets, and the JSON format beside it is not.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var core = LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId);
        var application = await RestoreApplicationOnPackagedCoreAsync(directory, token, core, "9.9.9");
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        var entry = Assert.Single(written.RuntimeCompatibility);
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.Contains($"1 project(s) take 9.9.9 of {JsonPackageId} while Locali targets {LocalizationRuntime.TargetVersionOf(JsonPackageId)} of it", output, StringComparison.Ordinal),
            () => Assert.DoesNotContain($"of {LocalizationRuntime.PackageId} while", output, StringComparison.Ordinal),
            () => Assert.Equal(("package", core, "mismatched", "partial"), (entry.Source, entry.Version, entry.Status, entry.Analysis)),
            () => Assert.Equal(
                [(LocalizationRuntime.PackageId, "package", core, "matched"), (JsonPackageId, "package", "9.9.9", "mismatched")],
                entry.Packages.Select(package => (package.Package, package.Source, package.Version, package.Status))));
    }

    [Fact]
    public async Task Should_hold_another_package_of_the_runtime_to_the_version_Locali_targets_where_the_run_requires_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var application = await RestoreApplicationOnPackagedCoreAsync(directory, token, LocalizationRuntime.TargetVersionOf(LocalizationRuntime.PackageId), "9.9.9");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--strict-runtime");

        // Assert
        var mismatches = output.Split('\n').Where(line => line.Contains(LintingCodes.RuntimeVersionMismatch.Id, StringComparison.Ordinal)).ToArray();
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains($"The project takes '9.9.9' of '{JsonPackageId}'", Assert.Single(mismatches), StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_hold_what_a_project_on_another_version_of_the_runtime_may_define_inconclusive_without_failing_the_run()
    {
        // Arrange — the project's runtime, an earlier one reading JSON alone, may define '$fallback', which Locali's does not.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var application = await RestoreApplicationOnPackagedCoreAsync(directory, token, "1.0.0-preview.31");
        directory.Write(Path.Combine("App", ".locales", LocalizationFileFakeData.HebrewName), LocalizationFileFakeData.WithLocalizationEntry("$fallback", "en"));
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        var entry = Assert.Single(written.RuntimeCompatibility);
        Assert.Multiple(
            () => Assert.Equal(0, exitCode),
            () => Assert.Contains("1 finding(s) were inconclusive", output, StringComparison.Ordinal),
            () => Assert.Equal(1, written.InconclusiveCount),
            () => Assert.Equal([LintingCodes.ReservedShapedKey.Id], entry.Inconclusive.Select(finding => finding.Code)));
    }

    [Fact]
    public async Task Should_hold_a_package_of_the_runtimes_core_to_the_version_Locali_targets_where_the_run_requires_it()
    {
        // Arrange
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var application = await RestoreApplicationOnPackagedCoreAsync(directory, token);

        // Act
        var (exitCode, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--strict-runtime");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(1, exitCode),
            () => Assert.Contains($"{LintingCodes.RuntimeVersionMismatch.Id}: The project takes '9.9.9'", output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_list_a_project_taking_the_runtimes_core_from_its_source_as_unverified()
    {
        // Arrange — the library references the core's project, at the version Locali targets, and the application reaches it through the library.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        WriteScratchCore(directory, LocalizationRuntime.Version);
        var library = directory.Write(Path.Combine("Library", "Contoso.Widgets.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Core\Forma.Framework.Localization.csproj" />
              </ItemGroup>
            </Project>
            """);
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Library\Contoso.Widgets.csproj" />
              </ItemGroup>
            </Project>
            """);
        var solution = directory.Write("Contoso.slnx", """
            <Solution>
              <Project Path="Core/Forma.Framework.Localization.csproj" />
              <Project Path="Library/Contoso.Widgets.csproj" />
              <Project Path="App/Contoso.App.csproj" />
            </Solution>
            """);
        var report = Path.Combine(directory.Root, "report.json");

        var restored = await DotnetRunner.RunAsync(directory.Root, token, "restore", solution);
        Assert.True(restored.ExitCode == 0, restored.Output);

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(token, "--path", solution, "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        Assert.Multiple(
            () => Assert.Equal([application, library], written.RuntimeCompatibility.Select(entry => entry.Project), StringComparer.OrdinalIgnoreCase),
            () => Assert.All(written.RuntimeCompatibility, entry => Assert.Equal(("project", LocalizationRuntime.Version, "unverified", "full"), (entry.Source, entry.Version, entry.Status, entry.Analysis))),
            () => Assert.Contains("2 project(s) compile against a build of Forma's localization runtime Locali cannot hold to", output, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Should_list_a_project_referencing_the_runtimes_core_as_an_assembly_as_unverified()
    {
        // Arrange
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var project = directory.Write("Contoso.App.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{typeof(IStringLocale).Assembly.Location}" />
              </ItemGroup>
            </Project>
            """);
        var report = Path.Combine(directory.Root, "report.json");

        // Act
        await LocaliToolRunner.RunAsync(token, "--path", project, "--report", report);

        // Assert
        var written = LintReportTestReader.Read(await File.ReadAllTextAsync(report, token));
        var entry = Assert.Single(written.RuntimeCompatibility);
        Assert.Multiple(
            () => Assert.Equal(project, entry.Project, ignoreCase: true),
            () => Assert.Equal(("assembly", LocalizationRuntime.SourceVersion, "unverified"), (entry.Source, entry.Version, entry.Status)));
    }

    [Fact]
    public async Task Should_load_a_backend_whose_dependencies_its_build_runs_from_a_shared_framework_and_from_beside_it()
    {
        // Arrange — the backend reaches an assembly only ASP.NET Core's shared framework holds, and a helper the application's build
        // copies beside it that its compiler never reads; only a backend that loads reads the file and finds its bad line.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var core = typeof(IStringLocale).Assembly.Location;
        WriteLocaleFileFormat(directory, ".loc", "Contoso.Backend.LineFormat");
        directory.Write(Path.Combine("Helpers", "Contoso.Helpers.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Helpers", "Helper.cs"), "namespace Contoso.Helpers; public static class Helper { public static int Size => 1; }");
        var backendProject = directory.Write(Path.Combine("Backend", "Contoso.Backend.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <FrameworkReference Include="Microsoft.AspNetCore.App" />
                <Reference Include="Forma.Framework.Localization" HintPath="{core}" />
                <ProjectReference Include="..\Helpers\Contoso.Helpers.csproj" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Backend", "LineFormat.cs"), LineBackendSource("_ = new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions(); _ = Contoso.Helpers.Helper.Size;"));
        var built = await DotnetRunner.RunAsync(directory.Root, token, "build", backendProject);
        Assert.True(built.ExitCode == 0, built.Output);
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <FrameworkReference Include="Microsoft.AspNetCore.App" />
                <Reference Include="Forma.Framework.Localization" HintPath="{core}" />
                <Reference Include="Contoso.Backend" HintPath="{Path.Combine(directory.Root, "Backend", "bin", "Debug", "net11.0", "Contoso.Backend.dll")}" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("App", "Widget.cs"), "namespace Contoso.App; public sealed class Widget;");
        directory.Write(Path.Combine("App", ".locales", "he.loc"), "not a line");
        var restored = await DotnetRunner.RunAsync(directory.Root, token, "restore", application);
        Assert.True(restored.ExitCode == 0, restored.Output);

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning");

        // Assert
        Assert.Contains("is not a name=value line", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Should_load_a_backend_whose_dependency_the_build_takes_from_a_shared_framework_over_a_package_holding_an_older_one()
    {
        // Arrange — the application references a package holding an older assembly of a name ASP.NET Core's shared framework holds,
        // which the build drops for the framework's; only a backend that loads the framework's reads the file and finds its bad line.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var core = typeof(IStringLocale).Assembly.Location;
        WriteLocaleFileFormat(directory, ".loc", "Contoso.Backend.LineFormat");
        Directory.CreateDirectory(Path.Combine(directory.Root, "feed"));
        directory.Write("nuget.config", """
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="feed" />
              </packageSources>
            </configuration>
            """);
        directory.Write("Directory.Build.props", """
            <Project>
              <PropertyGroup>
                <RestorePackagesPath>$(MSBuildThisFileDirectory)packages</RestorePackagesPath>
              </PropertyGroup>
            </Project>
            """);
        var package = directory.Write(Path.Combine("Older", "Microsoft.Extensions.Caching.Memory.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <Version>1.0.0</Version>
              </PropertyGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Older", "Placeholder.cs"), "namespace Microsoft.Extensions.Caching.Memory; public sealed class Placeholder;");
        var packed = await DotnetRunner.RunAsync(directory.Root, token, "pack", package, "--output", "feed");
        Assert.True(packed.ExitCode == 0, packed.Output);
        var backendProject = directory.Write(Path.Combine("Backend", "Contoso.Backend.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <FrameworkReference Include="Microsoft.AspNetCore.App" />
                <Reference Include="Forma.Framework.Localization" HintPath="{core}" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Backend", "LineFormat.cs"), LineBackendSource("_ = new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions();"));
        var built = await DotnetRunner.RunAsync(directory.Root, token, "build", backendProject);
        Assert.True(built.ExitCode == 0, built.Output);
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <RestoreEnablePackagePruning>false</RestoreEnablePackagePruning>
              </PropertyGroup>
              <ItemGroup>
                <FrameworkReference Include="Microsoft.AspNetCore.App" />
                <PackageReference Include="Microsoft.Extensions.Caching.Memory" Version="1.0.0" />
                <Reference Include="Forma.Framework.Localization" HintPath="{core}" />
                <Reference Include="Contoso.Backend" HintPath="{Path.Combine(directory.Root, "Backend", "bin", "Debug", "net11.0", "Contoso.Backend.dll")}" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("App", "Widget.cs"), "namespace Contoso.App; public sealed class Widget;");
        directory.Write(Path.Combine("App", ".locales", "he.loc"), "not a line");
        var restored = await DotnetRunner.RunAsync(directory.Root, token, "restore", application);
        Assert.True(restored.ExitCode == 0, restored.Output);

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning");

        // Assert
        Assert.Contains("is not a name=value line", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Should_load_a_backend_whose_dependency_a_package_holds_for_this_platform_from_the_platforms_file()
    {
        // Arrange — the package's portable assembly throws where its file for this platform doesn't, as a build running here takes
        // the platform's; only a backend that loads reads the file and finds its bad line.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var core = typeof(IStringLocale).Assembly.Location;
        WriteLocaleFileFormat(directory, ".loc", "Contoso.Backend.LineFormat");
        Directory.CreateDirectory(Path.Combine(directory.Root, "feed"));
        directory.Write("nuget.config", """
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="feed" />
              </packageSources>
            </configuration>
            """);
        directory.Write("Directory.Build.props", """
            <Project>
              <PropertyGroup>
                <RestorePackagesPath>$(MSBuildThisFileDirectory)packages</RestorePackagesPath>
              </PropertyGroup>
            </Project>
            """);
        var platformProject = directory.Write(Path.Combine("ForPlatform", "Contoso.Platform.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);
        directory.Write(Path.Combine("ForPlatform", "Probe.cs"), "namespace Contoso.Platform; public static class Probe { public static int Size => 1; }");
        var platformBuilt = await DotnetRunner.RunAsync(directory.Root, token, "build", platformProject, "--output", Path.Combine(directory.Root, "platform-output"));
        Assert.True(platformBuilt.ExitCode == 0, platformBuilt.Output);
        var package = directory.Write(Path.Combine("Portable", "Contoso.Platform.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <Version>1.0.0</Version>
              </PropertyGroup>
              <ItemGroup>
                <None Include="..\platform-output\Contoso.Platform.dll" Pack="true" PackagePath="runtimes/{RuntimeInformation.RuntimeIdentifier}/lib/net11.0/" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Portable", "Probe.cs"), "namespace Contoso.Platform; public static class Probe { public static int Size => throw new System.PlatformNotSupportedException(); }");
        var packed = await DotnetRunner.RunAsync(directory.Root, token, "pack", package, "--output", "feed");
        Assert.True(packed.ExitCode == 0, packed.Output);
        var backendProject = directory.Write(Path.Combine("Backend", "Contoso.Backend.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Contoso.Platform" Version="1.0.0" />
                <Reference Include="Forma.Framework.Localization" HintPath="{core}" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Backend", "LineFormat.cs"), LineBackendSource("_ = Contoso.Platform.Probe.Size;"));
        var built = await DotnetRunner.RunAsync(directory.Root, token, "build", backendProject);
        Assert.True(built.ExitCode == 0, built.Output);
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Contoso.Platform" Version="1.0.0" />
                <Reference Include="Forma.Framework.Localization" HintPath="{core}" />
                <Reference Include="Contoso.Backend" HintPath="{Path.Combine(directory.Root, "Backend", "bin", "Debug", "net11.0", "Contoso.Backend.dll")}" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("App", "Widget.cs"), "namespace Contoso.App; public sealed class Widget;");
        directory.Write(Path.Combine("App", ".locales", "he.loc"), "not a line");
        var restored = await DotnetRunner.RunAsync(directory.Root, token, "restore", application);
        Assert.True(restored.ExitCode == 0, restored.Output);

        // Act
        var (_, output) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning");

        // Assert
        Assert.Contains("is not a name=value line", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Should_read_the_entry_an_application_reads_through_its_backend_and_report_it_missing_until_it_is_restored()
    {
        // Arrange — the backend declares its format in its project file, Forma's build embeds the application's line file through it, and
        // the application prints what its runtime answers a lookup with.
        using var directory = new TempDirectory();
        var token = TestContext.Current.CancellationToken;
        var core = typeof(IStringLocale).Assembly.Location;
        var coreDirectory = Path.GetDirectoryName(core)!;
        directory.Write("Directory.Build.targets", $"""
            <Project>
              <Import Project="{FormaLocalizationTargets}" />
            </Project>
            """);
        directory.Write(Path.Combine("Backend", "Contoso.Backend.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{core}" />
                <LocaleFileFormat Include=".loc" Marker="^\$localization=" ImplementationType="Contoso.Backend.LineFormat" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Backend", "LineFormat.cs"), LocaleBackendTestFactory.LineBackend(isDeclaredInSource: false));
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <FrameworkReference Include="Microsoft.AspNetCore.App" />
                <Reference Include="Forma.Framework.Localization" HintPath="{core}" />
                <Reference Include="Forma.Framework.Localization.Runtime" HintPath="{typeof(ServiceCollectionExtensions).Assembly.Location}" />
                <Reference Include="Forma.Framework.Culture" HintPath="{Path.Combine(coreDirectory, "Forma.Framework.Culture.dll")}" />
                <Reference Include="Forma.Framework.Events" HintPath="{Path.Combine(coreDirectory, "Forma.Framework.Events.dll")}" />
                <ProjectReference Include="..\Backend\Contoso.Backend.csproj" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("App", "Widget.cs"), """
            using Forma.Framework.Localization;

            namespace Contoso.App;

            public sealed class Widget(IStringLocale<Widget> locale)
            {
                public string Title => locale["Tomorrow"];
            }
            """);
        directory.Write(Path.Combine("App", "Program.cs"), """
            using System.Globalization;
            using Forma.Framework.Localization;
            using Forma.Framework.Localization.Runtime;
            using Microsoft.Extensions.DependencyInjection;

            using var services = new ServiceCollection().AddFormaLocalization().BuildServiceProvider();
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("he");
            var widget = new Contoso.App.Widget(services.GetRequiredService<IStringLocale<Contoso.App.Widget>>());
            System.Console.WriteLine($"Tomorrow reads {widget.Title}");
            """);
        var answered = $"$localization=SchemaVersion: {LocalizationSchema.CurrentVersion}; Culture: he;\nToday=Hayom\nTomorrow=Machar";
        var file = directory.Write(Path.Combine("App", ".locales", "Widget.he.loc"), answered);

        // Act
        var ran = await DotnetRunner.RunAsync(directory.Root, token, "run", "--project", application);
        var (readExitCode, read) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning");
        await File.WriteAllTextAsync(file, answered.Replace("\nTomorrow=Machar", string.Empty, StringComparison.Ordinal), token);
        var (removedExitCode, removed) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning");
        await File.WriteAllTextAsync(file, answered, token);
        var (restoredExitCode, restored) = await LocaliToolRunner.RunAsync(token, "--path", application, "--severity", "warning");

        // Assert
        Assert.Multiple(
            () => Assert.True(ran.ExitCode == 0 && ran.Output.Contains("Tomorrow reads Machar", StringComparison.Ordinal), ran.Output),
            () => Assert.True(readExitCode == 0 && read.Contains("no diagnostics", StringComparison.Ordinal), read),
            () => Assert.True(removedExitCode == 1 && removed.Contains($"{LintingCodes.MissingLocalization.Id}: 'Tomorrow' has no entry in", StringComparison.Ordinal), removed),
            () => Assert.True(restoredExitCode == 0 && restored.Contains("no diagnostics", StringComparison.Ordinal), restored));
    }
    // A backend reading files of name=value lines, whose constructor runs the statements given.
    private static string LineBackendSource(string constructor) => $$"""
        using System.IO;
        using Forma.Framework.Localization.Files;

        [assembly: LocaleFileFormat(typeof(Contoso.Backend.LineFormat), ".loc")]

        namespace Contoso.Backend;

        public sealed class LineFormat : ILocaleFileFormat, ILocaleFileInspector
        {
            public LineFormat()
            {
                {{constructor}}
            }

            public string Extension => ".loc";

            public LocaleFile Read(Stream stream, string fileName, string cultureName)
                => throw new LocaleFileException($"'{fileName}' is not a line file.");

            public LocaleFileInspection Inspect(Stream stream, string fileName, string? cultureName)
            {
                var span = new LocaleFileSpan(new LocaleFilePosition(1, 1), new LocaleFilePosition(1, 2));
                var finding = new LocaleFileFinding("LINE001", LocaleFileFindingKind.Unreadable, true, $"Line 1 of '{fileName}' is not a name=value line.", span);

                return new LocaleFileInspection([], [finding], false, LocaleFileAcceptance.Refused, null);
            }
        }
        """;

    // An application restored against a core of its own, packed at a version no release of Locali targets, 9.9.9 unless another is
    // given, which stands in for a release of the runtime's; where a version of the JSON format is given, a package of its own at that
    // version stands in for the runtime's beside it.
    private static async Task<string> RestoreApplicationOnPackagedCoreAsync(TempDirectory directory, CancellationToken token, string version = "9.9.9", string? jsonVersion = null)
    {
        Directory.CreateDirectory(Path.Combine(directory.Root, "feed"));
        directory.Write("nuget.config", """
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="feed" />
              </packageSources>
            </configuration>
            """);
        List<string> packages = [WriteScratchCore(directory, version)];
        var references = $"""<PackageReference Include="{LocalizationRuntime.PackageId}" Version="{version}" />""";
        if (jsonVersion is not null)
        {
            packages.Add(WriteScratchPackage(directory, "Json", JsonPackageId, "Forma.Framework.Localization.Json", jsonVersion));
            references += $"""<PackageReference Include="{JsonPackageId}" Version="{jsonVersion}" />""";
        }

        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <RestorePackagesPath>$(MSBuildThisFileDirectory)..\packages</RestorePackagesPath>
              </PropertyGroup>
              <ItemGroup>
                {references}
              </ItemGroup>
            </Project>
            """);

        foreach (var package in packages)
        {
            var packed = await DotnetRunner.RunAsync(directory.Root, token, "pack", package, "--output", "feed");
            Assert.True(packed.ExitCode == 0, packed.Output);
        }

        var restored = await DotnetRunner.RunAsync(directory.Root, token, "restore", application);
        Assert.True(restored.ExitCode == 0, restored.Output);

        return application;
    }

    // A core of its own, at the version given, stands in for the runtime's.
    private static string WriteScratchCore(TempDirectory directory, string version)
        => WriteScratchPackage(directory, "Core", LocalizationRuntime.PackageId, "Forma.Framework.Localization", version);

    // A package of its own, at the version given, stands in for the runtime's package of that id, its assembly named as the runtime's is.
    private static string WriteScratchPackage(TempDirectory directory, string folder, string packageId, string assemblyName, string version)
        => directory.Write(Path.Combine(folder, $"{assemblyName}.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <PackageId>{packageId}</PackageId>
                <Version>{version}</Version>
              </PropertyGroup>
            </Project>
            """);

    // An application reads its locale through a property of a base type a referenced project declares, which its configuration hints at.
    private static (string Library, string Application) WriteReferencingProjects(TempDirectory directory)
    {
        WriteJsonFormat(directory);
        var localization = typeof(IStringLocale).Assembly.Location;
        var library = directory.Write(Path.Combine("Library", "Contoso.Widgets.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="Forma.Framework.Localization" HintPath="{localization}" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("Library", "Component.cs"), """
            namespace Contoso.Widgets;

            using System;

            using Forma.Framework.Localization;

            public abstract class Component
            {
                protected virtual Type LocaleSourceType => GetType();

                protected IStringLocale L => null!;
            }
            """);
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Library\Contoso.Widgets.csproj" />
                <Reference Include="Forma.Framework.Localization" HintPath="{localization}" />
                <EmbeddedResource Include=".locales\Widget.he.json" WithCulture="false" LogicalName="Contoso.App/.locales/Widget.he.json" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("App", "Widget.cs"), """
            namespace Contoso.App;

            public sealed class Widget : Contoso.Widgets.Component
            {
                public string Show() => L["Tomorrow"].Value;
            }
            """);
        directory.Write(Path.Combine("App", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        directory.Write(Path.Combine("App", ".locali.json"), """
            {
              "hints": {
                "localeMembers": [
                  { "assembly": "Contoso.Widgets", "type": "Contoso.Widgets.Component", "member": "L", "typeMember": "LocaleSourceType" }
                ]
              }
            }
            """);

        return (Path.GetFullPath(library), application);
    }

    // The F# library Contoso.Widgets, declaring the Widget given, with a Hebrew file for it lacking 'Tomorrow', and the application
    // Contoso.App, whose Page looks 'Tomorrow' up for Widget. The library takes the SDK's FSharp.Core, so the tree needs no restore, and
    // Forma's localization core, as a library localizing its types does. Where the source of the C# library Contoso.Core is given, the
    // library references it, and so does the application, as the restore of a build would add it.
    private static (string Library, string Application) WriteApplicationReferencingFSharp(TempDirectory directory, string widget, string? core = null)
    {
        WriteJsonFormat(directory);
        var localization = typeof(IStringLocale).Assembly.Location;
        if (core is not null)
        {
            directory.Write(Path.Combine("Core", "Sizes.cs"), core);
            directory.Write(Path.Combine("Core", "Contoso.Core.csproj"), """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>net11.0</TargetFramework>
                  </PropertyGroup>
                </Project>
                """);
        }

        directory.Write(Path.Combine("Library", "Widget.fs"), $"""
            namespace Contoso.Widgets

            {widget}
            """);
        directory.Write(Path.Combine("Library", ".locales", "Widget.he.json"), LocalizationFileFakeData.Valid);
        var library = directory.Write(Path.Combine("Library", "Contoso.Widgets.fsproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
                <DisableImplicitFSharpCoreReference>true</DisableImplicitFSharpCoreReference>
              </PropertyGroup>
              <ItemGroup>
                <Compile Include="Widget.fs" />
                <Reference Include="FSharp.Core" HintPath="$(MSBuildToolsPath)/FSharp/FSharp.Core.dll" />
                <Reference Include="Forma.Framework.Localization" HintPath="{localization}" />
                <EmbeddedResource Include=".locales\Widget.he.json" WithCulture="false" LogicalName="Contoso.Widgets/.locales/Widget.he.json" />
                {(core is null ? string.Empty : """<ProjectReference Include="..\Core\Contoso.Core.csproj" />""")}
              </ItemGroup>
            </Project>
            """);
        var application = directory.Write(Path.Combine("App", "Contoso.App.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="..\Library\Contoso.Widgets.fsproj" />
                {(core is null ? string.Empty : """<ProjectReference Include="..\Core\Contoso.Core.csproj" />""")}
                <Reference Include="Forma.Framework.Localization" HintPath="{localization}" />
              </ItemGroup>
            </Project>
            """);
        directory.Write(Path.Combine("App", "Page.cs"), """
            namespace Contoso.App;

            using Forma.Framework.Localization;

            public sealed class Page(IStringLocale<Contoso.Widgets.Widget> locale)
            {
                public string Show() => locale["Tomorrow"].Value;
            }
            """);

        return (Path.GetFullPath(library), application);
    }

    // Forma's targets answer GetLocaleFileFormats with a project's formats; this stands in for them in every project of the folder,
    // giving the format named and a reference to the assembly declaring it where one is given.
    private static void WriteLocaleFileFormat(TempDirectory directory, string extension, string implementationType, string? declaringAssembly = null)
        => directory.Write("Directory.Build.targets", $"""
            <Project>
              <ItemGroup>
                <LocaleFileFormat Include="{extension}" ImplementationType="{implementationType}" />
                {(declaringAssembly is null ? string.Empty : $"<Reference Include=\"{Path.GetFileNameWithoutExtension(declaringAssembly)}\" HintPath=\"{declaringAssembly}\" />")}
              </ItemGroup>
              <Target Name="GetLocaleFileFormats" Returns="@(LocaleFileFormat)" />
            </Project>
            """);

    // The JSON format the tool carries, as a build referencing Forma's JSON package gives it.
    private static void WriteJsonFormat(TempDirectory directory)
        => WriteLocaleFileFormat(directory, ".json", typeof(JsonLocaleFileFormat).FullName!, typeof(JsonLocaleFileFormat).Assembly.Location);

    private static string Write(TempDirectory directory)
    {
        directory.Write("Widget.cs", "namespace Scratch; public sealed class Widget;");
        directory.Write(Path.Combine("Shipped", ".locales", "he.json"), LocalizationFileFakeData.Valid);

        return directory.Write("Scratch.csproj", Project);
    }
}
