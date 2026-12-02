import type { SecurityEvidencePathRankDetail } from "@/lib/security-evidence-path-types";
import {
  formatSecurityEvidencePathDimensionLine,
  isSecurityEvidenceStoredFieldOmission,
  securityEvidencePathStoredText,
} from "@/lib/security-evidence-path-presentation";

const RANK_EXPLANATION_SUMMARY_OMISSION = "Rank explanation summary was not stored." as const;
const NEXT_STORED_PATH_RANK_CONTEXT_OMISSION = "Next stored path rank context was not stored." as const;
const EXECUTIVE_SUMMARY_OMISSION = "Executive summary was not stored." as const;
const RECOMMENDED_CHANGE_OMISSION = "Recommended change was not stored." as const;

/** Reader-facing overall rank prose, or null when the API stored omission or stored-empty honesty. */
export function formatSecurityEvidencePathRankOverallProse(overall: string): string | null {
  const trimmed = overall.trim();

  if (isWithheldRankHonestyProse(trimmed)) {
    return null;
  }

  return trimmed;
}


/** Reader-facing next-stored path rank context, or null when the API stored omission or stored-empty honesty. */
export function formatSecurityEvidencePathRankNextStoredContext(value: string): string | null {
  const raw = value.trim();

  if (raw.length === 0) {
    return null;
  }

  const normalized = securityEvidencePathStoredText(raw, NEXT_STORED_PATH_RANK_CONTEXT_OMISSION);

  if (
    normalized === NEXT_STORED_PATH_RANK_CONTEXT_OMISSION
    || isWithheldRankHonestyProse(normalized)
  ) {
    return null;
  }

  return normalized;
}

/** Stored rank rule line from explanationSummary, or null when the API stored omission or stored-empty honesty. */
export function formatSecurityEvidencePathRankRuleLine(explanationSummary: string): string | null {
  const rawSummary = explanationSummary.trim();
  const summary = rawSummary.length > 0
    ? securityEvidencePathStoredText(rawSummary, RANK_EXPLANATION_SUMMARY_OMISSION)
    : "";

  if (
    summary.length > 0
    && summary !== RANK_EXPLANATION_SUMMARY_OMISSION
    && !isWithheldRankHonestyProse(summary)
  ) {
    return summary;
  }

  return null;
}

/** Lead with prose summary; composite sort key is advisory ordering only (UU-401). */

/** Reader-facing explanation executive summary, or null when the API stored omission or stored-empty honesty. */
export function formatSecurityEvidencePathExplanationExecutiveSummary(value: string): string | null {
  const raw = value.trim();

  if (raw.length === 0) {
    return null;
  }

  const normalized = securityEvidencePathStoredText(raw, EXECUTIVE_SUMMARY_OMISSION);

  if (normalized === EXECUTIVE_SUMMARY_OMISSION || isWithheldRankHonestyProse(normalized)) {
    return null;
  }

  return normalized;
}


export function listSecurityEvidencePathExplanationHypothesisLines(hypotheses: readonly string[]): string[] {
  return hypotheses
    .map((hypothesis) => hypothesis.trim())
    .filter((hypothesis) => hypothesis.length > 0 && !isWithheldRankHonestyProse(hypothesis));
}

export function formatSecurityEvidencePathExplanationRecommendedChangeLine(recommendedChange: string): string | null {
  const raw = recommendedChange.trim();

  if (raw.length === 0) {
    return null;
  }

  const normalized = securityEvidencePathStoredText(raw, RECOMMENDED_CHANGE_OMISSION);

  if (normalized === RECOMMENDED_CHANGE_OMISSION || isWithheldRankHonestyProse(normalized)) {
    return null;
  }

  return `Recommended change: ${normalized}`;
}


/** Reader-facing model output rejection copy, or null when omitted or stored-empty honesty. */
export function formatSecurityEvidencePathExplanationModelOutputRejectionLine(
  modelOutputRejection: string | null | undefined,
): string | null {
  if (modelOutputRejection == null) {
    return null;
  }

  const trimmed = modelOutputRejection.trim();

  if (isWithheldRankHonestyProse(trimmed)) {
    return null;
  }

  return trimmed;
}

export function formatSecurityEvidencePathExplanationCitedEvidenceLine(citedEvidenceRefs: readonly string[]): string | null {
  const refs = citedEvidenceRefs.map((ref) => ref.trim()).filter((ref) => ref.length > 0);

  if (refs.length === 0) {
    return null;
  }

  return `Cited evidence: ${refs.join(", ")}`;
}

export function formatSecurityEvidencePathRankLead(rank: SecurityEvidencePathRankDetail): string {
  const ruleLine = formatSecurityEvidencePathRankRuleLine(rank.explanationSummary);

  if (ruleLine !== null) {
    return ruleLine;
  }

  const overallProse = formatSecurityEvidencePathRankOverallProse(rank.dimensionProse.overall);

  if (overallProse !== null) {
    return overallProse;
  }

  return "Rank explanation was not stored.";
}


function isWithheldRankHonestyProse(value: string): boolean {
  const trimmed = value.trim();

  if (trimmed.length === 0) {
    return true;
  }

  if (isSecurityEvidenceStoredFieldOmission(trimmed)) {
    return true;
  }

  if (trimmed.endsWith(" was stored empty.") || trimmed.endsWith(" was stored empty")) {
    return true;
  }

  return false;
}

/** Reader-facing per-dimension rank prose, or null when the API stored omission or stored-empty honesty. */
export function formatSecurityEvidencePathRankDimensionLine(label: string, value: string): string | null {
  if (isWithheldRankHonestyProse(value)) {
    return null;
  }

  return formatSecurityEvidencePathDimensionLine(label, value);
}


export type SecurityEvidencePathRankDimensionEntry = {
  readonly key: string;
  readonly label: string;
  readonly value: string;
};

/** Dimension list lines with withheld honesty entries removed entirely. */
export function listSecurityEvidencePathRankDimensionLines(
  entries: ReadonlyArray<SecurityEvidencePathRankDimensionEntry>,
): ReadonlyArray<{ readonly key: string; readonly line: string }> {
  const lines: Array<{ key: string; line: string }> = [];

  for (const entry of entries) {
    const line = formatSecurityEvidencePathRankDimensionLine(entry.label, entry.value);

    if (line !== null) {
      lines.push({ key: entry.key, line });
    }
  }

  return lines;
}

export function formatSecurityEvidencePathCompositeSortKeyLine(compositeSortScore: number | null): string {
  if (compositeSortScore === null || !Number.isFinite(compositeSortScore)) {
    return "Composite sort key was not returned. Ordering only — not a percentage, probability, or live risk score.";
  }

  return `Composite sort key ${compositeSortScore.toFixed(4)}. Ordering only — not a percentage, probability, or live risk score.`;
}
