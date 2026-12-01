using System.Text.Json;

using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Findings;
using ArchLucid.Decisioning.Services;
using ArchLucid.Decisioning.Findings;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class AuthorityFindingAuthorityGateTests
{
  [Fact]
  public void MergeAdditionalFindings_skips_hypothesis_lane_findings()
  {
    FindingsSnapshot snapshot = new()
    {
      FindingsSnapshotId = Guid.NewGuid(),
      Findings = [],
    };

    Finding hypothesis = new()
    {
      FindingId = "hypothesis-1",
      FindingType = "ArchitectureIntelligence.AdversarialChallenge",
      PolicyRuleId = "architecture-intelligence.adversarial.hypothesis",
    };

    Finding substantive = new()
    {
      FindingId = "substantive-1",
      FindingType = "RuleEngine.ConfigurationFinding",
    };

    FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(
        snapshot,
        [hypothesis, substantive],
        TimeProvider.System);

    snapshot.Findings.Should().ContainSingle(finding => finding.FindingId == "substantive-1");
  }

  [Theory]
  [InlineData("valid", true)]
  [InlineData("missing", false)]
  [InlineData("malformed", false)]
  [InlineData("contradicted", false)]
  [InlineData("unscoped", false)]
  [InlineData("mixed", false)]
  public void Authority_snapshot_merge_requires_an_independent_specialist_receipt(string kind, bool expected)
  {
    Finding candidate = new()
    {
      FindingId = "candidate",
      FindingType = AuthorityFindingAuthorityGate.SpecialistReviewFindingType,
      Properties = new() { ["architectureIntelligence.evidenceSupportTier"] = "IntegrityVerified" },
    };
    if (kind != "missing")
    {
      var receipt = new StorageMinimumTlsVerification(
          Guid.NewGuid(),
          kind == "contradicted" ? StorageMinimumTlsOutcome.Contradicted : StorageMinimumTlsOutcome.Verified,
          Guid.NewGuid(), DateTime.UtcNow, Guid.NewGuid(), StorageMinimumTlsVerification.ExpectedVersion)
      {
        TenantId = kind == "unscoped" ? Guid.Empty : Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
      };
      candidate.Properties[AuthorityFindingAuthorityGate.StorageTlsVerificationProperty] =
          kind == "malformed" ? "not a receipt" : JsonSerializer.Serialize(receipt);
    }
    if (kind == "mixed")
      candidate.Properties[AuthorityFindingAuthorityGate.InventoryVerificationProperty] = "{}";

    FindingsSnapshot snapshot = new() { FindingsSnapshotId = Guid.NewGuid(), Findings = [] };
    FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot, [candidate], TimeProvider.System);

    AuthorityFindingAuthorityGate.IsExcludedFromAuthoritySnapshotMerge(candidate).Should().Be(!expected);
    snapshot.Findings.Should().HaveCount(expected ? 1 : 0);
    (DecisionGradeFindingProvenanceValidator.GetViolation(candidate) is null).Should().Be(expected);
  }
}
