import type { ArchitectureDecisionRegisterEntry } from "@/lib/api/governance-stickiness-api";
import {
  buildSemanticSupportBandExportStamp,
  resolveSupportingFindingSemanticSupportBands,
  type SemanticSupportBandExportStamp,
} from "@/lib/findings/finding-semantic-support-band-export";
import { normalizeTemporalConclusionHold } from "@/lib/findings/finding-temporal-conclusion-hold";
import type { FindingSemanticSupportBandValue } from "@/lib/findings/semantic-support-band-presentation";
import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";
import type { StructuralExecutionModeInput } from "@/lib/structural-execution-mode";

export const DECISION_REGISTER_EXPORT_DISPOSITION_HONESTY_HEADER =
  "Disposition honesty: confidenceSource and buyerConfidenceSource describe how each row's confidence was determined — do not treat Unknown or heuristic basis as evidence-backed without review.";

export const DECISION_REGISTER_EXPORT_TEMPORAL_EVIDENCE_NOTICE =
  "Historical decisions only. Recorded confidence and citations are not decision-grade evidence of current conditions.";

export const DECISION_REGISTER_EXPORT_SUPPORTING_FINDING_IDS_NOT_STORED =
  "Supporting finding ids were not stored." as const;

export type DecisionRegisterExportContext = {
  readonly runId?: string;
  readonly manifestId?: string;
  readonly findingsSnapshotId?: string;
  readonly findings?: readonly QuickDecisionFinding[];
  readonly structuralExecutionMode?: StructuralExecutionModeInput;
};

export type DecisionRegisterExportSemanticSupportBandStampDocument = {
  readonly scorerVersion: string;
  readonly supported: number;
  readonly unchecked: number;
  readonly unsupported: number;
  readonly notScored: number;
  readonly decisionGradeTotal: number;
  readonly stampLine: string | null;
};

export type DecisionRegisterExportDocument = {
  readonly schema: "archlucid.decision-register-export.v1";
  readonly exportedAtUtc: string;
  readonly dispositionHonesty: string;
  readonly temporalEvidenceNotice: string;
  readonly decisionCount: number;
  readonly semanticSupportBandStamp?: DecisionRegisterExportSemanticSupportBandStampDocument;
  readonly decisions: readonly DecisionRegisterExportRow[];
};

export type DecisionRegisterExportRow = {
  readonly decisionId: string;
  readonly title: string;
  readonly category: string;
  readonly selectedOption: string;
  readonly rationale: string;
  readonly confidence: string;
  readonly confidenceSource: string;
  readonly buyerConfidenceSource: string;
  readonly recordedAtUtc: string;
  readonly runId: string;
  readonly manifestId: string;
  readonly supportingFindingIds: readonly string[] | null;
  readonly temporalEvidenceStatus: "held" | "not-verified";
  readonly supportingFindingSemanticSupportBands?: Record<string, FindingSemanticSupportBandValue>;
};

function escapeCsvCell(value: string): string {
  if (value.includes(",") || value.includes('"') || value.includes("\n") || value.includes("\r")) {
    return `"${value.replaceAll('"', '""')}"`;
  }

  return value;
}

function formatConfidence(decision: ArchitectureDecisionRegisterEntry): string {
  if (decision.confidence !== null && decision.confidence !== undefined) {
    return String(decision.confidence);
  }

  return "Decision confidence was not stored.";
}

function formatDispositionSource(
  value: string | null | undefined,
  missingValue: string,
  storedEmptyValue: string,
): string {
  if (value === null || value === undefined) {
    return missingValue;
  }

  const trimmed = value.trim();

  if (trimmed.length === 0) {
    return storedEmptyValue;
  }

  return trimmed;
}

function mapSemanticSupportBandStampDocument(
  stamp: SemanticSupportBandExportStamp,
): DecisionRegisterExportSemanticSupportBandStampDocument {
  return {
    scorerVersion: stamp.scorerVersion,
    supported: stamp.counts.supported,
    unchecked: stamp.counts.unchecked,
    unsupported: stamp.counts.unsupported,
    notScored: stamp.counts.notScored,
    decisionGradeTotal: stamp.counts.decisionGradeTotal,
    stampLine: stamp.stampLine,
  };
}

