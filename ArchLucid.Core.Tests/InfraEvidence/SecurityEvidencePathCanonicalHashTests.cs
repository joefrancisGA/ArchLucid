using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecurityEvidencePathCanonicalHashTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid PathId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void ComputeSha256_empty_hops_throws()
    {
        Action act = () => SecurityEvidencePathCanonicalHash.ComputeSha256([]);

        act.Should().Throw<ArgumentException>().WithParameterName("hops");
    }

    [Fact]
    public void ComputeSha256_permuted_hop_order_is_stable()
    {
        SecurityEvidencePathHopRecord hop1 = CreateHop(1, "from-a", "to-a");
        SecurityEvidencePathHopRecord hop2 = CreateHop(2, "from-b", "to-b");

        byte[] forward = SecurityEvidencePathCanonicalHash.ComputeSha256([hop1, hop2]);
        byte[] reverse = SecurityEvidencePathCanonicalHash.ComputeSha256([hop2, hop1]);

        forward.Should().Equal(reverse);
    }

    [Fact]
    public void ComputeSha256_tie_breaks_same_ordinal_by_from_then_to_node_id()
    {
        SecurityEvidencePathHopRecord leftFirst = CreateHop(1, "aaa", "zzz");
        SecurityEvidencePathHopRecord rightFirst = CreateHop(1, "zzz", "aaa");

        byte[] leftOrdered = SecurityEvidencePathCanonicalHash.ComputeSha256([leftFirst, rightFirst]);
        byte[] rightOrdered = SecurityEvidencePathCanonicalHash.ComputeSha256([rightFirst, leftFirst]);

        leftOrdered.Should().Equal(rightOrdered);
    }

    [Fact]
    public void ComputeSha256_changes_when_inference_source_or_evidence_reference_changes()
    {
        SecurityEvidencePathHopRecord baseline = CreateHop(1, "from", "to");
        SecurityEvidencePathHopRecord inferenceChanged = CreateHop(1, "from", "to", inferenceSource: "other-source");
        SecurityEvidencePathHopRecord evidenceChanged = CreateHop(1, "from", "to", evidenceReference: "snapshot:other");

        byte[] baselineHash = SecurityEvidencePathCanonicalHash.ComputeSha256([baseline]);
        byte[] inferenceHash = SecurityEvidencePathCanonicalHash.ComputeSha256([inferenceChanged]);
        byte[] evidenceHash = SecurityEvidencePathCanonicalHash.ComputeSha256([evidenceChanged]);

        inferenceHash.Should().NotEqual(baselineHash);
        evidenceHash.Should().NotEqual(baselineHash);
        evidenceHash.Should().NotEqual(inferenceHash);
    }

    private static SecurityEvidencePathHopRecord CreateHop(
        int ordinal,
        string fromNodeId,
        string toNodeId,
        string? inferenceSource = "source",
        string evidenceReference = "snapshot:ref") =>
        new()
        {
            HopRowId = Guid.NewGuid(),
            PathId = PathId,
            TenantId = TenantId,
            HopOrdinal = ordinal,
            FromNodeId = fromNodeId,
            ToNodeId = toNodeId,
            EdgeType = "test-edge",
            ProvenanceKind = ProvenanceKind.ObservedFact,
            HopConfidenceBand = PathConfidenceBand.Confirmed,
            InferenceSource = inferenceSource,
            EvidenceReference = evidenceReference,
        };
}
