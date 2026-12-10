import {
  SECURITY_EVIDENCE_PATH_RANK_AUTHORITY_WITHHOLD_READER,
  shouldSuppressAuthoritativeExposureClaims,
} from "@/lib/security-evidence-path-authority-display";
import { formatRemediationPriorityReaderSentence } from "@/lib/remediation-priority-reader-sentence";
import type { AttackerSecurityStatePathAuthority } from "@/lib/security-evidence-path-types";

export const REMEDIATION_PRIORITY_AUTHORITY_WITHHOLD_READER =
  "Priority scores are ordering only for this row. The cited evidence path has not earned authoritative exposure claims under state-aware feasibility." as const;

export function formatRemediationPriorityReaderSurfaceSentence(
  breakdownJson: string,
  authority: AttackerSecurityStatePathAuthority | null | undefined,
): string {
  if (shouldSuppressAuthoritativeExposureClaims(authority)) {
    return REMEDIATION_PRIORITY_AUTHORITY_WITHHOLD_READER;
  }

  return formatRemediationPriorityReaderSentence(breakdownJson);
}

/** When a finding row suppresses exposure claims, reuse the path-rank withhold copy for cross-surface consistency in inspect handoffs. */
export function remediationPriorityPathRankReaderFallbackWhenWithheld(
  authority: AttackerSecurityStatePathAuthority | null | undefined,
): string | null {
  if (!shouldSuppressAuthoritativeExposureClaims(authority)) {
    return null;
  }

  return SECURITY_EVIDENCE_PATH_RANK_AUTHORITY_WITHHOLD_READER;
}