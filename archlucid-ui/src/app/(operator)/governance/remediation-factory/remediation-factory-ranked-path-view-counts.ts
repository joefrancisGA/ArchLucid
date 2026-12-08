import { resolveRemediationFactoryPathViewForRankedPath } from "@/lib/governance/remediation-factory-path-view";
import type { SecurityEvidencePathRankSummary } from "@/lib/security-evidence-path-types";

export type RemediationFactoryRankedPathViewCounts = {
  readonly all: number;
  readonly publicExposure: number;
  readonly privilege: number;
  readonly insufficientEvidence: number;
  readonly aiAgentExposure: number;
  readonly retrievalStoreWriteExposure: number;
  readonly aiEgressExposure: number;
  readonly aiDeclaredInfluenceExposure: number;
};

export type RemediationFactoryRankedPathViewValue =
  | "all"
  | "public-exposure"
  | "privilege"
  | "insufficient-evidence"
  | "ai-agent-exposure"
  | "retrieval-store-write-exposure"
  | "ai-egress-exposure"
  | "declared-influence-exposure";

export function isRemediationFactoryRankedPathViewFiltered(
  pathView: string,
): pathView is Exclude<RemediationFactoryRankedPathViewValue, "all"> {
  const normalized = normalizeRemediationFactoryPathViewQuery(pathView);

  return (
    normalized === "public-exposure"
    || normalized === "privilege"
    || normalized === "insufficient-evidence"
    || normalized === "ai-agent-exposure"
    || normalized === "retrieval-store-write-exposure"
    || normalized === "ai-egress-exposure"
    || normalized === "declared-influence-exposure"
  );
}

/** Insufficient evidence is its own view. A reachability or privilege path in that band is not also a kind view. */
export function remediationFactoryRankedPathMatchesView(
  view: RemediationFactoryRankedPathViewValue,
  row: SecurityEvidencePathRankSummary,
): boolean {
  if (view === "all") {
    return true;
  }

  if (view === "ai-agent-exposure") {
    return row.aiAgentExposure === true;
  }

  if (view === "retrieval-store-write-exposure") {
    return row.aiRetrievalStoreWriteExposure === true;
  }

  if (view === "ai-egress-exposure") {
    return row.aiEgressExposure === true;
  }

  if (view === "declared-influence-exposure") {
    return row.aiDeclaredInfluenceExposure === true;
  }

  return resolveRemediationFactoryPathViewForRankedPath(row) === view;
}

export function computeRemediationFactoryRankedPathViewCounts(
  rows: ReadonlyArray<SecurityEvidencePathRankSummary>,
): RemediationFactoryRankedPathViewCounts {
  return {
    all: rows.length,
    publicExposure: rows.filter((row) => remediationFactoryRankedPathMatchesView("public-exposure", row)).length,
    privilege: rows.filter((row) => remediationFactoryRankedPathMatchesView("privilege", row)).length,
    insufficientEvidence: rows.filter((row) => remediationFactoryRankedPathMatchesView("insufficient-evidence", row)).length,
    aiAgentExposure: rows.filter((row) => remediationFactoryRankedPathMatchesView("ai-agent-exposure", row)).length,
    retrievalStoreWriteExposure: rows.filter((row) =>
      remediationFactoryRankedPathMatchesView("retrieval-store-write-exposure", row)).length,
    aiEgressExposure: rows.filter((row) => remediationFactoryRankedPathMatchesView("ai-egress-exposure", row)).length,
    aiDeclaredInfluenceExposure: rows.filter((row) =>
      remediationFactoryRankedPathMatchesView("declared-influence-exposure", row)).length,
  };
}

export function normalizeRemediationFactoryPathViewQuery(
  value: string | null,
): RemediationFactoryRankedPathViewValue {
  const trimmed = value?.trim().toLowerCase() ?? "";

  if (
    trimmed === "public-exposure"
    || trimmed === "privilege"
    || trimmed === "insufficient-evidence"
    || trimmed === "ai-agent-exposure"
    || trimmed === "retrieval-store-write-exposure"
    || trimmed === "ai-egress-exposure"
    || trimmed === "declared-influence-exposure"
  ) {
    return trimmed;
  }

  return "all";
}
/** True when the query string already matches the canonical pathView param for the chosen view. */
export function remediationFactoryPathViewQueryIsCanonical(
  rawQuery: string | null,
  catalogValue: RemediationFactoryRankedPathViewValue,
): boolean {
  if (catalogValue === "all") {
    return rawQuery == null || rawQuery.length === 0;
  }
  return rawQuery === catalogValue;
}
export function shouldSkipRemediationFactoryPathViewNavigation(
  nextValue: RemediationFactoryRankedPathViewValue,
  normalizedCurrent: RemediationFactoryRankedPathViewValue,
  rawQuery: string | null,
): boolean {
  if (nextValue !== normalizedCurrent) { return false; }
  return remediationFactoryPathViewQueryIsCanonical(rawQuery, nextValue);
}


export function remediationFactoryRankedPathMatchesSelectedPathId(
  rowPathId: string,
  selectedPathId: string | null,
): boolean {
  const selected = selectedPathId?.trim() ?? "";

  if (selected.length === 0) {
    return false;
  }

  return rowPathId.trim() === selected;
}

export function remediationFactoryRankedFindingMatchesSelectedFindingId(
  rowFindingId: string,
  selectedFindingId: string | null,
): boolean {
  return remediationFactoryRankedPathMatchesSelectedPathId(rowFindingId, selectedFindingId);
}

export function remediationFactoryRankedPathViewFilteredCount(
  view: RemediationFactoryRankedPathViewValue,
  counts: RemediationFactoryRankedPathViewCounts,
): number {
  switch (view) {
    case "all":
      return counts.all;
    case "public-exposure":
      return counts.publicExposure;
    case "privilege":
      return counts.privilege;
    case "insufficient-evidence":
      return counts.insufficientEvidence;
    case "ai-agent-exposure":
      return counts.aiAgentExposure;
    case "retrieval-store-write-exposure":
      return counts.retrievalStoreWriteExposure;
    case "ai-egress-exposure":
      return counts.aiEgressExposure;
    case "declared-influence-exposure":
      return counts.aiDeclaredInfluenceExposure;
    default: {
      const _exhaustive: never = view;

      return _exhaustive;
    }
  }
}
