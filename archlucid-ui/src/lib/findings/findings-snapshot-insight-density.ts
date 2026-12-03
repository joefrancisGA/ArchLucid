import type { RunDetail } from "@/types/authority";

import { coerceArchitectureFindingSeverity } from "@/lib/quick-decision-severity-labels";
import { CONTRADICTION_STATUS, isScopedContradiction, readEvidenceContradictionReview,
  type EvidenceContradictionReview } from "./evidence-contradiction-review";

export const FINDINGS_SNAPSHOT_CHECKLIST_CATEGORY_NOT_STORED =
  "Category was not stored." as const;

export const FINDINGS_SNAPSHOT_CHECKLIST_RECOMMENDATION_NOT_STORED =
  "Recommendation was not stored." as const;

export type ChecklistCoverageItem = {
  readonly findingId: string;
  readonly title: string;
  readonly category: string | null;
  readonly recommendation: string | null;
  readonly severityValue: number | null;
  readonly contradiction?: EvidenceContradictionReview;
};

export type InsightDensityCurationCounts = {
  readonly demotedToChecklistCount: number | null;
  readonly retainedFindingCount: number | null;
};

export const FINDINGS_SNAPSHOT_CHECKLIST_FINDING_TITLE_NOT_STORED =
  "Checklist title was not stored." as const;

export const INSIGHT_DENSITY_CURATION_COUNTS_NOT_STORED =
  "Curation counts were not stored." as const;

export type FindingsSnapshotInsightDensityView = {
  readonly checklistCoverage: readonly ChecklistCoverageItem[];
  readonly curation: InsightDensityCurationCounts | null;
};

function readRecord(value: unknown): Record<string, unknown> | null {
  if (value === null || typeof value !== "object") {
    return null;
  }

  return value as Record<string, unknown>;
}

function readNonNegativeInt(value: unknown): number | null {
  if (typeof value === "number" && Number.isFinite(value)) {
    return Math.max(0, Math.trunc(value));
  }

  return null;
}

function readFindingTitle(record: Record<string, unknown>): string {
  const message = typeof record.message === "string" ? record.message : "";

  if (message.length === 0) {
    return FINDINGS_SNAPSHOT_CHECKLIST_FINDING_TITLE_NOT_STORED;
  }

  const trimmed = message.trim();

  if (trimmed.length === 0) {
    return "Finding title was stored empty.";
  }

  return trimmed;
}

/** Parses TB-384 checklist rows and TB-385 curation counts from hydrated run detail `findingsSnapshot`. */
export function resolveFindingsSnapshotInsightDensityView(detail: RunDetail): FindingsSnapshotInsightDensityView {
  const snapshot = readRecord((detail as Record<string, unknown>).findingsSnapshot);

  if (snapshot === null) {
    return { checklistCoverage: [], curation: null };
  }

  const checklistRaw = snapshot.checklistCoverage;
  const checklistCoverage: ChecklistCoverageItem[] = [];

  if (Array.isArray(checklistRaw)) {
    for (const item of checklistRaw) {
      const record = readRecord(item);

      if (record === null) {
        continue;
      }

      const findingId = typeof record.findingId === "string" ? record.findingId.trim() : "";

      if (findingId.length === 0) {
        continue;
      }

      const reasoning =
        typeof record.reasoningTrace === "string" && record.reasoningTrace.trim().length > 0
          ? record.reasoningTrace.trim()
          : null;

      const scopedContradiction = isScopedContradiction(record);
      const contradiction = readEvidenceContradictionReview(record);
      const scopedRationale =
        scopedContradiction && typeof record.rationale === "string" && record.rationale.trim().length > 0
          ? record.rationale.trim()
          : null;

      checklistCoverage.push({
        findingId,
        title: scopedContradiction ? CONTRADICTION_STATUS : readFindingTitle(record),
        category:
          typeof record.category === "string" && record.category.trim().length > 0 ? record.category.trim() : null,
        recommendation: scopedRationale || reasoning,
        severityValue: coerceArchitectureFindingSeverity(record.severity),
        ...(contradiction !== null && { contradiction }),
      });
    }
  }

  const curationRaw = readRecord(snapshot.insightDensityCuration);
  let curation: InsightDensityCurationCounts | null = null;

  if (curationRaw !== null) {
    const demoted = readNonNegativeInt(curationRaw.demotedToChecklistCount);
    const retained = readNonNegativeInt(curationRaw.retainedFindingCount);

    if (demoted !== null || retained !== null) {
      curation = {
        demotedToChecklistCount: demoted,
        retainedFindingCount: retained,
      };
    }
  }

  return { checklistCoverage, curation };
}

/**
 * True when the coverage/curation disclosure has something to show — either checklist rows or a
 * non-empty curation message. Mirrors the child components' own null guards so callers can drop
 * the surrounding disclosure heading instead of rendering an empty one.
 */
export function hasFindingsSnapshotInsightDensityContent(
  view: FindingsSnapshotInsightDensityView,
): boolean {
  if (view.checklistCoverage.length > 0) {
    return true;
  }

  if (view.curation === null) {
    return false;
  }

  return formatInsightDensityCurationMessage(view.curation).length > 0;
}

const INSIGHT_DENSITY_DEMOTION_LEAD =
  "Checklist coverage stays on the package when the insight-density gate demotes a finding.";

const INSIGHT_DENSITY_TYPED_ENGINE_PROTECTED_LEAD =
  "Typed-engine insight-density scores classify findings without hiding checklist coverage on the package.";

/** Buyer-facing curation copy for TB-385 banner (empty when there is nothing to communicate). */
export function formatInsightDensityCurationMessage(curation: InsightDensityCurationCounts): string {
  const demoted = curation.demotedToChecklistCount;
  const retained = curation.retainedFindingCount;

  if (demoted === null || retained === null) {
    return INSIGHT_DENSITY_CURATION_COUNTS_NOT_STORED;
  }

  const parts: string[] = [];

  if (demoted > 0) {
    parts.push(
      `${INSIGHT_DENSITY_DEMOTION_LEAD} ArchLucid moved ${demoted} low-specificity ${demoted === 1 ? "observation" : "observations"} to the coverage checklist (not decision-grade findings on this package).`,
    );
  }

  if (retained > 0) {
    if (demoted > 0) {
      parts.push(
        `ArchLucid retained ${retained} decision-grade ${retained === 1 ? "finding" : "findings"} on this package.`,
      );
    } else {
      parts.push(
        `${INSIGHT_DENSITY_TYPED_ENGINE_PROTECTED_LEAD} ArchLucid retained ${retained} decision-grade ${retained === 1 ? "finding" : "findings"} after insight-density curation.`,
      );
    }
  }

  return parts.join(" ");
}
