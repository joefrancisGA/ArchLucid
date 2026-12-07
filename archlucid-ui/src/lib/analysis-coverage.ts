import type { components } from "@/lib/api-types.generated";

export type ResourceAnalysisCoverageDetail = components["schemas"]["ResourceAnalysisCoverageDetail"];

/** A selected capture must not inherit another capture's detail or its verdict. */
export function matchesSelectedCoverageArtifact(
  detail: ResourceAnalysisCoverageDetail | null | undefined,
  expectedArtifactId: string | null | undefined,
): boolean {
  if (expectedArtifactId == null) return true;

  const expected = expectedArtifactId.trim().toLowerCase();
  return expected.length > 0 && expected !== "00000000-0000-0000-0000-000000000000"
    && typeof detail?.evidenceArtifactId === "string"
    && detail.evidenceArtifactId.trim().toLowerCase() === expected;
}

export const UNRESOLVED_EVIDENCE_CONFLICT = "unresolved_evidence_conflict";

export const EVIDENCE_CONFLICT_GUIDANCE = [
  "Potential impact is conditional on which observation applies. Exposure is not established.",
  "The evidence supports neither a definitive adverse finding nor a finding of no exposure.",
  "Ask an authorized reviewer to compare both receipts and verify the scoped property read-only.",
  "A reviewer decision is human judgment, not deterministic proof.",
] as const;

/** Applies to the recorded inventory, not just to any one presentation of it. */
export const PARTIAL_INVENTORY_EVIDENCE_NOTICE =
  "Inventory may omit resources and relationships. This evidence does not establish absence of risk.";

export function coverageTokenLabel(value: string): string {
  const label = value.replaceAll("_", " ");
  return label.length > 0 ? label[0].toUpperCase() + label.slice(1) : "Unknown";
}

/** Additive response fields. Older responses and unrecognized states fail closed. */
export type AnalysisCoverage = {
  readonly state?: string;
  readonly freshness?: string;
  readonly evidenceAsOfUtc?: string;
  readonly recovery?: string;
  readonly advisoryOnlyDegradation?: boolean;
  readonly canAssertAbsence?: boolean;
  readonly reasonCodes?: readonly string[];
  readonly missingSources?: readonly string[];
  readonly resourceCoverage?: ResourceAnalysisCoverageDetail | null;
};

export function readAnalysisCoverage(parent: unknown): AnalysisCoverage | null {
  if (typeof parent !== "object" || parent === null || !("analysisCoverage" in parent)) {
    return null;
  }

  const value = parent.analysisCoverage;
  if (typeof value !== "object" || value === null) {
    return null;
  }

  return value;
}

export function hasUnresolvedConflictRow(detail: ResourceAnalysisCoverageDetail | null | undefined): boolean {
  return detail?.schema === 1 && typeof detail.evidenceArtifactId === "string"
    && detail.evidenceArtifactId.trim().length > 0
    && detail.evidenceArtifactId !== "00000000-0000-0000-0000-000000000000"
    && Array.isArray(detail.rows)
    && detail.rows.some((row) => row?.reason === UNRESOLVED_EVIDENCE_CONFLICT);
}

export function hasUnresolvedEvidenceConflict(coverage: AnalysisCoverage | null | undefined): boolean {
  return (Array.isArray(coverage?.reasonCodes) && coverage.reasonCodes.includes(UNRESOLVED_EVIDENCE_CONFLICT))
    || hasUnresolvedConflictRow(coverage?.resourceCoverage);
}

export function canAssertScopedAbsence(coverage: AnalysisCoverage | null | undefined): boolean {
  return !hasUnresolvedEvidenceConflict(coverage)
    && coverage?.canAssertAbsence === true && coverage.state === "complete"
    && (!coverage.resourceCoverage || (coverage.resourceCoverage.schema === 1
      && ["complete", "not_applicable"].includes(coverage.resourceCoverage.state)))
    && (coverage.freshness === "historical" || coverage.freshness === "current");
}

