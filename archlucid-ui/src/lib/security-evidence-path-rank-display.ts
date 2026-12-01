import type { SecurityEvidencePathRankDetail } from "@/lib/security-evidence-path-types";
import { isSecurityEvidenceStoredFieldOmission, securityEvidencePathStoredText } from "@/lib/security-evidence-path-presentation";

const RANK_EXPLANATION_SUMMARY_OMISSION = "Rank explanation summary was not stored." as const;

/** Lead with prose summary; composite sort key is advisory ordering only (UU-401). */
export function formatSecurityEvidencePathRankLead(rank: SecurityEvidencePathRankDetail): string {
  const rawSummary = rank.explanationSummary.trim();
  const summary = rawSummary.length > 0
    ? securityEvidencePathStoredText(rawSummary, RANK_EXPLANATION_SUMMARY_OMISSION)
    : "";

  if (
    summary.length > 0
    && summary !== RANK_EXPLANATION_SUMMARY_OMISSION
    && !isSecurityEvidenceStoredFieldOmission(summary)
  ) {
    return summary;
  }

  const overall = rank.dimensionProse.overall.trim();

  if (overall.length > 0 && !isSecurityEvidenceStoredFieldOmission(overall)) {
    return overall;
  }

  return "Rank explanation was not stored.";
}

export function formatSecurityEvidencePathCompositeSortKeyLine(compositeSortScore: number | null): string {
  if (compositeSortScore === null || !Number.isFinite(compositeSortScore)) {
    return "Composite sort key was not returned. Ordering only — not a percentage, probability, or live risk score.";
  }

  return `Composite sort key ${compositeSortScore.toFixed(4)}. Ordering only — not a percentage, probability, or live risk score.`;
}
