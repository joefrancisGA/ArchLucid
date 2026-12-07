import type { SponsorRoiSummary } from "@/lib/sponsor/sponsor-report-markdown";
import { formatUsd } from "@/lib/roi-assumptions";

export type SponsorRoiIdentifiedVsRealizedBuckets = {
  /** Open + needs-evidence USD — headline scope; not yet remediated. */
  identifiedPendingApprovalUsd: number | null;
  /** Remediated disposition USD — committed governance outcome. */
  realizedCommittedUsd: number | null;
  /** Whether server returned a disposition-aware basis breakdown. */
  hasBasisBreakdown: boolean;
  deferredWaivedAcceptedUsd: number | null;
};

export const SPONSOR_ROI_IDENTIFIED_PENDING_LABEL = "Identified savings (open or awaiting evidence)";
export const SPONSOR_ROI_IDENTIFIED_PENDING_DESCRIPTION =
  "Open findings and those awaiting evidence — estimated USD not yet realized through remediation.";
export const SPONSOR_ROI_REALIZED_COMMITTED_LABEL = "Findings marked remediated";
export const SPONSOR_ROI_REALIZED_COMMITTED_DESCRIPTION =
  "Findings marked remediated in the approval workflow — defensible realized value, not headline potential.";
export const SPONSOR_ROI_REALIZED_NOT_STORED_LABEL = "Realized savings were not stored.";

export const SPONSOR_ROI_REALIZED_NOT_STORED_CTA = "Open decisions & remediation";

function finiteUsd(value: unknown): number | null {
  return typeof value === "number" && Number.isFinite(value) ? value : null;
}

/** A partial set of disposition amounts does not establish a combined total. */
function sumReturnedUsd(...values: unknown[]): number | null {
  let total = 0;
  for (const value of values) {
    const amount = finiteUsd(value);
    if (amount === null) {
      return null;
    }
    total += amount;
  }
  return finiteUsd(total);
}

/** Maps sponsor-report API fields to sponsor-facing identified vs realized buckets. */
export function resolveSponsorRoiIdentifiedVsRealized(
  summary: SponsorRoiSummary,
): SponsorRoiIdentifiedVsRealizedBuckets {
  const basis = summary.basisBreakdown;

  if (basis === undefined || basis === null) {
    return {
      identifiedPendingApprovalUsd: finiteUsd(summary.totalEstimatedUsdSavings),
      realizedCommittedUsd: null,
      hasBasisBreakdown: false,
      deferredWaivedAcceptedUsd: null,
    };
  }

  return {
    identifiedPendingApprovalUsd: sumReturnedUsd(basis.openEstimatedUsd, basis.needsEvidenceUsd),
    realizedCommittedUsd: finiteUsd(basis.realizedUsd),
    hasBasisBreakdown: true,
    deferredWaivedAcceptedUsd: sumReturnedUsd(
      basis.deferredUsd, basis.waivedUsd, basis.acceptedRiskUsd, basis.rejectedNotApplicableUsd,
    ),
  };
}

export function formatSponsorRoiUsd(value: number): string {
  return formatUsd(value);
}
