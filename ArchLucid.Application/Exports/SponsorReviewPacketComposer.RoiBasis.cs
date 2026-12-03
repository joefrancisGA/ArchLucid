using System.Globalization;
using System.Text;

using ArchLucid.Application.Pilots;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Exports;
using ArchLucid.Contracts.Pilots;
using ArchLucid.Contracts.Roi;
using ArchLucid.Contracts.ValueReports;

namespace ArchLucid.Application.Exports;

public static partial class SponsorReviewPacketComposer
{
    private static void AppendSponsorArtifactEvidenceBadgeSection(
        StringBuilder sb,
        SponsorRoiSummaryResponse roiSummary,
        ArchitectureRunDetail detail)
    {
        bool isDemoTenant = ResolveIsDemoTenant(detail);

        PilotRunDeltas deltas = new() { IsDemoTenant = isDemoTenant };

        SponsorArtifactEvidenceBadgeSummary badges = SponsorArtifactEvidenceBadgeMarkdownFormatter.Resolve(
            deltas,
            new ProofPackageCompletenessResponse(),
            CreateEmptyValueReportSnapshot(),
            roiSummary.SavingsPricingBasis,
            roiSummary.CostEvidenceFreshnessStatus);

        sb.AppendLine();
        sb.AppendLine("## Sponsor artifact evidence badges");
        sb.AppendLine();
        sb.AppendLine(
            $"- **Proof package:** {SponsorReviewPacketExportHonestyCopy.ProofPackageNotLoaded}");
        sb.AppendLine(
            $"- **Evidence source:** **{badges.SourceLabel}** (`{badges.SourceToken}`)");
        sb.AppendLine(
            $"- **Evidence freshness:** **{badges.FreshnessLabel}** (`{badges.FreshnessToken}`)");

        if (badges.WarnBeforeSponsorSend)
        {
            sb.AppendLine();
            sb.AppendLine(
                "> **HOLD posture:** Stale, missing, demo-derived, or heuristic-only evidence must **not** be presented as current customer proof.");
        }
    }

    private static ValueReportSnapshot CreateEmptyValueReportSnapshot()
    {
        Guid tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid workspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        Guid projectId = Guid.Parse("33333333-3333-3333-3333-333333333333");

        return new ValueReportSnapshot(
            TenantId: tenantId,
            WorkspaceId: workspaceId,
            ProjectId: projectId,
            PeriodFromUtc: DateTimeOffset.MinValue,
            PeriodToUtc: DateTimeOffset.MinValue,
            RunStatusRows: [],
            RunsCompletedCount: 0,
            ManifestsCommittedCount: 0,
            GovernanceEventsHandledCount: 0,
            DriftAlertEventsCaughtCount: 0,
            EstimatedArchitectHoursSavedFromManifests: 0m,
            EstimatedArchitectHoursSavedFromGovernanceEvents: 0m,
            EstimatedArchitectHoursSavedFromDriftEvents: 0m,
            EstimatedTotalArchitectHoursSaved: 0m,
            EstimatedLlmCostForWindowUsd: 0m,
            EstimatedLlmCostMethodologyNote: "",
            AnnualizedHoursValueUsd: 0m,
            AnnualizedLlmCostUsd: 0m,
            BaselineAnnualSubscriptionAndOpsCostUsdFromRoiModel: 0m,
            NetAnnualizedValueVersusRoiBaselineUsd: 0m,
            RoiAnnualizedPercentVersusRoiBaseline: 0m,
            TenantBaselineReviewCycleHours: 0m,
            TenantBaselineReviewCycleSource: null,
            TenantBaselineReviewCycleCapturedUtc: null,
            MeasuredAverageReviewCycleHoursForWindow: null,
            MeasuredReviewCycleSampleSize: 0,
            ReviewCycleBaselineProvenance: ReviewCycleBaselineProvenance.NoMeasurementYet,
            ReviewCycleHoursDelta: null,
            ReviewCycleHoursDeltaPercent: null,
            FindingFeedbackNetScore: 0,
            FindingFeedbackVoteCount: 0,
            TenantBaselineManualPrepHoursPerReview: null,
            TenantBaselinePeoplePerReview: null);
    }

    private static void AppendDispositionRoiBasisSection(StringBuilder sb, SponsorRoiSummaryResponse roiSummary)
    {
        SponsorRoiBasisBreakdown? basis = roiSummary.BasisBreakdown;

        sb.AppendLine();
        sb.AppendLine("## ROI basis by disposition");
        sb.AppendLine();

        if (basis is null)
        {
            sb.AppendLine($"- {SponsorReviewPacketExportHonestyCopy.RoiBasisBreakdownNotStored}");
            return;
        }

        sb.AppendLine($"**Cost basis:** {SponsorRoiBasisBreakdown.CostBasisLabel} (not invoiced Azure cost)");
        sb.AppendLine(
            $"- **Open (estimated potential):** {basis.OpenEstimatedUsd.ToString("N2", CultureInfo.InvariantCulture)} USD");
        sb.AppendLine(
            $"- **Needs evidence:** {basis.NeedsEvidenceUsd.ToString("N2", CultureInfo.InvariantCulture)} USD");
        sb.AppendLine(
            $"- **Accepted risk:** {basis.AcceptedRiskUsd.ToString("N2", CultureInfo.InvariantCulture)} USD");
        sb.AppendLine(
            $"- **Deferred:** {basis.DeferredUsd.ToString("N2", CultureInfo.InvariantCulture)} USD");
        sb.AppendLine(
            $"- **Waived:** {basis.WaivedUsd.ToString("N2", CultureInfo.InvariantCulture)} USD");
        sb.AppendLine(
            $"- **Realized (remediated):** {basis.RealizedUsd.ToString("N2", CultureInfo.InvariantCulture)} USD");
        sb.AppendLine(
            $"- **Rejected (not applicable):** {basis.RejectedNotApplicableUsd.ToString("N2", CultureInfo.InvariantCulture)} USD");
    }

