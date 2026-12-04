import type { RunDetail } from "@/types/authority";
import type { FindingConfidenceLevel, FindingTraceConfidenceDto } from "@/types/explanation";
import { normalizeFindingConfidenceLevel } from "@/types/explanation";
import { normalizeFindingEnforcementTier, type FindingEnforcementTierKind } from "@/lib/findings/finding-enforcement-tier";
import { collectEvidenceRefSnippets } from "@/lib/findings/finding-evidence-ref-snippet";
import { coercePolicyRuleIdFromFindingWire } from "@/lib/findings/finding-policy-evidence-citations";
import { normalizeFindingSemanticSupportBand } from "@/lib/findings/semantic-support-band-presentation";
import type { FindingWireSnapshot } from "@/lib/quick-decision-wire-snapshots";
import {
  readArchitectureIntelligenceHumanReviewStoredFromWire,
  readArchitectureIntelligenceSeverityStoredFromWire,
} from "@/lib/architecture/architecture-intelligence-finding-wire-honesty";
import { resolveQuickDecisionFindingPresentation } from "@/lib/quick-decision-finding-wire-fields";
import {
  coerceArchitectureFindingSeverity,
  normalizeFindingHumanReviewStatus,
} from "@/lib/quick-decision-severity-labels";

export const RUN_DETAIL_FINDINGS_MISSING_FINDING_ID_LINE =
  "findings were stored without a finding id and are not listed." as const;

export function formatRunDetailFindingsMissingFindingIdLine(count: number): string {
  return `${count} ${RUN_DETAIL_FINDINGS_MISSING_FINDING_ID_LINE}`;
}

function resolveFindingIdFromWire(fr: Record<string, unknown>): string {
  const findingIdRaw =
    typeof fr.findingId === "string"
      ? fr.findingId.trim()
      : typeof fr.id === "string"
        ? fr.id.trim()
        : "";

  return findingIdRaw;
}

/** Counts finding objects under `results[].findings` that omit a usable finding id. */
export function countRunDetailFindingsMissingFindingId(detail: RunDetail): number {
  const raw = detail as Record<string, unknown>;
  const results = raw.results;

  if (!Array.isArray(results)) {
    return 0;
  }

  let missing = 0;

  for (const r of results) {
    if (r === null || typeof r !== "object") {
      continue;
    }

    const findings = (r as Record<string, unknown>).findings;

    if (!Array.isArray(findings)) {
      continue;
    }

    for (const f of findings) {
      if (f === null || typeof f !== "object") {
        continue;
      }

      if (resolveFindingIdFromWire(f as Record<string, unknown>).length === 0) {
        missing += 1;
      }
    }
  }

  return missing;
}

