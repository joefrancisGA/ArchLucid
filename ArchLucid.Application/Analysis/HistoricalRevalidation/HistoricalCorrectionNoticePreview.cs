using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Analysis.HistoricalRevalidation;

/// <summary>Offline notice triage for a reviewed historical correction. Does not deliver customer notices.</summary>
public static class HistoricalCorrectionNoticePreview
{
    public const string NoticeRequired = "notice-required";
    public const string LogOnly = "log-only";
    public const string ReviewRequired = "review-required";

    public sealed record ReviewedCorrection(
        ProjectScopeKey Scope,
        string CorrectionId,
        HistoricalCorrectionMateriality Materiality,
        HistoricalCorrectionNoticeObligation Obligation,
        bool ScopeVerified,
        bool HumanAdjudicationPending = false);

    /// <summary>Returns a recommendation. Only reviewed inputs may establish a required notice.</summary>
    public static string Preview(
        HistoricalCorrectionMateriality materiality,
        HistoricalCorrectionNoticeObligation obligation,
        bool scopeVerified,
        bool humanAdjudicationPending = false)
    {
        if (!scopeVerified || humanAdjudicationPending)
            return ReviewRequired;

        if (obligation == HistoricalCorrectionNoticeObligation.RecordedRequired)
            return NoticeRequired;

        if (obligation == HistoricalCorrectionNoticeObligation.Unresolved
            || materiality == HistoricalCorrectionMateriality.Inconclusive)
            return ReviewRequired;

        if (obligation == HistoricalCorrectionNoticeObligation.RecordedNone
            && materiality == HistoricalCorrectionMateriality.VerifiedMaterial)
            return NoticeRequired;

        if (obligation == HistoricalCorrectionNoticeObligation.RecordedNone
            && materiality == HistoricalCorrectionMateriality.VerifiedNoChange)
            return LogOnly;

        return ReviewRequired;
    }

    /// <summary>One offline decision per exact scope and correction. Conflicting inputs cannot authorize delivery.</summary>
    public static IReadOnlyDictionary<string, string> PreviewDistinct(IReadOnlyList<ReviewedCorrection> corrections)
    {
        ArgumentNullException.ThrowIfNull(corrections);
        Dictionary<string, (HashSet<(HistoricalCorrectionMateriality Materiality, HistoricalCorrectionNoticeObligation Obligation)> Inputs, bool HumanAdjudicationPending)> grouped =
            new(StringComparer.Ordinal);

        foreach (ReviewedCorrection correction in corrections)
        {
            if (correction is null)
                throw new ArgumentException("Each correction is required.", nameof(corrections));

            if (!correction.ScopeVerified || correction.Scope is null
                || string.IsNullOrWhiteSpace(correction.CorrectionId))
                throw new ArgumentException("Each correction requires an independently verified exact scope and identity.",
                    nameof(corrections));

            string key = $"{correction.Scope.TenantId:D}|{correction.Scope.WorkspaceId:D}|{correction.Scope.ProjectId:D}|{correction.CorrectionId.Trim()}";
            if (!grouped.TryGetValue(key, out (HashSet<(HistoricalCorrectionMateriality, HistoricalCorrectionNoticeObligation)> Inputs, bool HumanAdjudicationPending) bucket))
            {
                bucket = ([], false);
                grouped[key] = bucket;
            }

            bucket.Inputs.Add((correction.Materiality, correction.Obligation));
            if (correction.HumanAdjudicationPending)
                bucket.HumanAdjudicationPending = true;

            grouped[key] = bucket;
        }

        Dictionary<string, string> result = new(StringComparer.Ordinal);
        foreach ((string key, (HashSet<(HistoricalCorrectionMateriality Materiality, HistoricalCorrectionNoticeObligation Obligation)> Inputs, bool HumanAdjudicationPending) bucket) in
                 grouped.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (bucket.Inputs.Count != 1)
            {
                result[key] = ReviewRequired;
                continue;
            }

            (HistoricalCorrectionMateriality materiality, HistoricalCorrectionNoticeObligation obligation) = bucket.Inputs.First();
            result[key] = Preview(
                materiality,
                obligation,
                scopeVerified: true,
                bucket.HumanAdjudicationPending);
        }

        return result;
    }
}