export function presentAnalysisCoverage(coverage: AnalysisCoverage | null | undefined) {
  if (hasUnresolvedEvidenceConflict(coverage)) {
    return {
      kind: "needs-attention",
      label: "Evidence conflict unresolved",
      detail: "The recorded evidence does not support a definitive conclusion.",
    } as const;
  }

  if (coverage?.freshness === "stale" || coverage?.state === "stale") {
    return { kind: "needs-attention", label: "Stale evidence", detail: "This evidence cannot establish current coverage." } as const;
  }

  if (canAssertScopedAbsence(coverage)) {
    return coverage?.freshness === "historical"
      ? { kind: "ready", label: "Historical coverage complete", detail: "Applies only to the recorded evidence, not the current environment." } as const
      : { kind: "ready", label: "Coverage complete", detail: "Applies only to the evaluated scope." } as const;
  }

  if (coverage?.recovery === "retry_exhausted") {
    return { kind: "needs-attention", label: "Retry budget exhausted", detail: "Available results do not establish absence." } as const;
  }

  switch (coverage?.state) {
    case "pending":
      return { kind: "in-progress", label: "Analysis pending", detail: "New results may appear when analysis completes." } as const;
    case "failed":
      return { kind: "needs-attention", label: "Analysis failed", detail: "Available results do not establish absence." } as const;
    case "incomplete":
      return {
        kind: "needs-attention",
        label: coverage.advisoryOnlyDegradation ? "Advisory coverage incomplete" : "Coverage incomplete",
        detail: "Available results do not establish absence.",
      } as const;
    case "not_applicable":
      return { kind: "neutral", label: "Analysis not applicable", detail: "This analysis did not apply to the recorded scope." } as const;
    default:
      return { kind: "neutral", label: "Coverage unverified", detail: "Available results do not establish absence." } as const;
  }
}

const sources: Readonly<Record<string, string>> = {
  finding_engines: "finding engines",
  requirement_comparison: "requirement comparison",
  inventory_capture: "inventory capture",
  path_engines: "path engines",
  path_ranking: "path ranking",
  resource_analysis: "resource analysis",
};

export function analysisCoverageDetails(coverage: AnalysisCoverage | null | undefined): readonly string[] {
  if (!coverage) {
    return [];
  }

  const details: string[] = [];
  const gaps = Array.isArray(coverage.missingSources)
    ? [...new Set(coverage.missingSources.filter((source) =>
        typeof source === "string" && Object.hasOwn(sources, source)).map((source) => sources[source]))]
    : [];
  if (gaps.length > 0) {
    details.push(`Coverage gaps include ${gaps.join(", ")}.`);
  }
  if (gaps.includes(sources.inventory_capture) && !canAssertScopedAbsence(coverage)) {
    details.push(PARTIAL_INVENTORY_EVIDENCE_NOTICE);
  }

  if (coverage.recovery === "recovered") {
    details.push("Analysis completed after recovery.");
  } else if (coverage.recovery === "retry_exhausted" && presentAnalysisCoverage(coverage).label !== "Retry budget exhausted") {
    details.push("Analysis exhausted its retry budget.");
  }

  return details;
}

export type SecurityEvidencePathAttackPathReportSnapshot = {
  readonly snapshotId?: string;
  readonly analysisCoverage?: AnalysisCoverage | null;
};

/** Rejects cross-snapshot or mismatched evidence pins before mounting scoped coverage UI. */
export function isVerifiedSecurityEvidencePathReportForSnapshot(
  snapshotId: string,
  data: SecurityEvidencePathAttackPathReportSnapshot | null | undefined,
): boolean {
  const expectedId = snapshotId.trim().toLowerCase();

  if (expectedId.length === 0) {
    return false;
  }

  const reportSnapshotId = data?.snapshotId?.trim().toLowerCase() ?? "";

  if (reportSnapshotId !== expectedId) {
    return false;
  }

  const coverage = data?.analysisCoverage;

  if (coverage == null) {
    return false;
  }

  const resourceCoverage = coverage.resourceCoverage;
  const artifactId = resourceCoverage?.evidenceArtifactId;

  if (resourceCoverage != null && (typeof artifactId !== "string"
    || artifactId.trim().toLowerCase() !== expectedId)) {
    return false;
  }

  return true;
}

export function readVerifiedSnapshotResourceCoverageFromAttackPathReport(
  snapshotId: string,
  data: SecurityEvidencePathAttackPathReportSnapshot | null | undefined,
): ResourceAnalysisCoverageDetail | null {
  if (!isVerifiedSecurityEvidencePathReportForSnapshot(snapshotId, data)) {
    return null;
  }

  return data?.analysisCoverage?.resourceCoverage ?? null;
}
