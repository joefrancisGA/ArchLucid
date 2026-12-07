using ArchLucid.Application.Common;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.HistoricalRevalidation;

using Moq;

namespace ArchLucid.Application.Tests.Replay.Campaigns;

[Trait("Category", "Unit")]
public sealed class HistoricalProductDefectCampaignAuthoritySupersessionTests
{
    private static readonly ProjectScopeKey Scope = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task ReadApprovedSuccessor_returns_matching_approved_row_for_campaign_and_verified_output()
    {
        var store = new InMemoryAssessmentCorrectionSupersessionStore();
        HistoricalProductDefectCampaignAuthority authority = new(
            new InMemoryHistoricalProductDefectStore(),
            Actor("operator"),
            store);
        Guid campaignId = Guid.NewGuid();
        Guid originalAssessmentId = Guid.NewGuid();
        Guid verifiedOutput = Guid.NewGuid();
        Guid approvalId = Guid.NewGuid();
        string originalDigest = new string('a', 64);
        string correctedDigest = new string('b', 64);
        DateTimeOffset recorded = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        await store.AppendAsync(
            Scope,
            new AssessmentCorrectionSupersession
            {
                SupersessionId = Guid.NewGuid(),
                OriginalAssessmentId = originalAssessmentId,
                CorrectedAssessmentId = verifiedOutput,
                OriginalDescriptorSha256 = originalDigest,
                CorrectedOutputSha256 = correctedDigest,
                ActorPrincipalId = "operator",
                InvestigationState = AssessmentCorrectionInvestigationState.ApprovedSuccessor,
                RecordedAtUtc = recorded,
                CampaignId = campaignId,
                SupersessionApprovalId = approvalId,
            },
            new NoopUnitOfWork(),
            CancellationToken.None);

        IHistoricalCampaignAuthority.SupersessionApproval? match = await authority.ReadApprovedSuccessorAsync(
            Scope, campaignId, originalAssessmentId, verifiedOutput, CancellationToken.None);

        Assert.NotNull(match);
        Assert.Equal(approvalId, match!.ApprovalId);
        Assert.Equal(Scope, match.Project);
        Assert.Equal(campaignId, match.CampaignId);
        Assert.Equal(originalAssessmentId, match.OriginalAssessmentId);
        Assert.Equal(verifiedOutput, match.VerifiedCorrectionReference);
        Assert.Equal(originalDigest, match.OriginalDescriptorSha256);
        Assert.Equal(correctedDigest, match.CorrectedOutputSha256);
        Assert.Equal(recorded, match.ApprovedUtc);
    }

    [Fact]
    public async Task ReadApprovedSuccessor_returns_null_when_campaign_or_state_do_not_match()
    {
        var store = new InMemoryAssessmentCorrectionSupersessionStore();
        HistoricalProductDefectCampaignAuthority authority = new(
            new InMemoryHistoricalProductDefectStore(),
            Actor("operator"),
            store);
        Guid campaignId = Guid.NewGuid();
        Guid originalAssessmentId = Guid.NewGuid();
        Guid verifiedOutput = Guid.NewGuid();

        await store.AppendAsync(
            Scope,
            new AssessmentCorrectionSupersession
            {
                SupersessionId = Guid.NewGuid(),
                OriginalAssessmentId = originalAssessmentId,
                CorrectedAssessmentId = verifiedOutput,
                OriginalDescriptorSha256 = new string('a', 64),
                CorrectedOutputSha256 = new string('b', 64),
                ActorPrincipalId = "operator",
                InvestigationState = AssessmentCorrectionInvestigationState.InvestigationPending,
                RecordedAtUtc = DateTimeOffset.UtcNow,
                CampaignId = campaignId,
                SupersessionApprovalId = Guid.NewGuid(),
            },
            new NoopUnitOfWork(),
            CancellationToken.None);

        Assert.Null(await authority.ReadApprovedSuccessorAsync(
            Scope, Guid.NewGuid(), originalAssessmentId, verifiedOutput, CancellationToken.None));
        Assert.Null(await authority.ReadApprovedSuccessorAsync(
            Scope, campaignId, originalAssessmentId, Guid.NewGuid(), CancellationToken.None));
    }

    private static IActorContext Actor(string actorId) =>
        Mock.Of<IActorContext>(context => context.GetActorId() == actorId);

    private sealed class NoopUnitOfWork : IArchLucidUnitOfWork
    {
        public bool SupportsExternalTransaction => false;

        public System.Data.IDbConnection Connection => throw new NotSupportedException();

        public System.Data.IDbTransaction Transaction => throw new NotSupportedException();

        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}