namespace Forma.Locali.Tests.Rules.Projects;

using Forma.Locali.Projects;
using Forma.Locali.Rules.Projects;

using Microsoft.CodeAnalysis;

public sealed class LateAdapterRegistrationCheckerTests
{
    private const string Adapter = "Forma.Framework.Localization.StringLocalizerAdapter.ServiceCollectionExtensions.AddFormaStringLocalizerAdapter";

    [Fact]
    public void Should_report_the_adapter_registered_after_Microsofts_localization_on_the_same_collection_at_its_call()
    {
        // Arrange
        var project = Project($$"""
                public static void Register(IServiceCollection services)
                {
                    services.AddLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostic = Assert.Single(Check(project));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.LateAdapterRegistration, diagnostic.Code),
            () => Assert.Equal(Line(project, Adapter), diagnostic.Line),
            () => Assert.Contains("registered after 'AddLocalization' on the same service collection", diagnostic.Message, StringComparison.Ordinal));
    }

    [Fact]
    public void Should_report_the_adapter_chained_on_Microsofts_localization()
    {
        // Arrange
        var project = Project($$"""
                public static void Register(IServiceCollection services) => {{Adapter}}(services.AddLocalization());
            """);

        // Act
        var diagnostic = Assert.Single(Check(project));

        // Assert
        Assert.Contains("registered after 'AddLocalization'", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_report_the_adapter_registered_after_view_localization_on_an_MVC_builder_of_the_same_collection()
    {
        // Arrange
        var project = Project($$"""
                public static void Register(IServiceCollection services)
                {
                    services.AddControllersWithViews().AddViewLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostic = Assert.Single(Check(project));

        // Assert
        Assert.Contains("registered after 'AddViewLocalization'", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Should_report_the_adapter_registered_after_Microsofts_localization_in_Visual_Basic()
    {
        // Arrange — the library declares Microsoft's localization and Forma's adapter for the project to call.
        var library = Library("""=> services;""");
        var compilation = CompilationTestFactory.ReferencedVisualBasic("""
            Imports Microsoft.Extensions.DependencyInjection
            Imports Forma.Framework.Localization.StringLocalizerAdapter

            Namespace Scratch
                Public Module Host
                    Public Sub Register(services As IServiceCollection)
                        services.AddLocalization()
                        services.AddFormaStringLocalizerAdapter()
                    End Sub
                End Module
            End Namespace
            """).AddReferences(CompilationTestFactory.MetadataOf(library.Compilation!));
        var project = new LoadedProject("Scratch.vbproj", compilation, false, false);

        // Act
        var diagnostic = Assert.Single(Check(project, [project, library]));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(LintingCodes.LateAdapterRegistration, diagnostic.Code),
            () => Assert.Equal(Line(project, "AddFormaStringLocalizerAdapter"), diagnostic.Line));
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_before_Microsofts_localization()
    {
        // Arrange
        var project = Project($$"""
                public static void Register(IServiceCollection services)
                {
                    {{Adapter}}(services);
                    services.AddLocalization();
                }
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_second_adapter_call_after_Microsofts_localization_where_one_runs_before_it()
    {
        // Arrange — the first call registers the adapter, and the second registers nothing in its place.
        var project = Project($$"""
                public static void Register(IServiceCollection services)
                {
                    {{Adapter}}(services);
                    services.AddLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_in_another_method_than_Microsofts_localization()
    {
        // Arrange — which method runs first turns on code the rule doesn't follow.
        var project = Project($$"""
                public static void RegisterMicrosoft(IServiceCollection services) => services.AddLocalization();

                public static void RegisterForma(IServiceCollection services) => {{Adapter}}(services);
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_after_Microsofts_localization_where_another_of_the_projects_calls_may_register_it_first()
    {
        // Arrange — the helper's call registers the adapter first wherever the helper runs before Microsoft's localization.
        var project = Project($$"""
                public static void Register(IServiceCollection services)
                {
                    AddBilling(services);
                    services.AddLocalization();
                    {{Adapter}}(services);
                }

                private static void AddBilling(IServiceCollection services) => {{Adapter}}(services);
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_after_Microsofts_localization_where_a_referenced_project_may_register_it_first()
    {
        // Arrange — the library's helper registers the adapter first, and the application calls it before Microsoft's localization.
        var library = Library();
        var project = Project(
            "Contoso.Billing.Web",
            [CompilationTestFactory.MetadataOf(library.Compilation!)],
            string.Empty,
            $$"""
                public static void Register(IServiceCollection services)
                {
                    Contoso.Billing.Registration.AddBilling(services);
                    services.AddLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostics = Check(project, [project, library]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_report_the_adapter_registered_after_Microsofts_localization_whatever_a_project_it_does_not_reference_registers()
    {
        // Arrange — the library's helper runs in no application of this project's.
        var library = Library();
        var project = Project($$"""
                public static void Register(IServiceCollection services)
                {
                    services.AddLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostic = Assert.Single(Check(project, [project, library]));

        // Assert
        Assert.Equal(LintingCodes.LateAdapterRegistration, diagnostic.Code);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_a_library_registers_after_Microsofts_localization_where_an_application_running_it_registers_it_first()
    {
        // Arrange — the application's call registers the adapter before the library's helper runs.
        var library = Library("""
                    {
                        services.AddLocalization();
                        return {{Adapter}}(services);
                    }
            """);
        var application = Project(
            "Contoso.Billing.Web",
            [CompilationTestFactory.MetadataOf(library.Compilation!)],
            string.Empty,
            $$"""
                public static void Register(IServiceCollection services)
                {
                    {{Adapter}}(services);
                    Contoso.Billing.Registration.AddBilling(services);
                }
            """);

        // Act
        var diagnostics = Check(library, [application, library]);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_after_a_call_of_Microsofts_that_may_not_run()
    {
        // Arrange
        var project = Project($$"""
                public static void Register(IServiceCollection services, bool localizesViews)
                {
                    if (localizesViews)
                        services.AddLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_after_a_call_removing_what_Microsofts_localization_registered()
    {
        // Arrange
        var project = Project($$"""
                public static void Register(IServiceCollection services)
                {
                    services.AddLocalization();
                    Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.RemoveAll<Microsoft.Extensions.Localization.IStringLocalizerFactory>(services);
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_after_a_call_of_Microsofts_that_registers_no_localizer()
    {
        // Arrange — configuring request localization registers its options alone.
        var project = Project("Scratch", [], StringLocalizerFakeData.Declarations + """
            namespace Microsoft.Extensions.DependencyInjection
            {
                public static class RequestLocalizationServiceCollectionExtensions
                {
                    public static IServiceCollection AddRequestLocalization(this IServiceCollection services) => services;
                }
            }

            """, $$"""
                public static void Register(IServiceCollection services)
                {
                    services.AddRequestLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_after_a_call_of_the_applications_own_named_like_Microsofts_localization()
    {
        // Arrange — the application's extension sits in Microsoft's namespace, and which of its calls runs first is the helper's own.
        var project = Project("Scratch", [], StringLocalizerFakeData.Declarations + """
            namespace Microsoft.Extensions.DependencyInjection
            {
                public static class ContosoServiceCollectionExtensions
                {
                    public static IServiceCollection AddContosoLocalization(this IServiceCollection services) => services.AddLocalization();
                }
            }

            """, $$"""
                public static void Register(IServiceCollection services)
                {
                    services.AddContosoLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_on_another_collection()
    {
        // Arrange
        var project = Project($$"""
                public static void Register(IServiceCollection services, IServiceCollection others)
                {
                    others.AddLocalization();
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_the_adapter_registered_after_a_call_configuring_request_localization()
    {
        // Arrange — configuring the request's culture registers nothing.
        var project = Project($$"""
                public static void Configure(IServiceCollection services, Microsoft.AspNetCore.Builder.IApplicationBuilder app)
                {
                    Microsoft.AspNetCore.Builder.ApplicationBuilderExtensions.UseRequestLocalization(app);
                    {{Adapter}}(services);
                }
            """);

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Should_leave_alone_a_test_project()
    {
        // Arrange
        var project = Project($$"""
                public static void Register(IServiceCollection services)
                {
                    services.AddLocalization();
                    {{Adapter}}(services);
                }
            """) with { IsTestProject = true };

        // Act
        var diagnostics = Check(project);

        // Assert
        Assert.Empty(diagnostics);
    }

    // A project whose host class holds the members given, compiled against Microsoft's localization and Forma's adapter.
    private static LoadedProject Project(string members)
        => Project("Scratch", [], StringLocalizerFakeData.Declarations, members);

    // A project building the assembly named, whose host class holds the members given, compiled with the declarations and against the
    // references given.
    private static LoadedProject Project(string assemblyName, IEnumerable<MetadataReference> references, string declarations, string members)
        => new($"{assemblyName}.csproj", CompilationTestFactory.Referencing(assemblyName, references, $$"""
            using Microsoft.Extensions.DependencyInjection;

            {{declarations}}
            namespace Microsoft.AspNetCore.Builder
            {
                public interface IApplicationBuilder;

                public static class ApplicationBuilderExtensions
                {
                    public static IApplicationBuilder UseRequestLocalization(this IApplicationBuilder app) => app;
                }
            }

            namespace Scratch
            {
                public static class Host
                {
            {{members}}
                }
            }
            """), false, false);

    // A library declaring Microsoft's localization and Forma's adapter, whose helper registers the adapter.
    private static LoadedProject Library()
        => Library("""=> {{Adapter}}(services);""");

    // A library declaring Microsoft's localization and Forma's adapter, whose helper has the body given, where {{Adapter}} names the
    // adapter's registration.
    private static LoadedProject Library(string body)
        => new("Contoso.Billing.csproj", CompilationTestFactory.Referencing("Contoso.Billing", [], $$"""
            using Microsoft.Extensions.DependencyInjection;

            {{StringLocalizerFakeData.Declarations}}
            namespace Contoso.Billing
            {
                public static class Registration
                {
                    public static IServiceCollection AddBilling(IServiceCollection services)
                    {{body.Replace("{{Adapter}}", Adapter, StringComparison.Ordinal)}}
                }
            }
            """), false, false);

    // The line, counted from one, of the last place the project's code writes the text.
    private static int Line(LoadedProject project, string text)
    {
        var tree = Assert.Single(project.Compilation!.SyntaxTrees);
        return tree.GetText().Lines.Last(line => line.ToString().Contains(text, StringComparison.Ordinal)).LineNumber + 1;
    }

    private static IReadOnlyList<LintingDiagnostic> Check(LoadedProject project, IReadOnlyList<LoadedProject>? projects = null)
        => ProjectLinterTestFactory.Check(new LateAdapterRegistrationChecker(), project, [], projects: projects);
}