/** Inputs derived only from GET run detail `results[].findings` (ArchitectureFinding). */
export type QuickDecisionFinding = {
  findingId: string;
  /** Scoped export-time overlay. No explicit hold does not certify coherence. */
  temporalConclusionHold?: string | null;
  title: string;
  category?: string | null;
  /** Stored ArchitectureFinding message body when present (distinct from recommended action). */
  findingMessage?: string;
  recommendation: string;
  /** Raw `FindingSeverity` enum numeric from API (higher = more severe). */
  severityValue: number | null;
  /** Stable order within the flattened results/findings traversal. */
  findingOrder: number;
  /** Full finding record JSON + reasoning trace for optional Staged Critic / evaluation panel. */
  aiReasoning: FindingWireSnapshot;
  /** When true, hidden from default quick-decision list until "Show muted" is enabled. */
  isMuted: boolean;
  muteReason: string | null;
  /** Coarse evaluation confidence when present on the wire or merged from explainability rows. */
  confidenceLevel?: FindingConfidenceLevel | null;
  /** Persisted 0–100-style score when serializable on the wire or explainability row. */
  evaluationConfidenceScore?: number | null;
  /** Trace completeness / label from aggregate explainability when overlaid. */
  traceConfidenceLabel?: string | null;
  /** Evidence reference count (finding `evidenceRefs` or explainability row); used for graph deep-link UX. */
  evidenceRefCount?: number | null;
  /** Optional Azure Bicep remediation snippet from agent results (`iacStub`). */
  iacStub?: string | null;
  /** Governance tier: blocking violations vs opt-in baseline guidance. */
  enforcementTier: FindingEnforcementTierKind;
  /** False when the run-detail finding row omitted `enforcementTier` (default enum is not a stored fact). */
  enforcementTierStored?: boolean;
  /** Normalized evidence ref excerpts for TB-385 inline display. */
  evidenceRefSnippets?: readonly string[];
  /** Persisted insight-density score when present on the wire. */
  insightDensityScore?: number | null;
  /** LLM or deterministic rationale for non-generic insight (nullable until Phase 2). */
  whyThisIsNotGeneric?: string | null;
  /** Optional policy-pack rule identifier when the finding maps to a curated pack rule. */
  policyRuleId?: string | null;
  /** Authoritative trust label from the API (`FindingTrustLabel` enum name). */
  trustLabel?: string | null;
  /** Short operator-facing reason paired with `trustLabel`. */
  trustLabelReason?: string | null;
  /** Operator-assigned remediation owner (TB-395 `Finding.AssignedToUserId`); raw user id/email, no display-name lookup. */
  assignedToUserId?: string | null;
  /** Summarized ITSM ticket linkage when stored on the finding row (governance queue parity). */
  itsmLinkedTicketsSummary?: string | null;
  /** Normalized `FindingHumanReviewStatus` enum value (0=NotRequired..4=Overridden) when present on the wire. */
  humanReviewStatus?: number | null;
  /** False when the run-detail finding row omitted `humanReviewStatus` (default enum is not a stored fact). */
  humanReviewStatusStored?: boolean;
  /** False when the run-detail finding row omitted `severity` (default enum is not a stored fact). */
  severityStored?: boolean;
  /** Gate classification after ADR 0070 — DecisionGradeFinding vs ChecklistCoverage (or unrecognized wire value). */
  classification?: string | null;
  /** Insight-density treatment when present (`FindingTreatment`: 0=Promote, 1=DemoteToChecklist). */
  treatment?: number | null;
  /** LP-05: sealed typed snapshot vs advisory agent stream (WK-09 / WK-19). */
  streamBand?: "sealed" | "agent";
  /** AS-059 / ADR 0085 semantic support band when present on the wire. */
  semanticSupportBand?: ReturnType<typeof normalizeFindingSemanticSupportBand>;
  /** Overlay scorer stamp when present (`as057-v1` or `as099-llm-finalize-v1`). */
  semanticSupportBandScorerVersion?: string | null;
};

function normalizeConfidenceLevelFromWire(raw: unknown): FindingConfidenceLevel | null {
  return normalizeFindingConfidenceLevel(
    raw as FindingConfidenceLevel | number | string | null | undefined,
  );
}

/** Preserve fractional 0–1 scores for filtering; truncate only 0–100 integer-style scores. */
export function normalizeEvaluationConfidenceScore(raw: unknown): number | null {
  if (typeof raw !== "number" || !Number.isFinite(raw)) {
    return null;
  }

  if (raw > 0 && raw <= 1) {
    return raw;
  }

  return Math.trunc(raw);
}

function severityValueFromTraceRow(row: FindingTraceConfidenceDto): number {
  const level = normalizeFindingConfidenceLevel(row.confidenceLevel);

  if (level === "Low") {
    return 2;
  }

  if (level === "Medium") {
    return 1;
  }

  if (level === "High") {
    return 0;
  }

  const score = row.evaluationConfidenceScore;

  if (typeof score === "number" && Number.isFinite(score)) {
    if (score < 0.35) {
      return 2;
    }

    if (score < 0.65) {
      return 1;
    }
  }

  return 1;
}

