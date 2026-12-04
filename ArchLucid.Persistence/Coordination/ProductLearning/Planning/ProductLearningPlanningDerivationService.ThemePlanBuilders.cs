using ArchLucid.Contracts.Abstractions.ProductLearning;
using ArchLucid.Contracts.ProductLearning;
using ArchLucid.Contracts.ProductLearning.Planning;

using ArchLucid.Core.Text;

namespace ArchLucid.Persistence.Coordination.ProductLearning.Planning;

public sealed partial class ProductLearningPlanningDerivationService
{
    private static ProductLearningImprovementThemeRecord BuildTheme(
        ProductLearningScope scope,
        string themeKey,
        ImprovementOpportunity opportunity,
        string? createdByUserId)
    {
        return new ProductLearningImprovementThemeRecord
        {
            ThemeId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            ThemeKey = themeKey,
            SourceAggregateKey = TruncateNullable(opportunity.SourceAggregateKey, ThemeKeyMaxChars),
            PatternKey = TruncateNullable(opportunity.PatternKey, ThemeKeyMaxChars),
            Title = Truncate(opportunity.Title, ProductLearningPlanningRepositoryValidation.MaxTitleLength),
            Summary = BuildThemeSummary(opportunity),
            AffectedArtifactTypeOrWorkflowArea = Truncate(
                opportunity.AffectedArtifactTypeOrWorkflowArea,
                ProductLearningPlanningRepositoryValidation.MaxTitleLength),
            SeverityBand = opportunity.Severity,
            EvidenceSignalCount = opportunity.EvidenceSignalCount,
            DistinctRunCount = opportunity.DistinctRunCount,
            AverageTrustScore = opportunity.AverageTrustScore,
            DerivationRuleVersion = DerivationRuleVersion[..Math.Min(DerivationRuleVersion.Length,
                    ProductLearningPlanningRepositoryValidation.MaxDerivationRuleVersionLength)],
            CreatedByUserId = createdByUserId
        };
    }

    private static ProductLearningImprovementPlanRecord BuildPlan(
        ProductLearningScope scope,
        Guid themeId,
        ImprovementOpportunity opportunity,
        string? createdByUserId)
    {
        const string planTitlePrefix = "Plan: ";

        string titleSeed = opportunity.Title;

        string title =
            Truncate(planTitlePrefix + titleSeed, ProductLearningPlanningRepositoryValidation.MaxTitleLength);

        if (title.Length <= planTitlePrefix.Length)

            title = Truncate(planTitlePrefix + themeId.ToString("N"), ProductLearningPlanningRepositoryValidation.MaxTitleLength);


        return new ProductLearningImprovementPlanRecord
        {
            PlanId = Guid.NewGuid(),
            TenantId = scope.TenantId,

            WorkspaceId = scope.WorkspaceId,

            ProjectId = scope.ProjectId,

            ThemeId = themeId,

            Title = title,

            Summary = Truncate(
                $"Bounded improvement draft from ranked opportunity (priorityRank={opportunity.PriorityRank}). {opportunity.Summary}",
                4_000),

            ActionSteps =
            [
                new ProductLearningImprovementPlanActionStep

                {

                    Ordinal = 1,

                    ActionType = "Review",

                    Description =
                        "Review the linked pilot signals and rollup context on the Product learning dashboard; confirm the theme still matches operational reality.",

                    AcceptanceCriteria = "Operators agree whether the pilot pattern is materially correct.",

                },
                new ProductLearningImprovementPlanActionStep

                {

                    Ordinal = 2,

                    ActionType = "Decide",

                    Description =
                        "Decide whether to file engineering work (bug, UX, governance, or agent tuning) versus documentation-only clarification.",

                    AcceptanceCriteria =
                        "A recorded decision exists in your normal backlog or governance process (outside ArchLucid automation).",

                },

                new ProductLearningImprovementPlanActionStep

                {

                    Ordinal = 3,

                    ActionType = "Close",

                    Description =
                        "When complete, deprecate this plan row in your internal process (ArchLucid does not auto-close drafts).",

                    AcceptanceCriteria = "Plan status intentionally updated outside this deterministic generator.",

                }

            ],

            PriorityScore = ProductLearningOpportunityScoring.ComputePlanPriorityScore(opportunity),

            PriorityExplanation = ProductLearningOpportunityScoring.BuildPlanPriorityExplanation(opportunity),

            CreatedByUserId = createdByUserId,
        };
    }

    private static string BuildThemeSummary(ImprovementOpportunity opportunity)
    {
        string body =
            $"Pilot feedback rollup opportunity (rank {opportunity.PriorityRank}). {opportunity.Summary}".Trim();

        const int maxSummaryUtf16Chars = 4_096;

        return ProductLearningPilotSignalRepositoryCore.TruncateForDisplay(body, maxSummaryUtf16Chars);
    }

    internal static (string Key, string? LegacyKey) NormalizeThemeKey(
        string? aggregateKey,
        string? patternFallback,
        string titleFallback)
    {
        string? raw = string.IsNullOrWhiteSpace(aggregateKey) ? patternFallback : aggregateKey;
        int limit = ThemeKeyMaxChars;

        bool titleKey = string.IsNullOrWhiteSpace(raw);
        if (titleKey)
        {
            string title = titleFallback.Trim();
            if (title.Length == 0)
                return ("opp:untitled-rollup", null);

            const string prefix = "opp:title:";
            raw = prefix + title;
            // Retain the old title-fallback budget, including its additional headroom.
            limit = prefix.Length + ThemeKeyMaxChars - 15;
        }

        string trimmed = raw!.Trim();
        string key = UnicodeTextBoundary.ScalarPrefix(trimmed, limit);
        string? legacyKey = trimmed.Length > limit && char.IsSurrogatePair(trimmed, limit - 1)
            ? trimmed[..limit]
            : null;
        return (titleKey ? key.TrimEnd() : key, legacyKey);
    }

    internal static bool ContainsThemeKey(IReadOnlySet<string> existingKeys, string key, string? legacyKey) =>
        existingKeys.Contains(key)
        || (legacyKey is not null
            && (existingKeys.Contains(legacyKey) || existingKeys.Contains(legacyKey[..^1] + '\uFFFD')));

    private static string? TruncateNullable(string? value, int maxChars)

    {

        if (string.IsNullOrWhiteSpace(value))
            return null;

        string t = value.Trim();


        return UnicodeTextBoundary.ScalarPrefix(t, maxChars);

    }

    private static string Truncate(string value, int maxChars) =>
        ProductLearningPilotSignalRepositoryCore.TruncateForDisplay(value.Trim(), maxChars);
}
