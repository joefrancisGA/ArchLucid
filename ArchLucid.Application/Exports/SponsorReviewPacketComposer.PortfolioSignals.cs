using System.Globalization;
using System.Text;

using ArchLucid.Contracts.Exports;

namespace ArchLucid.Application.Exports;

public static partial class SponsorReviewPacketComposer
{
    private static void AppendTopDecisionsSection(
        StringBuilder sb,
        IReadOnlyList<SponsorReviewPacketDecisionRow>? topDecisions,
        int omittedTopDecisionsCount = 0,
        bool reviewIdNotGuid = false)
    {
        sb.AppendLine("## First five decisions (not ranked)");
        sb.AppendLine();

        if (topDecisions is null || topDecisions.Count == 0)
        {
            sb.AppendLine(
                $"- {(reviewIdNotGuid ? SponsorReviewPacketExportHonestyCopy.DecisionRegisterReviewIdNotGuid : SponsorReviewPacketExportHonestyCopy.TopDecisionsNotStored)}");
            sb.AppendLine();
            return;
        }

        foreach (SponsorReviewPacketDecisionRow decision in topDecisions.Take(5))
        {
            string title = SponsorReviewPacketExportHonestyCopy.FormatDecisionTitle(decision.Title);
            string selectedOption = SponsorReviewPacketExportHonestyCopy.FormatSelectedOption(decision.SelectedOption);
            sb.AppendLine($"- **{title}** — {selectedOption}");

            string category = SponsorReviewPacketExportHonestyCopy.FormatDecisionCategory(decision.Category);
            sb.AppendLine($"  - Decision category: {category}");

            string confidence = string.IsNullOrWhiteSpace(decision.ConfidenceLabel)
                ? SponsorReviewPacketExportHonestyCopy.ConfidenceNotStored
                : decision.ConfidenceLabel.Trim();
            sb.AppendLine($"  - Confidence: {confidence}");

            string supportingFindingIds = string.IsNullOrWhiteSpace(decision.SupportingFindingIdsSummary)
                ? SponsorReviewPacketExportHonestyCopy.SupportingFindingIdsNotStored
                : decision.SupportingFindingIdsSummary.Trim();
            sb.AppendLine($"  - Supporting finding ids: {supportingFindingIds}");

            string rationale = SponsorReviewPacketExportHonestyCopy.FormatDecisionRationale(decision.Rationale);
            sb.AppendLine($"  - Rationale: {rationale}");

            string evidence = decision.EvidenceHref switch
            {
                null => SponsorReviewPacketExportHonestyCopy.DecisionRegisterRowHasNoEvidenceLinkField,
                _ when string.IsNullOrWhiteSpace(decision.EvidenceHref) =>
                    SponsorReviewPacketExportHonestyCopy.DecisionRegisterRowHasNoEvidenceLinkField,
                string href when href.StartsWith("/architecture/reviews/", StringComparison.Ordinal)
                    && href.EndsWith("/evidence-trace", StringComparison.Ordinal)
                    && !href.Any(c => char.IsWhiteSpace(c) || c is '(' or ')' or '<' or '>' or '\\') =>
                    $"[Open finding and source evidence]({href})",
                _ => decision.EvidenceHref.Trim(),
            };
            sb.AppendLine($"  - Evidence: {evidence}");
        }

        if (omittedTopDecisionsCount > 0)
        {
            sb.AppendLine(
                $"- {omittedTopDecisionsCount.ToString(CultureInfo.InvariantCulture)} {SponsorReviewPacketExportHonestyCopy.TopDecisionsRemainderLine}");
        }

        sb.AppendLine();
    }

    private static void AppendPortfolioSignalsSection(
        StringBuilder sb,
        SponsorReviewPacketPortfolioSignals? portfolioSignals,
        int omittedPortfolioNextActionsCount = 0)
    {
        sb.AppendLine("## Portfolio signals (snapshot at export)");
        sb.AppendLine();
        sb.AppendLine(
            $"- {SponsorReviewPacketExportHonestyCopy.PortfolioSignalsWorkspaceSnapshotDisclaimer}");
        sb.AppendLine();

        if (portfolioSignals is null)
        {
            sb.AppendLine($"- {SponsorReviewPacketExportHonestyCopy.PortfolioSignalsNotStored}");
            sb.AppendLine();
            return;
        }

        sb.AppendLine(
            $"- **Findings resolved (30d):** {portfolioSignals.ResolvedFindingsCount30Days.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine(
            $"- **Findings discovered (30d):** {portfolioSignals.NewlyDiscoveredFindingsCount30Days.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine(
            $"- **Stale architecture risks:** {portfolioSignals.StaleRiskCount.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine(
            $"- **Waivers expiring (14d):** {portfolioSignals.ExpiringWaiversCount14Days.ToString(CultureInfo.InvariantCulture)}");

        sb.AppendLine();
        sb.AppendLine("### Next actions");

        IReadOnlyList<string> nextActions = portfolioSignals.NextActions
            .Take(5)
            .Select(action => string.IsNullOrWhiteSpace(action)
                ? SponsorReviewPacketExportHonestyCopy.NextActionNotStored
                : action.Trim())
            .ToList();

        if (nextActions.Count == 0)
        {
            sb.AppendLine(
                $"- {(portfolioSignals.NextActions.Count == 0 ? SponsorReviewPacketExportHonestyCopy.PortfolioNextActionsDerivedEmpty : SponsorReviewPacketExportHonestyCopy.NextActionNotStored)}");
        }
        else
        {
            foreach (string action in nextActions)
            {
                sb.AppendLine($"- {action}");
            }
        }

        if (omittedPortfolioNextActionsCount > 0)
        {
            sb.AppendLine(
                $"- {omittedPortfolioNextActionsCount.ToString(CultureInfo.InvariantCulture)} {SponsorReviewPacketExportHonestyCopy.PortfolioNextActionsRemainderLine}");
        }

        sb.AppendLine();
    }
}