export function quickDecisionFindingFromTraceRow(row: FindingTraceConfidenceDto, order: number): QuickDecisionFinding | null {
  const findingId = typeof row.findingId === "string" ? row.findingId.trim() : "";

  if (findingId.length === 0) {
    return null;
  }

  const titleRaw = typeof row.findingTitle === "string" ? row.findingTitle.trim() : "";
  const title = titleRaw.length > 0 ? titleRaw : "Finding title was not stored";
  const traceLabel =
    typeof row.traceConfidenceLabel === "string" && row.traceConfidenceLabel.trim().length > 0
      ? row.traceConfidenceLabel.trim()
      : null;
  const recommendation = "";
  const ruleIdRaw = typeof row.ruleId === "string" ? row.ruleId.trim() : "";
  let wireJson: string;

  try {
    wireJson = JSON.stringify(row, null, 2);
  } catch {
    wireJson = '{"error":"finding_trace_row_not_json_serializable"}';
  }

  const evidenceRefCount =
    typeof row.evidenceRefCount === "number" && Number.isFinite(row.evidenceRefCount)
      ? Math.max(0, Math.trunc(row.evidenceRefCount))
      : null;

  return {
    findingId,
    title,
    findingMessage: "",
    recommendation,
    severityValue: severityValueFromTraceRow(row),
    findingOrder: order,
    aiReasoning: { wireJson, reasoningTrace: traceLabel ?? "" },
    isMuted: false,
    muteReason: null,
    confidenceLevel: normalizeConfidenceLevelFromWire(row.confidenceLevel),
    evaluationConfidenceScore: normalizeEvaluationConfidenceScore(row.evaluationConfidenceScore),
    traceConfidenceLabel: traceLabel,
    evidenceRefCount,
    enforcementTier: null,
    enforcementTierStored: false,
    policyRuleId: ruleIdRaw.length > 0 ? ruleIdRaw : null,
    classification: row.classification ?? null,
    treatment:
      typeof row.treatment === "number" && Number.isFinite(row.treatment) ? Math.trunc(row.treatment) : null,
  };
}

/**
 * Flattens agent results findings from run detail (no extra HTTP calls).
 * Title prefers stored `title`, then `message`. Recommendation prefers `message` when
 * both title and message exist; otherwise `recommendedActions`, `rationale`, then `reasoningTrace`.
 */
