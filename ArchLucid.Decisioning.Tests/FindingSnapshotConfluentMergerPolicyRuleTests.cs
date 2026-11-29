using ArchLucid.Contracts.Findings;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Decisioning.Services;

using FluentAssertions;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
public sealed class FindingSnapshotConfluentMergerPolicyRuleTests
{
    [Fact]
    public void Merge_joins_on_policy_rule_id_and_fingerprint_not_first_wins_title()
    {
        Finding engineA = new()
        {
            FindingId = "a",
            FindingType = "Test",
            Category = "Security",
            EngineType = "engine-b",
            PolicyRuleId = "rule-1",
            Title = "Shared title",
            Rationale = "same payload",
            Severity = FindingSeverity.Warning,
        };

        Finding engineB = new()
        {
            FindingId = "b",
            FindingType = "Test",
            Category = "Security",
            EngineType = "engine-a",
            PolicyRuleId = "rule-1",
            Title = "Shared title",
            Rationale = "same payload",
            Severity = FindingSeverity.Warning,
        };

        FindingsSnapshot snapshot = new()
        {
            FindingsSnapshotId = Guid.NewGuid(),
            RunId = Guid.NewGuid(),
            Findings = [],
        };

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot, [engineA, engineB], TimeProvider.System);

        snapshot.Findings.Should().ContainSingle();
        snapshot.Findings[0].EngineType.Should().Be("engine-a");
        snapshot.EngineFailures.Should().BeEmpty();
    }

    [Fact]
    public void Merge_emits_conflict_when_same_key_payloads_differ()
    {
        Finding first = new()
        {
            FindingId = "a",
            FindingType = "Test",
            Category = "Security",
            EngineType = "engine-a",
            PolicyRuleId = "rule-1",
            Title = "Shared title",
            Rationale = "payload-a",
            Severity = FindingSeverity.Warning,
        };

        Finding second = new()
        {
            FindingId = "b",
            FindingType = "Test",
            Category = "Security",
            EngineType = "engine-b",
            PolicyRuleId = "rule-1",
            Title = "Shared title",
            Rationale = "payload-b",
            Severity = FindingSeverity.Critical,
        };

        FindingsSnapshot snapshot = new() { Findings = [] };

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot, [first, second], TimeProvider.System);

        snapshot.Findings.Should().HaveCount(2);
        snapshot.Findings.Should().Contain(finding =>
            finding.FindingType == FindingMergeConflictPresenter.FindingType);
        snapshot.EngineFailures.Should().ContainSingle(failure =>
            failure.EngineType == "finding-merge-conflict");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Merge_captures_only_bounded_review_evidence_without_promoting_the_alternate(bool oversized)
    {
        Finding primary = new()
        {
            FindingId = "primary",
            EngineType = "engine-a",
            Category = "Security",
            PolicyRuleId = "rule-1",
            Title = "Shared title",
            Rationale = "Primary rationale",
            EvidenceRefs = ["fixture:primary"],
        };
        Finding alternate = new()
        {
            FindingId = "alternate",
            EngineType = "engine-b",
            Category = primary.Category,
            PolicyRuleId = primary.PolicyRuleId,
            Title = primary.Title,
            Rationale = oversized ? new string('x', 2049) : "Alternate rationale",
            EvidenceRefs = ["fixture:alternate"],
        };

        var result = FindingSnapshotConfluentMerger.Merge([alternate, primary], TimeProvider.System);

        Assert.Same(primary, Assert.Single(result.Findings));
        var conflict = Assert.Single(result.Conflicts);
        Assert.Single(conflict.Dropped);
        if (oversized)
        {
            Assert.Null(conflict.ReviewEvidence);
            return;
        }

        var evidence = Assert.IsType<FindingMergeReviewEvidence>(conflict.ReviewEvidence);
        Assert.Equal(primary.FindingId, evidence.PrimaryFindingId);
        Assert.Equal(new[] { "primary", "alternate" }, evidence.Candidates.Select(candidate => candidate.FindingId));
        Assert.Equal("fixture:alternate", Assert.Single(evidence.Candidates[1].EvidenceReferences));
    }

    [Fact]
    public void Merge_preserves_mute_when_incoming_payload_matches_muted_primary()
    {
        Finding muted = new()
        {
            FindingId = "muted",
            FindingType = "Test",
            Category = "Security",
            EngineType = "engine-a",
            PolicyRuleId = "rule-1",
            Title = "Shared title",
            Rationale = "same payload",
            Severity = FindingSeverity.Warning,
            IsMuted = true,
            MuteReason = "Resolved by operator clarification answer.",
        };

        Finding incoming = new()
        {
            FindingId = "incoming",
            FindingType = "Test",
            Category = "Security",
            EngineType = "engine-b",
            PolicyRuleId = "rule-1",
            Title = "Shared title",
            Rationale = "same payload",
            Severity = FindingSeverity.Warning,
        };

        FindingsSnapshot snapshot = new() { Findings = [muted] };

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot, [incoming], TimeProvider.System);

        snapshot.Findings.Should().ContainSingle();
        snapshot.Findings[0].IsMuted.Should().BeTrue();
        snapshot.Findings[0].MuteReason.Should().Be("Resolved by operator clarification answer.");
    }

    [Fact]
    public void Merge_joins_policy_rule_ids_case_insensitively()
    {
        Finding engineA = new()
        {
            FindingId = "a",
            FindingType = "Test",
            Category = "Security",
            EngineType = "engine-a",
            PolicyRuleId = "SEC-01",
            Title = "Shared title",
            Rationale = "same payload",
            Severity = FindingSeverity.Warning,
        };

        Finding engineB = new()
        {
            FindingId = "b",
            FindingType = "Test",
            Category = "Security",
            EngineType = "engine-b",
            PolicyRuleId = "sec-01",
            Title = "Shared title",
            Rationale = "same payload",
            Severity = FindingSeverity.Warning,
        };

        FindingsSnapshot snapshot = new() { Findings = [] };

        FindingsSnapshotAuthorityMerger.MergeAdditionalFindings(snapshot, [engineA, engineB], TimeProvider.System);

        snapshot.Findings.Should().ContainSingle();
    }
}
