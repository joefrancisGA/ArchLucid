using System.Net;

using ArchLucid.Core.Scoping;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Hosting;
using ArchLucid.Host.Core.Startup;

using FluentAssertions;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace ArchLucid.Host.Composition.Tests.ModularDeployment;

/// <summary>FND-196: three-capability composition boots and serves <c>/health/live</c> without authority.</summary>
[Trait("Suite", "Architecture")]
public sealed class Fnd196CapabilityOmissionBootProofTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task Three_capability_host_serves_health_live_without_authority_capability()
    {
        await using BootProofHost host = await BootProofHost.StartAsync();

        HttpResponseMessage response = await host.Client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Three_capability_service_provider_builds_without_authority_registrations()
    {
        IConfiguration configuration = Fnd196CapabilityOmissionBootConfiguration.Create();
        ServiceCollection services = CreateBootProofServices(configuration);
        services.AddArchLucidThreeCapabilityBootProofServices(configuration, ArchLucidHostingRole.Api);

        ServiceProviderOptions providerOptions = new()
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        };

        using ServiceProvider provider = services.BuildServiceProvider(providerOptions);

        provider.GetServices<IHostedService>().Should().NotBeEmpty();
    }

    private static ServiceCollection CreateBootProofServices(IConfiguration configuration)
    {
        string repoRoot = Fnd196RepoRoot.Find();
        CompositionTestHostEnvironment hostEnvironment = new(Environments.Development)
        {
            ContentRootPath = repoRoot,
            ContentRootFileProvider = new PhysicalFileProvider(repoRoot),
        };

        ServiceCollection services = [];
        services.AddSingleton(configuration);
        services.AddSingleton<IHostEnvironment>(hostEnvironment);
        services.AddSingleton<IWebHostEnvironment>(hostEnvironment);
        services.AddSingleton<IHostApplicationLifetime, CompositionTestHostApplicationLifetime>();
        services.AddSingleton<IScopeContextProvider, FixedBootProofScopeContextProvider>();
        services.AddLogging();
        services.AddHttpContextAccessor();

        return services;
    }

    private sealed class BootProofHost : IAsyncDisposable
    {
        private readonly WebApplication _application;

        private BootProofHost(WebApplication application, HttpClient client)
        {
            _application = application;
            Client = client;
        }

        internal HttpClient Client
        {
            get;
        }

        internal static async Task<BootProofHost> StartAsync()
        {
            WebApplicationOptions options = new()
            {
                ContentRootPath = Fnd196RepoRoot.Find(),
                EnvironmentName = Environments.Development,
            };

            WebApplicationBuilder builder = WebApplication.CreateBuilder(options);
            builder.WebHost.UseTestServer();
            IConfiguration bootConfiguration = Fnd196CapabilityOmissionBootConfiguration.Create();
            builder.Configuration.Sources.Clear();
            builder.Configuration.AddInMemoryCollection(bootConfiguration.AsEnumerable());

            builder.Services.AddSingleton<IScopeContextProvider, FixedBootProofScopeContextProvider>();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddArchLucidThreeCapabilityBootProofServices(
                builder.Configuration,
                ArchLucidHostingRole.Api);

            WebApplication app = builder.Build();
            _ = app.UseArchLucidWorkerPipeline();
            await app.StartAsync();

            HttpClient client = app.GetTestClient();

            return new BootProofHost(app, client);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _application.StopAsync();
            await _application.DisposeAsync();
        }
    }

    private sealed class FixedBootProofScopeContextProvider : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope()
        {
            return new ScopeContext
            {
                TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            };
        }
    }
}