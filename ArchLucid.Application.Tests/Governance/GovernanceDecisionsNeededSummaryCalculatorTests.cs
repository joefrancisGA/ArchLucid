using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Persistence.Data.Repositories;

using Disposition = global::ArchLucid.Contracts.Findings.FindingDisposition;

using FluentAssertions;

namespace ArchLucid.Application.Tests.Governance;

[Trait("Category", "Unit")]
public sealed class GovernanceDecisionsNeededSummaryCalculatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 31, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public void ComputeTotalDecisionItems_counts_finding_once_when_in_multiple_buckets()
    {
        ArchitectureRiskRegisterResponse register = new()
        {
            Entries =
            [
                new ArchitectureRiskRegisterEntry
                {
                    FindingId = "f-1",
                    Title = "Stale unowned",
                    Severity = "High",
                    IsStale = true,
                },
            ],
        };

        IReadOnlyList<FindingReviewEventRecord> recent =
        [
            TrailEvent("f-1", Disposition.NeedsEvidence),
        ];

        int total = ArchLucid.Application.Governance.GovernanceDecisionsNeededSummaryCalculator.ComputeTotalDecisionItems(
            pendingApprovals: 0,
            register,
            recent,
            activeWaivers: [],
            Now);

        total.Should().Be(1);
        register.Entries.Should().ContainSingle(e => e.FindingId == "f-1" && e.IsStale);
        recent.Should().ContainSingle(e => e.FindingId == "f-1" && e.Disposition == Disposition.NeedsEvidence);
    }

    [Fact]
    public void ComputeTotalDecisionItems_ignores_stale_register_row_when_not_marked_stale()
    {
        ArchitectureRiskRegisterResponse register = new()
        {
            Entries =
            [
                new ArchitectureRiskRegisterEntry
                {
                    FindingId = "f-waiver-covered",
                    Title = "Covered by waiver",
                    Severity = "Low",
                    OwnerUserId = "owner-1",
                    IsStale = false,
                },
            ],
        };

        int total = ArchLucid.Application.Governance.GovernanceDecisionsNeededSummaryCalculator.ComputeTotalDecisionItems(
            pendingApprovals: 0,
            register,
            [],
            [],
            Now);

        total.Should().Be(0);
    }

    [Fact]
    public void ComputeTotalDecisionItems_ignores_superseded_evidence_and_deferred_events()
    {
        DateTimeOffset earlier = Now.AddDays(-2);
        DateTimeOffset later = Now.AddDays(-1);
        ArchitectureRiskRegisterResponse register = new();
        IReadOnlyList<FindingReviewEventRecord> recent =
        [
            TrailEvent("f-evidence", Disposition.Remediated, later),
            TrailEvent("f-deferred", Disposition.Remediated, later),
            TrailEvent("f-evidence", Disposition.NeedsEvidence, earlier),
            TrailEvent("f-deferred", Disposition.Deferred, earlier, Now.AddHours(-1)),
            TrailEvent("f-still-deferred", Disposition.Deferred, later, Now.AddHours(-1)),
        ];

        int total = ArchLucid.Application.Governance.GovernanceDecisionsNeededSummaryCalculator.ComputeTotalDecisionItems(
            pendingApprovals: 0,
            register,
            recent,
            activeWaivers: [],
            Now);

        total.Should().Be(1);
    }

    [Fact]
    public void ComputeTotalDecisionItems_adds_pending_approvals_separately()
    {
        int total = ArchLucid.Application.Governance.GovernanceDecisionsNeededSummaryCalculator.ComputeTotalDecisionItems(
            pendingApprovals: 2,
            new ArchitectureRiskRegisterResponse(),
            [],
            [],
            Now);

        total.Should().Be(2);
    }

    [Theory]
    [InlineData(RiskExceptionStatus.Revoked, 0)]
    [InlineData(RiskExceptionStatus.Expired, 0)]
    [InlineData(RiskExceptionStatus.Active, 1)]
    public void ComputeTotalDecisionItems_counts_only_active_expiring_waivers(
        RiskExceptionStatus status, int expected)
    {
        RiskExceptionRecord waiver = new()
        {
            RiskExceptionId = Guid.NewGuid(),
            TenantId = TenantId,
            FindingId = "f-waiver",
            OwnerUserId = "owner",
            CreatedByUserId = "creator",
            ExpiresAtUtc = Now.AddDays(3),
            Status = status,
        };

        int total = ArchLucid.Application.Governance.GovernanceDecisionsNeededSummaryCalculator.ComputeTotalDecisionItems(
            0, new ArchitectureRiskRegisterResponse(), [], [waiver], Now);

        total.Should().Be(expected);
    }

    private static FindingReviewEventRecord TrailEvent(
        string findingId,
        Disposition disposition,
        DateTimeOffset? occurredAtUtc = null,
        DateTimeOffset? revisitDueUtc = null) =>
        new()
        {
            EventId = Guid.NewGuid(),
            TenantId = TenantId,
            WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            FindingId = findingId,
            ReviewerUserId = "reviewer",
            Action = FindingReviewAction.RecordDisposition,
            Disposition = disposition,
            OccurredAtUtc = occurredAtUtc ?? Now,
            RevisitDueUtc = revisitDueUtc,
        };
}
