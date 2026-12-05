using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Analysis.HistoricalRevalidation;

namespace ArchLucid.Application.Tests.Analysis.HistoricalRevalidation;

public sealed class AssessmentCorrectionStatusProjectionTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;

    [Fact]
    public void Original_remains_sealed_without_supersession_rows()
    {
        Guid original = Guid.NewGuid();
        AssessmentCorrectionStatusProjection.View view = AssessmentCorrectionStatusProjection.Project(
            original, new string('a', 64), [], coverageComplete: true);
        Assert.Equal(AssessmentCorrectionStatusProjection.DisplayState.OriginalSealed, view.State);
        Assert.Null(view.AuthoritativeAssessmentId);
    }

    [Fact]
    public void Investigation_pending_until_approved_successor_is_recorded()
    {
        Guid original = Guid.NewGuid();
        Guid corrected = Guid.NewGuid();
        string digest = new string('b', 64);
        AssessmentCorrectionSupersession pending = Create(original, corrected, digest,
            AssessmentCorrectionInvestigationState.InvestigationPending, approvalId: null);
        AssessmentCorrectionStatusProjection.View view = AssessmentCorrectionStatusProjection.Project(
            original, digest, [pending], coverageComplete: true);
        Assert.Equal(AssessmentCorrectionStatusProjection.DisplayState.InvestigationPending, view.State);
        Assert.Equal(corrected, view.AuthoritativeAssessmentId);
    }

    [Fact]
    public void Approved_successor_becomes_authoritative_without_mutating_original_identity()
    {
        Guid original = Guid.NewGuid();
        Guid corrected = Guid.NewGuid();
        string digest = new string('c', 64);
        AssessmentCorrectionSupersession approved = Create(original, corrected, digest,
            AssessmentCorrectionInvestigationState.ApprovedSuccessor, Guid.NewGuid());
        AssessmentCorrectionStatusProjection.View view = AssessmentCorrectionStatusProjection.Project(
            original, digest, [approved], coverageComplete: true);
        Assert.Equal(AssessmentCorrectionStatusProjection.DisplayState.AuthoritativeCorrected, view.State);
        Assert.Equal(original, view.OriginalAssessmentId);
        Assert.Equal(corrected, view.AuthoritativeAssessmentId);
    }

    [Fact]
    public void Conflicting_approved_rows_are_ambiguous()
    {
        Guid original = Guid.NewGuid();
        string digest = new string('d', 64);
        AssessmentCorrectionSupersession first = Create(original, Guid.NewGuid(), digest,
            AssessmentCorrectionInvestigationState.ApprovedSuccessor, Guid.NewGuid());
        AssessmentCorrectionSupersession second = Create(original, Guid.NewGuid(), digest,
            AssessmentCorrectionInvestigationState.ApprovedSuccessor, Guid.NewGuid());
        AssessmentCorrectionStatusProjection.View view = AssessmentCorrectionStatusProjection.Project(
            original, digest, [first, second], coverageComplete: true);
        Assert.Equal(AssessmentCorrectionStatusProjection.DisplayState.Ambiguous, view.State);
        Assert.Null(view.AuthoritativeAssessmentId);
    }

    private static AssessmentCorrectionSupersession Create(
        Guid original,
        Guid corrected,
        string originalDigest,
        AssessmentCorrectionInvestigationState state,
        Guid? approvalId) => new()
    {
        SupersessionId = Guid.NewGuid(),
        OriginalAssessmentId = original,
        CorrectedAssessmentId = corrected,
        OriginalDescriptorSha256 = originalDigest,
        CorrectedOutputSha256 = new string('e', 64),
        ActorPrincipalId = "actor@test",
        InvestigationState = state,
        RecordedAtUtc = At,
        SupersessionApprovalId = approvalId,
    };
}