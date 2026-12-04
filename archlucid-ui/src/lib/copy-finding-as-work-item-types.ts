import type { FindingSemanticSupportBandValue } from "@/lib/findings/semantic-support-band-presentation";
import type { ProductLineId } from "@/lib/product-line/product-line-id";

export function workItemFormatLabel(format: WorkItemClipboardFormat): string {
  switch (format) {
    case "jiraWiki": return "Jira (wiki)";
    case "githubMarkdown": return "GitHub Issues";
    case "azureDevOpsMarkdown": return "Azure Boards";
    case "serviceNowText": return "ServiceNow (plain text)";
    case "markdown": return "Markdown";
    case "json": return "JSON (external seam)";
    default: { const exhaustive: never = format; return exhaustive; }
  }
}

/** Jira wiki link notation for named links in clipboard exports. */
export function formatWorkItemJiraLink(label: string, href: string): string {
  return `[${label}|${href}]`;
}

export type WorkItemClipboardFormat =
  | "markdown"
  | "jiraWiki"
  | "githubMarkdown"
  | "azureDevOpsMarkdown"
  | "serviceNowText"
  | "json";

/** Stable JSON envelope for external ticketing scripts (not a Jira/ServiceNow API integration). */
export type FindingWorkItemProvenanceKind = "asserted" | "inferred";

export type FindingWorkItemJsonDocument = {
  schema: "archlucid.work-item.v1";
  findingId: string;
  runId: string;
  title: string;
  severity: string;
  recommendedAction: string;
  status: string;
  ruleId: string;
  trustLabel?: string;
  trustLabelReason?: string;
  semanticSupportBand?: string;
  semanticSupportBandScorerVersion?: string;
  /** Working-mode clipboard honesty when inspect supplies coverage/provenance signals (FD-07). */
  coverageHonesty?: string;
  coverageHonestyProvenanceKind?: FindingWorkItemProvenanceKind;
  links: {
    review: string;
    finding: string;
    inspect: string;
  };
};

/** Fields assembled from inspect payload + UI labels for a full finding work item. */
export type FindingWorkItemBuildInput = {
  runId: string;
  findingId: string;
  /** `window.location.origin` in browser; SSR may pass "". */
  siteOrigin: string;
  severityLabel: string | null;
  categoryLabel: string | null;
  impactedAreaLabel: string | null;
  title: string | null;
  description: string | null;
  recommendedAction: string | null;
  decisionRuleId: string | null;
  decisionRuleName: string | null;
  evidenceExcerpts: string[];
  trustLabel?: string | null;
  trustLabelReason?: string | null;
  classification?: "DecisionGradeFinding" | "ChecklistCoverage" | null;
  /** Insight-density treatment when present (`FindingTreatment`: 0=Promote, 1=DemoteToChecklist). */
  treatment?: number | null;
  semanticSupportBand?: FindingSemanticSupportBandValue | "" | null;
  semanticSupportBandScorerVersion?: string | null;
  /** Committed manifest version from inspect payload when available. */
  manifestVersion?: string | null;
  /** Pre-rendered honesty line for Working clipboard exports (FD-07). */
  coverageHonestyLine?: string | null;
  coverageHonestyProvenanceKind?: FindingWorkItemProvenanceKind | null;
  /** When false, omit coverage honesty even if populated (Guided paste). */
  includeCoverageHonesty?: boolean;
  /** Active product shell for consumer-facing product labels (defaults to architecture). */
  productLineId?: ProductLineId;
};

/** Minimal block for per-finding table rows (aggregate explanation list / governance queue). */
export type TraceRowWorkItemInput = {
  runId: string;
  findingId: string;
  findingTitle: string | null;
  severityLabel: string | null;
  recommendedAction: string | null;
  statusLabel: string | null;
  ruleId: string | null;
  siteOrigin: string;
  trustLabel?: string | null;
  trustLabelReason?: string | null;
  classification?: "DecisionGradeFinding" | "ChecklistCoverage" | null;
  /** Insight-density treatment when present (`FindingTreatment`: 0=Promote, 1=DemoteToChecklist). */
  treatment?: number | null;
  semanticSupportBand?: FindingSemanticSupportBandValue | "" | null;
  semanticSupportBandScorerVersion?: string | null;
  /** Pre-rendered honesty line for Working clipboard exports (FC-41). */
  coverageHonestyLine?: string | null;
  /** When false, omit coverage honesty even if populated (Guided paste). */
  includeCoverageHonesty?: boolean;
  /** Active product shell for consumer-facing product labels (defaults to architecture). */
  productLineId?: ProductLineId;
};

export function na(value: string | null | undefined, missingLabel = "Not available"): string {
  const t = value?.trim();

  if (t === undefined || t === null || t.length === 0) {
    return missingLabel;
  }

  return t;
}

/** Null/undefined → omission copy; empty string → stored-empty when a label is provided. */
export function workItemStoredText(
  value: string | null | undefined,
  notStoredLabel: string,
  storedEmptyLabel?: string,
): string {
  if (value === null || value === undefined) {
    return notStoredLabel;
  }

  if (value.length === 0 && storedEmptyLabel !== undefined) {
    return storedEmptyLabel;
  }

  return value;
}

export async function writeWorkItemBodyToClipboard(text: string): Promise<boolean> {
  if (typeof navigator !== "undefined" && navigator.clipboard?.writeText) {
    try {
      await navigator.clipboard.writeText(text);

      return true;
    } catch {
      /* fall through */
    }
  }

  try {
    if (typeof document === "undefined") {
      return false;
    }

    const ta = document.createElement("textarea");
    ta.value = text;
    ta.setAttribute("aria-hidden", "true");
    document.body.appendChild(ta);
    ta.select();
    const ok = document.execCommand("copy");
    document.body.removeChild(ta);

    return ok;
  } catch {
    return false;
  }
}