function removeHeldFindingsFromSemanticContext(
  findings: readonly QuickDecisionFinding[],
  boundHeldIds: Iterable<string> = [],
): readonly QuickDecisionFinding[] {
  const findingKey = (finding: QuickDecisionFinding) => normalizeScopedId(finding.findingId);
  // Whitespace-only finding ids normalize to "" and must not count as held keys.
  const heldIds = new Set(findings
    .filter(finding => normalizeTemporalConclusionHold(finding.temporalConclusionHold) !== null)
    .map(findingKey)
    .filter(Boolean));
  for (const id of boundHeldIds) {
    const normalized = normalizeScopedId(id);
    if (normalized) {
      heldIds.add(normalized);
    }
  }
  // A duplicate without a marker cannot override a hold on the same citation.
  return heldIds.size === 0 ? findings : findings.filter(finding => !heldIds.has(findingKey(finding)));
}

/** Trim + lowercase for scoped ids (run, manifest, findings snapshot, finding citations). */
function normalizeScopedId(id: string | null | undefined): string {
  return id?.trim().toLowerCase() ?? "";
}

/** Case-insensitive equality for scoped ids after shared normalization. */
function sameScopedId(left: string | null | undefined, right: string | null | undefined): boolean {
  const leftId = normalizeScopedId(left);
  const rightId = normalizeScopedId(right);
  if (!leftId || !rightId) {
    return false;
  }

  return leftId === rightId;
}

function matchesManifest(decision: ArchitectureDecisionRegisterEntry, context?: DecisionRegisterExportContext): boolean {
  const contextRunId = normalizeScopedId(context?.runId);
  const contextManifestId = normalizeScopedId(context?.manifestId);
  const contextFindingsSnapshotId = normalizeScopedId(context?.findingsSnapshotId);

  if (!contextRunId || !contextManifestId || !contextFindingsSnapshotId) {
    return false;
  }

  // Context IDs are already normalized; sameScopedId still normalizes decision IDs once each.
  return sameScopedId(decision.runId, contextRunId)
    && sameScopedId(decision.manifestId, contextManifestId)
    && sameScopedId(decision.findingsSnapshotId, contextFindingsSnapshotId);
}

export function mapDecisionRegisterExportRows(
  decisions: readonly ArchitectureDecisionRegisterEntry[],
  context?: DecisionRegisterExportContext,
): DecisionRegisterExportRow[] {
  return decisions.map((decision) => {
    const heldIds = decision.temporallyHeldSupportingFindingIds ?? [];
    const findings = matchesManifest(decision, context)
      ? removeHeldFindingsFromSemanticContext(context?.findings ?? [], heldIds)
      : [];
    const supportingFindingIds =
      decision.supportingFindingIds === undefined || decision.supportingFindingIds === null
        ? null
        : [...decision.supportingFindingIds];
    const supportingFindingSemanticSupportBands =
      findings.length === 0 || supportingFindingIds === null
        ? undefined
        : resolveSupportingFindingSemanticSupportBands(supportingFindingIds, findings);

    return {
      decisionId: decision.decisionId,
      title: decision.title,
      category: decision.category,
      selectedOption: decision.selectedOption,
      rationale: decision.rationale,
      confidence: formatConfidence(decision),
      confidenceSource: formatDispositionSource(
        decision.confidenceSource,
        "Confidence source was not stored.",
        "Confidence source was stored empty.",
      ),
      buyerConfidenceSource: formatDispositionSource(
        decision.buyerConfidenceSource,
        "Buyer confidence source was not stored.",
        "Buyer confidence source was stored empty.",
      ),
      recordedAtUtc: decision.recordedAtUtc,
      runId: decision.runId,
      manifestId: decision.manifestId,
      supportingFindingIds,
      // A historical hold can be authoritative for that manifest, never for current conditions.
      temporalEvidenceStatus: heldIds.some(id => supportingFindingIds?.includes(id)) ? "held" : "not-verified",
      ...(supportingFindingSemanticSupportBands !== undefined
      && Object.keys(supportingFindingSemanticSupportBands).length > 0
        ? { supportingFindingSemanticSupportBands }
        : {}),
    };
  });
}

