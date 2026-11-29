namespace ArchLucid.Core.Analysis;

/// <summary>Independent review and observed newer execution are separate requirements for a verified coverage gain.</summary>
public static class CoverageEngineeringReviewPolicy
{
    public const string ExpertJudgment = "expert_judgment";

    public static bool RequiresLinkedAssessment(CoverageEngineeringCase item, CoverageEngineeringReview review) =>
        item.Dimension == CoverageEngineeringSignalPolicy.ContradictionDimension
        && review.Code is ExpertJudgment or "unresolved";

    public static bool CanRecord(CoverageEngineeringCase item, string reviewerId, CoverageEngineeringReview request)
    {
        if (item.Status is not ("open" or "triaged") || string.IsNullOrWhiteSpace(reviewerId) || reviewerId.Length > 160
            || request.Rationale is not { Length: > 0 and <= 1000 } || string.IsNullOrWhiteSpace(request.Rationale))
            return false;

        if (item.Dimension == CoverageEngineeringSignalPolicy.ContradictionDimension)
        {
            return request.Code switch
            {
                "assign" => request.OwnerId is { Length: > 0 and <= 160 } && !string.IsNullOrWhiteSpace(request.OwnerId)
                    && request.ProofAssessmentId is null && request.FixtureDigest is null,
                ExpertJudgment or "unresolved" => request.OwnerId is null && request.FixtureDigest is null
                    && request.ProofAssessmentId is { } evidence && evidence != Guid.Empty,
                _ => false,
            };
        }

        return request.Code switch
        {
            "assign" => request.OwnerId is { Length: > 0 and <= 160 } && !string.IsNullOrWhiteSpace(request.OwnerId),
            "confirmed_gap" or "collection_issue" or "not_applicable" or "unresolved" =>
                request.OwnerId is null && request.ProofAssessmentId is null && request.FixtureDigest is null,
            "support_verified" => request.OwnerId is null && item.OwnerId is not null &&
                !string.Equals(item.OwnerId, reviewerId, StringComparison.OrdinalIgnoreCase) &&
                request.FixtureDigest is { Length: 64 } && request.FixtureDigest.All(Uri.IsHexDigit) &&
                request.ProofAssessmentId is { } proof && proof != Guid.Empty && proof == item.VerifiedAssessmentId &&
                item.VerifiedDimension is not null && item.VerifiedRevision > (item.GapRevision ?? 0),
            _ => false,
        };
    }
}
