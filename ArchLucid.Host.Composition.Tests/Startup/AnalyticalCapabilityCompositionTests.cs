using ArchLucid.Application.Findings;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Host.Composition.Startup;
using ArchLucid.Host.Core.Hosting;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;

namespace ArchLucid.Host.Composition.Tests.Startup;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AnalyticalCapabilityCompositionTests
{
    [Fact]
    public void Canonical_host_binds_both_products_to_the_deployed_implementations_without_activating_engines()
    {
        ServiceCollection services = [];
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ArchLucid:StorageProvider"] = "InMemory",
            ["AgentExecution:Mode"] = "Simulator",
            ["Hosting:Role"] = "Combined",
            ["ConnectionStrings:ArchLucid"] =
                "Server=localhost;Database=ArchLucidCompositionTests;Trusted_Connection=True;TrustServerCertificate=True",
            ["RateLimiting:FixedWindow:PermitLimit"] = "100000",
            ["RateLimiting:FixedWindow:WindowMinutes"] = "1",
            ["RateLimiting:Expensive:PermitLimit"] = "100000",
            ["RateLimiting:Expensive:WindowMinutes"] = "1",
        }).Build();
        services.AddArchLucidApplicationServices(configuration, ArchLucidHostingRole.Combined);

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<AnalyticalCapabilityRegistry>();
        Assert.Single(services, row => row.ServiceType == typeof(AnalyticalCapabilityRegistry));
        Assert.Contains(services, row => row.ServiceType == typeof(IEffectfulFindingEngine)
            && row.ImplementationType == typeof(AzureInventorySecurityBaselineFindingEngine) && row.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, row => row.ServiceType == typeof(IFourRealityDriftEngine)
            && row.ImplementationType == typeof(FourRealityDriftEngine) && row.Lifetime == ServiceLifetime.Scoped);
        var authority = registry.Registrations.Single(row => row.Deployment.Release.Engine.Product == Product.ArchLucid);
        var secureNow = registry.Registrations.Single(row => row.Deployment.Release.Engine.Product == Product.SecureNow);
        Assert.Equal(typeof(AzureInventorySecurityBaselineFindingEngine).Module.ModuleVersionId, authority.Deployment.ModuleBuildId);
        Assert.Equal(typeof(FourRealityDriftEngine).Module.ModuleVersionId, secureNow.Deployment.ModuleBuildId);
        Assert.Equal(AzureInventorySecurityBaselineFindingEngine.RegisteredEngineType, authority.Deployment.Release.Engine.Id);
        Assert.Equal(SecureNowArchitectConstants.FourRealityDriftControlId, secureNow.Deployment.Release.Engine.Id);

        // A storage row participates in different checks in each product. Inventory presence
        // does not prove either qualified observation or the independent comparison context.
        var storage = new AzureInventoryResourceRecord { ResourceType = "Microsoft.Storage/storageAccounts" };
        var archQuery = Query.ForAzureInventory(authority.Deployment.Release, storage,
            "data-protection", AzureInventoryBaselineAnalyticalCapability.ExtractorResourcesSchema, authority.Deployment.ModuleBuildId);
        var secureQuery = Query.ForAzureInventory(secureNow.Deployment.Release, storage,
            "network-exposure-drift", FourRealityDriftAnalyticalCapability.InventorySnapshotSchema, secureNow.Deployment.ModuleBuildId);
        var archApplicable = registry.Lookup(archQuery, AzureInventoryBaselineAnalyticalCapability.WithEffectivePolicy("data-protection",
            new HashSet<string> { "partner-custom-policy" },
            new Dictionary<string, bool> { ["azure.scoped-inventory-resource"] = true }));
        Assert.Equal(Applicability.Applicable, archApplicable.Applicability);
        Assert.Equal(EvidenceStatus.Unknown, archApplicable.Evidence);
        Assert.Equal(["allowBlobPublicAccess"], archApplicable.Declaration!.RelevantProperties);

        var archExcluded = registry.Lookup(archQuery, AzureInventoryBaselineAnalyticalCapability.WithEffectivePolicy("data-protection",
            new HashSet<string>(), new Dictionary<string, bool>()));
        Assert.Equal(Applicability.NotApplicable, archExcluded.Applicability);

        var secureScan = registry.Lookup(secureQuery, new(new Dictionary<string, bool>
        {
            [FourRealityDriftAnalyticalCapability.SourceMembershipFact] = true,
        }, new Dictionary<string, bool>
        {
            ["azure.scoped-inventory-resource"] = true,
            ["azure.public-network-access-observed"] = true,
            ["securenow.historical-access-posture"] = true,
        }));
        Assert.Equal(Applicability.Applicable, secureScan.Applicability);
        Assert.Equal(EvidenceStatus.Complete, secureScan.Evidence);
        Assert.Contains("publicNetworkAccess", secureScan.Declaration!.RelevantProperties);
        Assert.Equal(Applicability.Unknown, registry.Lookup(secureQuery).Applicability);
        Assert.Equal(Applicability.Unsupported, registry.Lookup(secureQuery with { SecurityDimension = "data-protection" }).Applicability);
    }

    [Fact]
    public void Missing_registration_duplicate_implementations_and_late_replacement_fail_closed()
    {
        ServiceCollection missing = [];
        missing.AddScoped<IFourRealityDriftEngine, FourRealityDriftEngine>();
        var absent = Assert.Throws<InvalidOperationException>(() => missing.CompleteAnalyticalCapabilityRegistry());
        Assert.Contains("missing capability registration", absent.Message, StringComparison.Ordinal);

        ServiceCollection stale = [];
        stale.AddAnalyticalCapabilityEngine<IFourRealityDriftEngine, FourRealityDriftEngine>();
        stale.RemoveAll<IFourRealityDriftEngine>();
        var replaced = Assert.Throws<InvalidOperationException>(() => stale.CompleteAnalyticalCapabilityRegistry());
        Assert.Contains("registration drift", replaced.Message, StringComparison.Ordinal);

        ServiceCollection duplicate = [];
        duplicate.AddAnalyticalCapabilityEngine<IEffectfulFindingEngine, AzureInventorySecurityBaselineFindingEngine>(collection: true);
        duplicate.AddAnalyticalCapabilityEngine<IEffectfulFindingEngine, AzureInventorySecurityBaselineFindingEngine>(collection: true);
        var ambiguous = Assert.Throws<InvalidOperationException>(() => duplicate.CompleteAnalyticalCapabilityRegistry());
        Assert.Contains("registration drift", ambiguous.Message, StringComparison.Ordinal);

        ServiceCollection replacedRegistry = [];
        replacedRegistry.AddSingleton(new AnalyticalCapabilityRegistry([]));
        var unbound = Assert.Throws<InvalidOperationException>(() => replacedRegistry.CompleteAnalyticalCapabilityRegistry());
        Assert.Contains("must be built once from the host engine registrations", unbound.Message, StringComparison.Ordinal);
    }
}
