namespace ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

/// <summary>FND-226 — repeatable typed evidence check with pinned baseline and comparison captures.</summary>
public static class RepeatableScopedEvidenceCheck
{
    public const string TemplatePublicIngressSinceBaseline = "securenow.public-ingress-since-baseline";
    public const string ResultMatched = "matched";
    public const string ResultKnownAbsentInScope = "known-absent-in-scope";
    public const string ResultNotAssessed = "not-assessed";
    public const string ResultInconclusive = "inconclusive";

    public sealed record TemplateRef(string TemplateId, string TemplateVersion);

    public sealed record ScopeBinding(string SubscriptionId, string BaselineCaptureId, string BaselineSelectionPolicy);

    public sealed record CaptureSlice(
        string CaptureId,
        string ProjectionSha256,
        bool Complete,
        IReadOnlyList<string> AssetIdsWithModeledPublicIngress);

    public sealed record RunRequest(TemplateRef Template, ScopeBinding Scope, CaptureSlice Baseline, CaptureSlice Comparison);

    public sealed record AssetMatch(string AssetId, string Result, IReadOnlyList<string> Citations);

    public sealed record RunResult(
        string CheckFingerprint,
        TemplateRef Template,
        ScopeBinding Scope,
        IReadOnlyList<AssetMatch> Matches,
        IReadOnlyList<string> Limitations,
        bool HistoryPreserved);

    public static RunResult Execute(RunRequest request, string authorizedSubscriptionId)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.Equals(request.Scope.SubscriptionId, authorizedSubscriptionId, StringComparison.OrdinalIgnoreCase))
        {
            return Inconclusive(request, "Authorized subscription does not match the saved check scope.");
        }

        if (!request.Baseline.Complete || !request.Comparison.Complete)
        {
            return Inconclusive(request, "Baseline or comparison capture is incomplete; visibility loss yields unknown.");
        }

        if (!string.Equals(request.Baseline.ProjectionSha256, request.Comparison.ProjectionSha256, StringComparison.Ordinal))
        {
            return Inconclusive(request, "Comparison capture uses a different projection; results are not directly comparable.");
        }

        HashSet<string> baselineAssets = new(request.Baseline.AssetIdsWithModeledPublicIngress, StringComparer.Ordinal);
        HashSet<string> comparisonAssets = new(request.Comparison.AssetIdsWithModeledPublicIngress, StringComparer.Ordinal);
        HashSet<string> allAssets = new(baselineAssets, StringComparer.Ordinal);
        allAssets.UnionWith(comparisonAssets);

        List<AssetMatch> matches = [];
        foreach (string assetId in allAssets.Order(StringComparer.Ordinal))
        {
            bool inBaseline = baselineAssets.Contains(assetId);
            bool inComparison = comparisonAssets.Contains(assetId);

            if (!inBaseline && inComparison)
            {
                matches.Add(new(assetId, ResultMatched,
                    [$"baseline:{request.Baseline.CaptureId}", $"comparison:{request.Comparison.CaptureId}"]));
                continue;
            }

            if (inBaseline && !inComparison)
            {
                matches.Add(new(assetId, ResultKnownAbsentInScope,
                    [$"baseline:{request.Baseline.CaptureId}", $"comparison:{request.Comparison.CaptureId}"]));
                continue;
            }

            if (!inBaseline && !inComparison)
            {
                matches.Add(new(assetId, ResultNotAssessed, [$"scope:{request.Scope.SubscriptionId}"]));
            }
        }

        string fingerprint = ComputeFingerprint(request.Template, request.Scope, request.Baseline.CaptureId, request.Comparison.CaptureId);
        return new(fingerprint, request.Template, request.Scope, matches, [], HistoryPreserved: true);
    }

    public static string ComputeFingerprint(TemplateRef template, ScopeBinding scope, string baselineCaptureId, string comparisonCaptureId)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(scope);
        return string.Join('|', template.TemplateId, template.TemplateVersion, scope.SubscriptionId, scope.BaselineSelectionPolicy,
            baselineCaptureId, comparisonCaptureId);
    }

    public static bool IsSameCheckDefinition(TemplateRef left, TemplateRef right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return string.Equals(left.TemplateId, right.TemplateId, StringComparison.Ordinal)
            && string.Equals(left.TemplateVersion, right.TemplateVersion, StringComparison.Ordinal);
    }

    private static RunResult Inconclusive(RunRequest request, string limitation) =>
        new(
            ComputeFingerprint(request.Template, request.Scope, request.Baseline.CaptureId, request.Comparison.CaptureId),
            request.Template,
            request.Scope,
            [],
            [limitation],
            HistoryPreserved: true);
}