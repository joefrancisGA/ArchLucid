using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Core.Findings.Serialization;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Repositories;

using Xunit;

namespace ArchLucid.Decisioning.Tests.Findings;

[Trait("Category", "Unit")]
public sealed class InMemoryFindingsSnapshotEvidenceRoundTripTests
{
    [Fact]
    public async Task Save_and_read_preserve_finding_evidence_and_semantic_support_metadata()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        InMemoryFindingsSnapshotRepository repository = new(new FixedScope(scope));
        Finding finding = CreateFinding();
        finding.EvidenceRefs = ["doc:design.md#L7", "policy-rule:resource-tags"];
        finding.SemanticSupportBand = FindingSemanticSupportBand.Unsupported;
        finding.SemanticSupportBandScorerVersion = "as057-v1";
        FindingsSnapshot snapshot = new()
        {
            FindingsSnapshotId = Guid.NewGuid(),
            Findings = [finding],
        };

        await repository.SaveAsync(snapshot, CancellationToken.None);
        FindingsSnapshot? copy = await repository.GetByIdAsync(scope, snapshot.FindingsSnapshotId, CancellationToken.None);

        Assert.NotNull(copy);
        Finding reloaded = Assert.Single(copy.Findings);
        Assert.Equal(finding.EvidenceRefs, reloaded.EvidenceRefs);
        Assert.Equal(finding.SemanticSupportBand, reloaded.SemanticSupportBand);
        Assert.Equal(finding.SemanticSupportBandScorerVersion, reloaded.SemanticSupportBandScorerVersion);
        Assert.IsType<TopologyGapFindingPayload>(reloaded.Payload);
    }

    [Fact]
    public void Canonical_projection_remains_byte_identical_when_evidence_metadata_is_present()
    {
        Finding finding = CreateFinding();
        FindingsSnapshot snapshot = new() { Findings = [finding] };
        string legacy = FindingsSerialization.SerializeSnapshot(snapshot);

        finding.EvidenceRefs = ["doc:design.md#L7"];
        finding.SemanticSupportBand = FindingSemanticSupportBand.Supported;
        finding.SemanticSupportBandScorerVersion = "as057-v1";

        Assert.Equal(legacy, FindingsSerialization.SerializeSnapshot(snapshot));

        Finding reloaded = Assert.Single(FindingsSerialization.DeserializeSnapshot(legacy).Findings);
        Assert.Empty(reloaded.EvidenceRefs);
        Assert.Null(reloaded.SemanticSupportBand);
        Assert.Null(reloaded.SemanticSupportBandScorerVersion);
    }

    private static Finding CreateFinding() => new()
    {
        FindingSchemaVersion = FindingsSchema.CurrentFindingVersion,
        FindingId = "finding-one",
        FindingType = "TopologyGap",
        EngineType = "topology-coverage",
        Severity = FindingSeverity.Warning,
        Title = "Verify the planned service placement",
        Rationale = "The location is not yet recorded.",
        EnforcementTier = FindingEnforcementTier.Advisory,
        PayloadType = nameof(TopologyGapFindingPayload),
        Payload = new TopologyGapFindingPayload(),
    };

    private sealed class FixedScope(ScopeContext scope) : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => scope;
    }
}
