using ArchLucid.Application.Findings;
using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Host.Composition.Startup;

using Microsoft.Extensions.DependencyInjection;

using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.AnalyticalCapability;
using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.EvidenceAuthority;

using AuthorityReason = ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.EvidenceAuthority.Reason;

namespace ArchLucid.Host.Composition.Tests.Startup;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class EvidenceAuthorityCompositionTests
{
    [Theory]
    [InlineData(Product.ArchLucid, "allowBlobPublicAccess", "data-protection", "azure.storage-blob-public-access-observed")]
    [InlineData(Product.SecureNow, "publicNetworkAccess", "network-exposure-drift", "azure.public-network-access-observed")]
    public void Both_products_bind_reviewed_sources_to_actual_deployments_without_activating_engines(
        Product product, string property, string dimension, string source)
    {
        ServiceCollection services = [];
        services.AddAnalyticalCapabilityEngine<IEffectfulFindingEngine, AzureInventorySecurityBaselineFindingEngine>(collection: true);
        services.AddAnalyticalCapabilityEngine<IFourRealityDriftEngine, FourRealityDriftEngine>();
        services.CompleteAnalyticalCapabilityRegistry();

        using var provider = services.BuildServiceProvider();
        var capability = provider.GetRequiredService<AnalyticalCapabilityRegistry>();
        var policy = provider.GetRequiredService<EvidenceAuthorityRegistry>();
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(EvidenceAuthorityRegistry));
        Assert.Equal(AzureEvidenceAuthorityPolicy.Revision, policy.Revision);

        var registered = capability.Registrations.Single(row => row.Deployment.Release.Engine.Product == product);
        var verifiedEvidence = new Dictionary<string, bool>
        {
            ["azure.scoped-inventory-resource"] = true,
            [source] = true,
            ["securenow.historical-access-posture"] = true,
        };
        var observations = product == Product.ArchLucid
            ? AzureInventoryBaselineAnalyticalCapability.WithEffectivePolicy(dimension,
                new HashSet<string> { "partner-custom-policy" }, verifiedEvidence)
            : new Observations(new Dictionary<string, bool> { [FourRealityDriftAnalyticalCapability.SourceMembershipFact] = true },
                verifiedEvidence);

        var claim = new Claim(CloudProvider.Azure, "Microsoft.Storage/storageAccounts", property,
            AssertionState.Observed, EvidencePlane.ControlPlane);
        var project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var binding = new ResourceAnalysisCoverage.Binding(ProjectSnapshotScopeKey.Create(project, Guid.NewGuid()), new string('c', 64));
        var resourceId = Guid.NewGuid();
        var time = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var schema = registered.Declaration.EvidenceSchema;
        var query = new EvidenceAuthority.Query(policy.Revision, binding, resourceId, claim, time,
            new(registered.Deployment.Release, CloudProvider.Azure, claim.ResourceType, dimension, schema,
                registered.Deployment.ModuleBuildId), new(binding, resourceId, observations));
        var receipt = new EvidenceReceipt(binding, resourceId, claim, source, schema, ProvenanceKind.ObservedFact,
            "pinned-synthetic-receipt", "false", true, true, EvidenceStatus.Complete,
            time.AddMinutes(-5), time.AddMinutes(-5), time.AddMinutes(1));

        var supported = policy.Assess(query, [receipt]);
        Assert.True(supported.IsResolved);
        Assert.Equal("false", supported.Value);

        var downgraded = policy.Assess(query with { Claim = claim with { State = AssertionState.Effective, Plane = EvidencePlane.DataPlane } },
            [receipt]);
        Assert.Equal(AuthorityReason.NoApplicableRule, downgraded.Reason);
        Assert.Empty(downgraded.EvidenceReferences);
    }
}
