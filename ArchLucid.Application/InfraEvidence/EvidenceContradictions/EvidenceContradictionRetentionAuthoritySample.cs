using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.InfraEvidence.EvidenceReconciliation;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Findings;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;

using Reconciliation = ArchLucid.Application.InfraEvidence.EvidenceReconciliation.EvidenceReconciliation;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Synthetic independently attributable observations for configured sample runs only.</summary>
internal static class EvidenceContradictionRetentionAuthoritySample
{
    private static readonly DateTimeOffset Instant = new(2026, 4, 15, 12, 0, 0, TimeSpan.Zero);

    internal static EvidenceContradictionRetentionWorkItem? TryCreate(
        ProjectScopeKey project,
        Guid runId,
        Guid inventoryArtifactId,
        string evidenceFingerprint)
    {
        if (project.TenantId == Guid.Empty || project.WorkspaceId == Guid.Empty || project.ProjectId == Guid.Empty
            || runId == Guid.Empty || inventoryArtifactId == Guid.Empty || evidenceFingerprint is not { Length: 64 }
            || !evidenceFingerprint.All(Uri.IsHexDigit))
            return null;
        ProjectSnapshotScopeKey scope = ProjectSnapshotScopeKey.Create(project, inventoryArtifactId);
        var binding = new ResourceAnalysisCoverage.Binding(scope, evidenceFingerprint);
        Guid resource = Guid.NewGuid();
        var claim = new EvidenceAuthority.Claim(CloudProvider.Azure, "Microsoft.Storage/storageAccounts",
            DeclarationSecurityPropertyLogicalNames.AllowBlobPublicAccess, EvidenceAuthority.AssertionState.Observed,
            EvidenceAuthority.EvidencePlane.ControlPlane);
        var release = new AnalyticalCapability.EngineRelease(new(AnalyticalCapability.Product.ArchLucid, "inventory"), 1);
        var schema = new AnalyticalCapability.EvidenceSchema("inventory", 1);
        var deployment = new AnalyticalCapability.Deployment(release, Guid.NewGuid());
        var registry = new AnalyticalCapabilityRegistry(
        [
            new(deployment, new(AnalyticalCapability.ContractVersion, release, schema,
                [new(claim.Provider, claim.ResourceType, "data-protection", [claim.Property], [new(["captured"])], [])])),
        ]);
        _ = new EvidenceAuthorityRegistry(registry, 1,
        [
            new EvidenceAuthority.SourceRule(claim, "canonical-a", schema, ProvenanceKind.ObservedFact, 1, Instant.AddDays(-1),
                null, TimeSpan.FromHours(1)),
            new EvidenceAuthority.SourceRule(claim, "canonical-b", schema, ProvenanceKind.ObservedFact, 1, Instant.AddDays(-1),
                null, TimeSpan.FromHours(1)),
        ]);
        var query = new EvidenceAuthority.Query(1, binding, resource, claim, Instant,
            new(release, claim.Provider, claim.ResourceType, "data-protection", schema, deployment.ModuleBuildId),
            new(binding, resource, new(new Dictionary<string, bool>(), new Dictionary<string, bool> { ["captured"] = true })));
        Reconciliation.VersionedAssertion[] evidence =
        [
            new(Assertion(binding, resource, claim, "canonical-a", schema, "true"), "v1"),
            new(Assertion(binding, resource, claim, "canonical-b", schema, "false"), "v1"),
        ];
        var request = new Reconciliation.Request(query, Reconciliation.Mode.Current);
        var pin = new EvidenceContradictionReporter.EvidencePin(binding, runId, inventoryArtifactId);

        return new(request, evidence, FindingSeverity.Error, ConsequenceMateriality.Significant, pin);

        static ScopedEvidenceAssertions.Assertion Assertion(ResourceAnalysisCoverage.Binding authorizedBinding, Guid cloudResourceId,
            EvidenceAuthority.Claim propertyClaim, string source, AnalyticalCapability.EvidenceSchema evidenceSchema, string value) =>
            new(authorizedBinding, cloudResourceId, "scoped", propertyClaim, source, evidenceSchema, ProvenanceKind.ObservedFact,
                source, [], new(ScopedEvidenceAssertions.ValueKind.Boolean, value), true, true,
                AnalyticalCapability.EvidenceStatus.Complete, Instant.AddSeconds(-2), Instant.AddSeconds(-2), Instant.AddSeconds(30));
    }
}