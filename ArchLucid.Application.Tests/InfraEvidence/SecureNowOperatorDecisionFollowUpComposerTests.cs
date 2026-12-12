using ArchLucid.Application.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

using static ArchLucid.Core.InfraEvidence.PostureLedger;

using Xunit;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class SecureNowOperatorDecisionFollowUpComposerTests
{
    private static readonly Guid Subscription = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTime Start = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Composer_builds_weekly_shortlist_and_gap_panels_from_bounded_history()
    {
        Observation complete = ObservationAt(1, true);
        Observation newer = ObservationAt(2, true) with
        {
            Exposures =
            [
                complete.Exposures[0] with
                {
                    PathIds = [complete.Exposures[0].PathIds[0], Guid.Parse("22222222-2222-2222-2222-222222222222")],
                },
            ],
        };

        SecureNowOperatorDecisionFollowUpComposer.FollowUp bundle =
            SecureNowOperatorDecisionFollowUpComposer.Compose([newer, complete], latestIncomplete: null);

        Assert.NotNull(bundle.RiskVisibility);
        Assert.NotEmpty(bundle.EvidenceGapPanels);
        Assert.NotNull(bundle.WeeklyShortlist);
        Assert.True(bundle.WeeklyShortlist!.AdvisoryBundle.CoveredPathCount >= bundle.WeeklyShortlist.SeverityBaseline.CoveredPathCount);
        Assert.NotNull(bundle.PreChangeConsequence);
        Assert.NotNull(bundle.CombinedRiskCase);
        Assert.NotNull(bundle.RepeatableEvidenceCheck);
    }

    private static Observation ObservationAt(int dayOffset, bool complete)
    {
        Guid asset = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        Guid path = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        return new(Guid.NewGuid(), Subscription, Start.AddDays(dayOffset), new string('A', 64), new string('B', 64),
            complete,
            [new Exposure(asset, [path], SecureNowPublicLoadBalancerIngressScenario.ScenarioId, "high", "method", "critical")],
            FormatCurrent,
            new PostureProjectionComponents("s", "p", "i", "c", "cov"));
    }
}