export function buildDecisionRegisterExportDocument(
  decisions: readonly ArchitectureDecisionRegisterEntry[],
  context?: DecisionRegisterExportContext,
): DecisionRegisterExportDocument {
  const matching = decisions.filter(decision => matchesManifest(decision, context));
  const citedIds = new Set(
    matching.flatMap(decision => decision.supportingFindingIds ?? [])
      .map(normalizeScopedId)
      .filter(Boolean),
  );
  const findings = removeHeldFindingsFromSemanticContext(
    (context?.findings ?? []).filter(finding => citedIds.has(normalizeScopedId(finding.findingId))),
    matching.flatMap(decision => decision.temporallyHeldSupportingFindingIds ?? []),
  );
  const semanticStamp =
    findings.length === 0
      ? null
      : buildSemanticSupportBandExportStamp(findings, context?.structuralExecutionMode);

  return {
    schema: "archlucid.decision-register-export.v1",
    exportedAtUtc: new Date().toISOString(),
    dispositionHonesty: DECISION_REGISTER_EXPORT_DISPOSITION_HONESTY_HEADER,
    temporalEvidenceNotice: DECISION_REGISTER_EXPORT_TEMPORAL_EVIDENCE_NOTICE,
    decisionCount: decisions.length,
    ...(semanticStamp === null
      ? {}
      : { semanticSupportBandStamp: mapSemanticSupportBandStampDocument(semanticStamp) }),
    decisions: mapDecisionRegisterExportRows(decisions, context),
  };
}

export function formatDecisionRegisterExportJson(
  decisions: readonly ArchitectureDecisionRegisterEntry[],
  context?: DecisionRegisterExportContext,
): string {
  return `${JSON.stringify(buildDecisionRegisterExportDocument(decisions, context), null, 2)}\n`;
}

export function formatDecisionRegisterExportCsv(
  decisions: readonly ArchitectureDecisionRegisterEntry[],
): string {
  const rows = mapDecisionRegisterExportRows(decisions);
  const lines: string[] = [
    `# ${DECISION_REGISTER_EXPORT_DISPOSITION_HONESTY_HEADER} ${DECISION_REGISTER_EXPORT_TEMPORAL_EVIDENCE_NOTICE}`,
    "decisionId,title,category,selectedOption,rationale,confidence,confidenceSource,buyerConfidenceSource,recordedAtUtc,runId,manifestId,supportingFindingIds,temporalEvidenceStatus",
  ];

  for (const row of rows) {
    lines.push(
      [
        escapeCsvCell(row.decisionId),
        escapeCsvCell(row.title),
        escapeCsvCell(row.category),
        escapeCsvCell(row.selectedOption),
        escapeCsvCell(row.rationale),
        escapeCsvCell(row.confidence),
        escapeCsvCell(row.confidenceSource),
        escapeCsvCell(row.buyerConfidenceSource),
        escapeCsvCell(row.recordedAtUtc),
        escapeCsvCell(row.runId),
        escapeCsvCell(row.manifestId),
        escapeCsvCell(
          row.supportingFindingIds === null
            ? DECISION_REGISTER_EXPORT_SUPPORTING_FINDING_IDS_NOT_STORED
            : row.supportingFindingIds.join(";"),
        ),
        row.temporalEvidenceStatus,
      ].join(","),
    );
  }

  return `${lines.join("\n")}\n`;
}

function triggerBinaryDownload(content: string, mimeType: string, filename: string): void {
  const blob = new Blob([content], { type: mimeType });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = filename;
  anchor.click();
  URL.revokeObjectURL(url);
}

export function triggerDecisionRegisterJsonDownload(
  decisions: readonly ArchitectureDecisionRegisterEntry[],
  filename = "architecture-decision-register.json",
  context?: DecisionRegisterExportContext,
): void {
  triggerBinaryDownload(
    formatDecisionRegisterExportJson(decisions, context),
    "application/json;charset=utf-8",
    filename,
  );
}

export function triggerDecisionRegisterCsvDownload(
  decisions: readonly ArchitectureDecisionRegisterEntry[],
  filename = "architecture-decision-register.csv",
): void {
  triggerBinaryDownload(formatDecisionRegisterExportCsv(decisions), "text/csv;charset=utf-8", filename);
}
