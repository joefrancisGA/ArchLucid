using ArchLucid.Application.InfraEvidence.PilotIngress;
using ArchLucid.Core.InfraEvidence.PilotIngress;

using FluentAssertions;

namespace ArchLucid.Application.Tests.InfraEvidence.PilotIngress;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
[Trait("FND", "203")]
public sealed class Fnd203EvidenceBoundExplanationGuardTests
{
    [Fact]
    public void Explanation_cannot_override_authoritative_closure_denial()
    {
        PilotTicketClosureDecisionV1 decision = new()
        {
            FindingId = Guid.NewGuid(),
            InstanceId = Guid.NewGuid(),
            AutomaticClosureAllowed = false,
            DenialCode = PilotTicketClosureDenialCodes.AnalysisIncomplete,
        };

        Fnd203EvidenceBoundExplanationGuard.ExplanationWouldOverrideClosure(decision, explanationClaimsClosureAllowed: true)
            .Should().BeTrue();
    }

    [Fact]
    public void Material_claim_must_reference_published_evidence()
    {
        PathAnalysisEvidenceRecordV1 evidence = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            FindingId = Guid.NewGuid(),
            IngressPathIdentity = new PilotIngressPathIdentityV1 { PathId = Guid.NewGuid(), CanonicalHopHashHex = new string('1', 64) },
            AnalysisSnapshotId = Guid.NewGuid(),
            ObservationUtc = DateTime.UtcNow,
            EvidenceFresh = true,
            EvidenceReferences = ["security-evidence-path:abc"],
        };

        Fnd203EvidenceBoundExplanationGuard.MaterialClaimIsBoundToEvidence("security-evidence-path:abc", evidence)
            .Should().BeTrue();
        Fnd203EvidenceBoundExplanationGuard.MaterialClaimIsBoundToEvidence("security-evidence-path:other", evidence)
            .Should().BeFalse();
    }
}