export function extractQuickDecisionFindingsFromRunDetail(detail: RunDetail): QuickDecisionFinding[] {
  const raw = detail as Record<string, unknown>;
  const results = raw.results;

  if (!Array.isArray(results)) {
    return [];
  }

  let order = 0;
  const out: QuickDecisionFinding[] = [];

  for (const r of results) {
    if (r === null || typeof r !== "object") {
      continue;
    }

    const findings = (r as Record<string, unknown>).findings;

    if (!Array.isArray(findings)) {
      continue;
    }

    for (const f of findings) {
      if (f === null || typeof f !== "object") {
        continue;
      }

      const fr = f as Record<string, unknown>;
      const findingIdRaw = resolveFindingIdFromWire(fr);

      if (findingIdRaw.length === 0) {
        continue;
      }

      const findingId = findingIdRaw;

      const categoryRaw = fr.category;
      let category: string | null = null;

      if (categoryRaw === null || categoryRaw === undefined) {
        category = null;
      } else if (typeof categoryRaw === "string") {
        const trimmed = categoryRaw.trim();
        category = trimmed.length > 0 ? trimmed : "";
      }
      const { title, findingMessage, recommendation } = resolveQuickDecisionFindingPresentation(fr);
      const reasoning =
        typeof fr.reasoningTrace === "string" && fr.reasoningTrace.trim().length > 0
          ? fr.reasoningTrace.trim()
          : "";

      let wireJson: string;

      try {
        wireJson = JSON.stringify(fr, null, 2);
      } catch {
        wireJson = '{"error":"finding_payload_not_json_serializable"}';
      }

      const architectureIntelligenceSeverityStored =
        readArchitectureIntelligenceSeverityStoredFromWire(wireJson);
      const architectureIntelligenceHumanReviewStored =
        readArchitectureIntelligenceHumanReviewStoredFromWire(wireJson);

      const severityStored =
        architectureIntelligenceSeverityStored !== undefined
          ? architectureIntelligenceSeverityStored
          : fr.severity !== null && fr.severity !== undefined
          && (typeof fr.severity !== "string" || fr.severity.trim().length > 0);
      const severityValue = severityStored ? coerceArchitectureFindingSeverity(fr.severity) : null;

      const isMuted = fr.isMuted === true;

      const muteReasonRaw = fr.muteReason;

      const muteReason =
        typeof muteReasonRaw === "string" && muteReasonRaw.trim().length > 0 ? muteReasonRaw.trim() : null;

      const evidenceRefsRaw = fr.evidenceRefs;
      let evidenceRefCount: number | null = null;

      if (Array.isArray(evidenceRefsRaw)) {
        const n = evidenceRefsRaw.filter((x) => typeof x === "string" && String(x).trim().length > 0).length;

        evidenceRefCount = n;
      }

      const evaluationRaw = fr.evaluationConfidenceScore;
      const evaluationConfidenceScore = normalizeEvaluationConfidenceScore(evaluationRaw);

      const confidenceLevel = normalizeConfidenceLevelFromWire(fr.confidenceLevel);

      const iacStubRaw = fr.iacStub;
      const iacStub =
        typeof iacStubRaw === "string" && iacStubRaw.trim().length > 0 ? iacStubRaw.trim() : null;

      const enforcementTierStored =
        typeof fr.enforcementTierStored === "boolean"
          ? fr.enforcementTierStored
          : fr.enforcementTier !== null && fr.enforcementTier !== undefined
            && (typeof fr.enforcementTier !== "string" || fr.enforcementTier.trim().length > 0);
      const enforcementTier: FindingEnforcementTierKind = enforcementTierStored
        ? normalizeFindingEnforcementTier(fr.enforcementTier)
        : null;

      const insightDensityRaw = fr.insightDensityScore;
      const insightDensityScore =
        typeof insightDensityRaw === "number" && Number.isFinite(insightDensityRaw)
          ? Math.trunc(insightDensityRaw)
          : null;

      const whyRaw = fr.whyThisIsNotGeneric;
      const whyThisIsNotGeneric =
        typeof whyRaw === "string" && whyRaw.trim().length > 0 ? whyRaw.trim() : null;

      const policyRuleId = coercePolicyRuleIdFromFindingWire(fr);

      const trustLabelRaw = fr.trustLabel;
      const trustLabel =
        typeof trustLabelRaw === "string" && trustLabelRaw.trim().length > 0 ? trustLabelRaw.trim() : null;

      const trustLabelReasonRaw = fr.trustLabelReason;
      const trustLabelReason =
        typeof trustLabelReasonRaw === "string" && trustLabelReasonRaw.trim().length > 0
          ? trustLabelReasonRaw.trim()
          : null;

      const assignedToUserIdRaw = fr.assignedToUserId;
      const assignedToUserId =
        typeof assignedToUserIdRaw === "string" && assignedToUserIdRaw.trim().length > 0
          ? assignedToUserIdRaw.trim()
          : null;

      const humanReviewStatusStored =
        architectureIntelligenceHumanReviewStored !== undefined
          ? architectureIntelligenceHumanReviewStored
          : fr.humanReviewStatus !== null && fr.humanReviewStatus !== undefined
          && (typeof fr.humanReviewStatus !== "string" || fr.humanReviewStatus.trim().length > 0);
      const humanReviewStatus = humanReviewStatusStored
        ? normalizeFindingHumanReviewStatus(fr.humanReviewStatus)
        : null;

      const classificationRaw = fr.classification;
      let classification: string | null = null;

      if (classificationRaw !== null && classificationRaw !== undefined) {
        if (typeof classificationRaw === "string") {
          const trimmed = classificationRaw.trim();
          classification = trimmed.length > 0 ? trimmed : null;
        } else {
          classification = String(classificationRaw);
        }
      }

      const treatmentRaw = fr.treatment;
      const treatment =
        typeof treatmentRaw === "number" && Number.isFinite(treatmentRaw) ? Math.trunc(treatmentRaw) : null;

      const semanticSupportBand = normalizeFindingSemanticSupportBand(fr.semanticSupportBand);
      const scorerVersionRaw = fr.semanticSupportBandScorerVersion;
      const semanticSupportBandScorerVersion =
        typeof scorerVersionRaw === "string" && scorerVersionRaw.trim().length > 0
          ? scorerVersionRaw.trim()
          : null;

      out.push({
        findingId,
        title,
        category:
          category === null
            ? null
            : category.length > 0
              ? category
              : "",
        findingMessage,
        recommendation,
        severityValue,
        severityStored,
        findingOrder: order++,
        aiReasoning: { wireJson, reasoningTrace: reasoning },
        isMuted,
        muteReason,
        confidenceLevel,
        evaluationConfidenceScore,
        traceConfidenceLabel: null,
        evidenceRefCount,
        evidenceRefSnippets: collectEvidenceRefSnippets(evidenceRefsRaw),
        iacStub,
        enforcementTier,
        enforcementTierStored,
        insightDensityScore,
        whyThisIsNotGeneric,
        policyRuleId,
        trustLabel,
        trustLabelReason,
        assignedToUserId,
        humanReviewStatus,
        humanReviewStatusStored,
        classification,
        treatment,
        semanticSupportBand,
        semanticSupportBandScorerVersion,
      });
    }
  }

  return out;
}
