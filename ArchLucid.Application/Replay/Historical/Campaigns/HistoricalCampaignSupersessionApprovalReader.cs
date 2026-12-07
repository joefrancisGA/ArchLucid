using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>Maps append-only supersession rows to live campaign successor approval reads (FND-110 / 3b).</summary>
internal static class HistoricalCampaignSupersessionApprovalReader
{
    public static async ValueTask<IHistoricalCampaignAuthority.SupersessionApproval?> ReadApprovedSuccessorAsync(
        ProjectScopeKey project,
        Guid campaignId,
        Guid originalAssessmentId,
        Guid verifiedCorrectionReference,
        IAssessmentCorrectionSupersessionStore store,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(store);

        if (campaignId == Guid.Empty || originalAssessmentId == Guid.Empty || verifiedCorrectionReference == Guid.Empty)
            return null;

        IReadOnlyList<AssessmentCorrectionSupersession> rows = await store.ReadForOriginalAssessmentAsync(
            project, originalAssessmentId, cancellationToken);

        AssessmentCorrectionSupersession? match = rows
            .Where(row => row.CampaignId == campaignId
                && row.CorrectedAssessmentId == verifiedCorrectionReference
                && row.InvestigationState == AssessmentCorrectionInvestigationState.ApprovedSuccessor
                && row.SupersessionApprovalId is Guid approval && approval != Guid.Empty)
            .OrderByDescending(row => row.RecordedAtUtc)
            .ThenByDescending(row => row.SupersessionId)
            .FirstOrDefault();

        if (match is null || !IsDigest(match.OriginalDescriptorSha256) || !IsDigest(match.CorrectedOutputSha256))
            return null;

        return new IHistoricalCampaignAuthority.SupersessionApproval(
            match.SupersessionApprovalId!.Value,
            project,
            campaignId,
            originalAssessmentId,
            verifiedCorrectionReference,
            match.OriginalDescriptorSha256,
            match.CorrectedOutputSha256,
            match.RecordedAtUtc);
    }

    private static bool IsDigest(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
}