    private static void AppendRoiBasisSection(StringBuilder sb, SponsorRoiSummaryResponse roiSummary)
    {
        SponsorRoiClaimDisposition disposition = SponsorRoiPacketDispositionResolver.Resolve(roiSummary);

        sb.AppendLine("## ROI basis");
        sb.AppendLine();
        sb.AppendLine($"**ROI claim disposition:** {SponsorRoiClaimDispositionRules.DescribeLeadLine(disposition)}");
        sb.AppendLine();
        sb.AppendLine($"**Savings pricing basis:** {roiSummary.SavingsPricingBasis}");
        sb.AppendLine(
            $"**EA discount multiplier:** {roiSummary.EaDiscountMultiplier.ToString("0.####", CultureInfo.InvariantCulture)}");

        string pricingBasisNote = string.IsNullOrWhiteSpace(roiSummary.SavingsPricingBasisDescription)
            ? SponsorReviewPacketExportHonestyCopy.PricingBasisNoteNotStored
            : roiSummary.SavingsPricingBasisDescription.Trim();
        sb.AppendLine($"**Pricing basis note:** {pricingBasisNote}");

        if (string.Equals(roiSummary.SavingsPricingBasis, SponsorRoiSavingsPricingBasis.Retail, StringComparison.Ordinal)
            && roiSummary.EaDiscountMultiplier == 1.0m
            && string.IsNullOrWhiteSpace(roiSummary.SavingsPricingBasisDescription))
        {
            sb.AppendLine($"**Pricing defaults:** {SponsorReviewPacketExportHonestyCopy.TenantPricingDefaultsNotStored}");
        }

        if (!string.IsNullOrWhiteSpace(roiSummary.CostEvidenceFreshnessStatus))
        {
            sb.AppendLine(
                $"**Cost evidence freshness:** {roiSummary.CostEvidenceFreshnessStatus} (stale after {roiSummary.CostEvidenceStaleAfterDays.ToString(CultureInfo.InvariantCulture)} days)");
        }
        else
        {
            sb.AppendLine($"**Cost evidence freshness:** {SponsorReviewPacketExportHonestyCopy.CostEvidenceFreshnessNotStored}");
        }

        string savingsQualifier = disposition switch
        {
            SponsorRoiClaimDisposition.Pass => "sponsor-quotable after human redaction",
            SponsorRoiClaimDisposition.Warn => "estimate-basis — not a customer-specific savings attestation",
            SponsorRoiClaimDisposition.Hold => "internal planning only — do not circulate projected savings externally",
            _ => throw new ArgumentOutOfRangeException(nameof(disposition), disposition, null),
        };

        sb.AppendLine(
            $"**Estimated savings (USD):** {roiSummary.TotalEstimatedUsdSavings.ToString("N2", CultureInfo.InvariantCulture)} ({savingsQualifier})");
    }

    private static void AppendRealizedValueSection(StringBuilder sb, SponsorRoiSummaryResponse roiSummary)
    {
        RealizedValueSummary? realized = roiSummary.RealizedValue;

        sb.AppendLine();
        sb.AppendLine("## Realized value (computed)");
        sb.AppendLine();

        if (realized is null)
        {
            sb.AppendLine($"- {SponsorReviewPacketExportHonestyCopy.RealizedValueNotStored}");
            return;
        }

        sb.AppendLine(
            $"- **Findings remediated (30d):** {realized.FindingsRemediatedCount30Days.ToString(CultureInfo.InvariantCulture)}");

        if (realized.MedianTimeToRemediationDays is not null)
        {
            sb.AppendLine(
                $"- **Median time to remediation (days):** {realized.MedianTimeToRemediationDays.Value.ToString("0.#", CultureInfo.InvariantCulture)}");
        }
        else
        {
            sb.AppendLine(
                $"- **Median time to remediation (days):** {SponsorReviewPacketExportHonestyCopy.MedianTimeToRemediationNotStored}");
        }

        sb.AppendLine(
            $"- **Active waivers:** {realized.ActiveWaiversCount.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine(
            $"- **Waivers retired (30d):** {realized.WaiversRetiredCount30Days.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine(
            $"- **Waiver expiry reversions (30d):** {realized.WaiverExpiryReversionCount30Days.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine(
            $"- **Attested incidents avoided:** {(realized.AttestedIncidentsAvoided is null ? SponsorReviewPacketExportHonestyCopy.AttestedIncidentsAvoidedNotStored : realized.AttestedIncidentsAvoided.Value.ToString(CultureInfo.InvariantCulture))}");
        sb.AppendLine(
            $"- **Attested revenue or retention impact:** {SponsorReviewPacketExportHonestyCopy.FormatOptionalAttestedText(realized.AttestedRevenueOrRetentionImpact, SponsorReviewPacketExportHonestyCopy.AttestedRevenueOrRetentionImpactNotStored)}");
        sb.AppendLine(
            $"- **Attested reviewer time saved note:** {SponsorReviewPacketExportHonestyCopy.FormatOptionalAttestedText(realized.AttestedReviewerTimeSavedNote, SponsorReviewPacketExportHonestyCopy.AttestedReviewerTimeSavedNoteNotStored)}");
    }
}
