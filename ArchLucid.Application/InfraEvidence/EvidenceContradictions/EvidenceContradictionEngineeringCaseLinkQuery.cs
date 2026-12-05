using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

/// <summary>Product caller for <see cref="EvidenceContradictionWorkflow.ReadRetainedReviewAsync" />; resolves pin and digest only from the scoped findings snapshot.</summary>
public sealed class EvidenceContradictionEngineeringCaseLinkQuery(EvidenceContradictionWorkflow workflow)
    : IEvidenceContradictionEngineeringCaseLinkQuery
{
    public async Task<EvidenceContradictionEngineeringCaseLinkResponse?> TryGetAsync(
        ScopeContext scope,
        bool reviewerMayReadEngineeringCases,
        RunDetailDto runDetail,
        string findingId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(runDetail);

        if (string.IsNullOrWhiteSpace(findingId) || runDetail.Run.RunId == Guid.Empty)
            return null;

        FindingsSnapshot? snapshot = runDetail.FindingsSnapshot;

        if (snapshot is null || snapshot.RunId != runDetail.Run.RunId)
            return null;

        if (runDetail.Run.TenantId != scope.TenantId || runDetail.Run.WorkspaceId != scope.WorkspaceId
            || runDetail.Run.ScopeProjectId != scope.ProjectId)
            return null;

        Finding? finding = snapshot.ChecklistCoverage.FirstOrDefault(row =>
            string.Equals(row.FindingId, findingId.Trim(), StringComparison.Ordinal));

        if (finding is null)
            return null;

        ProjectScopeKey project = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        EvidenceContradictionReporter.EvidencePin? pin =
            EvidenceContradictionRetainedPinProperty.TryReadAuthorizedPin(snapshot, finding, project);

        if (pin is null)
            return null;

        string? digest = EvidenceContradictionRetainedPinProperty.TryReadRecordedDigest(finding);

        if (digest is null)
            return null;

        PinnedEvidenceContradictionReview? review = await workflow
            .ReadRetainedReviewAsync(pin, digest, reviewerMayReadEngineeringCases, cancellationToken)
            .ConfigureAwait(false);

        if (review is null)
            return new(null, null);

        if (review.ReviewCaseId is not Guid caseId || caseId == Guid.Empty || !reviewerMayReadEngineeringCases)
            return new(null, null);

        return new(caseId, EvidenceContradictionEngineeringCasePaths.Impacts(caseId));
    }
}