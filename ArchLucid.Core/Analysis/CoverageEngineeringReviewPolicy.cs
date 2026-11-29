namespace ArchLucid.Core.Analysis;

/// <summary>Independent review and observed newer execution are separate requirements for a verified coverage gain.</summary>
public static class CoverageEngineeringReviewPolicy
{
    public static bool CanRecord(CoverageEngineeringCase item, string reviewerId, CoverageEngineeringReview request)
    {
        if (item.Status is not ("open" or "triaged") || string.IsNullOrWhiteSpace(reviewerId) || reviewerId.Length > 160
            || request.Rationale is not { Length: > 0 and <= 1000 } || string.IsNullOrWhiteSpace(request.Rationale))
            return false;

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
