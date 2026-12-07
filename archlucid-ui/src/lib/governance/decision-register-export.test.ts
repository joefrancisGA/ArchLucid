import { describe, expect, it } from "vitest";

import {
  DECISION_REGISTER_EXPORT_DISPOSITION_HONESTY_HEADER,
  DECISION_REGISTER_EXPORT_SUPPORTING_FINDING_IDS_NOT_STORED,
  buildDecisionRegisterExportDocument,
  formatDecisionRegisterExportCsv,
  formatDecisionRegisterExportJson,
} from "@/lib/governance/decision-register-export";
import { FINDING_SEMANTIC_SUPPORT_BAND_SCORER_VERSION } from "@/lib/findings/finding-semantic-support-band-export";
import { FINDING_CLASSIFICATION_DECISION_GRADE } from "@/lib/findings/review-detail-findings-classification-band";
import type { ArchitectureDecisionRegisterEntry } from "@/lib/api/governance-stickiness-api";
import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";

describe("decision-register-export (FC-79)", () => {
  const decisions = [
    {
      decisionId: "decision-1",
      manifestId: "00000000-0000-0000-0000-000000000101",
      runId: "00000000-0000-0000-0000-000000000001",
      category: "Security",
      title: "Use private endpoints",
      selectedOption: "Adopt private endpoints",
      rationale: "Reduce public exposure.",
      confidence: 0.9,
      confidenceSource: "Evidence-backed",
      buyerConfidenceSource: "Evidence-backed",
      recordedAtUtc: "2026-01-02T12:00:00.000Z",
      supportingFindingIds: ["finding-1"],
    findingsSnapshotId: "pinned-findings",
    },
  ] satisfies readonly ArchitectureDecisionRegisterEntry[];

  it("includes disposition honesty in JSON export header", () => {
    const json = formatDecisionRegisterExportJson(decisions);

    expect(json).toContain(DECISION_REGISTER_EXPORT_DISPOSITION_HONESTY_HEADER);
    expect(json).toContain('"confidenceSource": "Evidence-backed"');
    expect(json).toContain('"buyerConfidenceSource": "Evidence-backed"');
  });

  it("includes disposition honesty and source columns in CSV export", () => {
    const csv = formatDecisionRegisterExportCsv(decisions);

    expect(csv).toContain(DECISION_REGISTER_EXPORT_DISPOSITION_HONESTY_HEADER);
    expect(csv).toContain("confidenceSource,buyerConfidenceSource");
    expect(csv).toContain("Evidence-backed,Evidence-backed");
  });

  it("uses omission copy only for missing confidence values and sources", () => {
    const missing = [
      {
        ...decisions[0],
        confidence: null,
        confidenceSource: " ",
        buyerConfidenceSource: null,
      },
    ];

    const json = formatDecisionRegisterExportJson(missing);
    const csv = formatDecisionRegisterExportCsv(missing);

    expect(json).toContain("Decision confidence was not stored.");
    expect(json).toContain("Confidence source was stored empty.");
    expect(json).toContain("Buyer confidence source was not stored.");
    expect(csv).toContain("Decision confidence was not stored.");
    expect(csv).toContain("Confidence source was stored empty.");
    expect(csv).toContain("Buyer confidence source was not stored.");
  });

  it("uses omission copy when supportingFindingIds is omitted", () => {
    // Intentionally model an older payload without the now-required field.
    const legacyDecision = { ...decisions[0] };
    Reflect.deleteProperty(legacyDecision, "supportingFindingIds");
    const omitted = [legacyDecision];

    const json = formatDecisionRegisterExportJson(omitted);
    const csv = formatDecisionRegisterExportCsv(omitted);

    expect(json).toContain(`"supportingFindingIds": null`);
    expect(csv).toContain(DECISION_REGISTER_EXPORT_SUPPORTING_FINDING_IDS_NOT_STORED);
  });

  it("preserves stored zero and Unknown source values", () => {
    const stored = [
      {
        ...decisions[0],
        confidence: 0,
        confidenceSource: "Unknown",
        buyerConfidenceSource: "Evidence-backed",
      },
    ];

    const json = formatDecisionRegisterExportJson(stored);

    expect(json).toContain('"confidence": "0"');
    expect(json).toContain('"confidenceSource": "Unknown"');
    expect(json).toContain('"buyerConfidenceSource": "Evidence-backed"');
  });

  it("labels every downloaded decision as historical, even when it was recorded as evidence-backed", () => {
    const json = JSON.parse(formatDecisionRegisterExportJson(decisions));
    expect(json.temporalEvidenceNotice).toContain("not decision-grade");
    expect(json.decisions).toEqual([
      expect.objectContaining({
        buyerConfidenceSource: "Evidence-backed",
        supportingFindingIds: ["finding-1"],
        temporalEvidenceStatus: "not-verified",
      }),
    ]);

    const [notice, header, row] = formatDecisionRegisterExportCsv(decisions).trimEnd().split("\n");
    expect(notice).toContain("not decision-grade");
    expect(header?.endsWith(",supportingFindingIds,temporalEvidenceStatus")).toBe(true);
    expect(row?.endsWith(",finding-1,not-verified")).toBe(true);
  });

  it.each(["incompatible", "future-hold-marker"])(
    "preserves a held citation without exporting positive semantic support for it (%s)",
    (temporalConclusionHold) => {
      const heldId = "finding-1";
      const otherId = "finding-2";
      const finding: QuickDecisionFinding = {
        findingId: heldId,
        title: "Temporal conclusion candidate",
        recommendation: "Review the evidence window.",
        severityValue: 2,
        findingOrder: 0,
        aiReasoning: { wireJson: "{}", reasoningTrace: "" },
        isMuted: false,
        muteReason: null,
        enforcementTier: "PolicyViolation",
        classification: FINDING_CLASSIFICATION_DECISION_GRADE,
        semanticSupportBand: "Supported",
        semanticSupportBandScorerVersion: FINDING_SEMANTIC_SUPPORT_BAND_SCORER_VERSION,
      };
      const document = buildDecisionRegisterExportDocument(
        [{ ...decisions[0], supportingFindingIds: [heldId, otherId] }],
        { runId: decisions[0].runId, manifestId: decisions[0].manifestId, findingsSnapshotId: "pinned-findings",
          findings: [{ ...finding, temporalConclusionHold }, finding, { ...finding, findingId: otherId }] },
      );

      expect(document.decisions[0]?.supportingFindingIds).toEqual([heldId, otherId]);
      expect(document.decisions[0]?.supportingFindingSemanticSupportBands).toEqual({ [otherId]: "Supported" });
      expect(document.semanticSupportBandStamp?.supported).toBe(1);
    },
  );

  it("matches manifest context when run/manifest/snapshot IDs differ only by casing (FND-134)", () => {
    const findings: QuickDecisionFinding[] = [
      {
        findingId: "finding-1",
        title: "Private endpoints",
        recommendation: "Adopt private endpoints.",
        severityValue: 2,
        findingOrder: 0,
        aiReasoning: { wireJson: "{}", reasoningTrace: "" },
        isMuted: false,
        muteReason: null,
        enforcementTier: "PolicyViolation",
        classification: FINDING_CLASSIFICATION_DECISION_GRADE,
        semanticSupportBand: "Supported",
        semanticSupportBandScorerVersion: FINDING_SEMANTIC_SUPPORT_BAND_SCORER_VERSION,
      },
    ];
    // All three scoped IDs must match after normalize; stamp is only set when matchesManifest is true.
    const document = buildDecisionRegisterExportDocument(decisions, {
      runId: decisions[0].runId.toUpperCase(),
      manifestId: decisions[0].manifestId.toUpperCase(),
      findingsSnapshotId: "PINNED-FINDINGS",
      findings,
    });

    expect(document.decisions[0]?.supportingFindingSemanticSupportBands).toEqual({
      "finding-1": "Supported",
    });
    expect(document.semanticSupportBandStamp?.supported).toBe(1);
  });

  it("does not match a manifest when scoped ids are only whitespace (FND-134)", () => {
    const findings: QuickDecisionFinding[] = [
      {
        findingId: "finding-1",
        title: "Private endpoints",
        recommendation: "Adopt private endpoints.",
        severityValue: 2,
        findingOrder: 0,
        aiReasoning: { wireJson: "{}", reasoningTrace: "" },
        isMuted: false,
        muteReason: null,
        enforcementTier: "PolicyViolation",
        classification: FINDING_CLASSIFICATION_DECISION_GRADE,
        semanticSupportBand: "Supported",
        semanticSupportBandScorerVersion: FINDING_SEMANTIC_SUPPORT_BAND_SCORER_VERSION,
      },
    ];
    const document = buildDecisionRegisterExportDocument(
      [{ ...decisions[0], runId: "   ", manifestId: "   ", findingsSnapshotId: "   " }],
      { runId: "   ", manifestId: "   ", findingsSnapshotId: "   ", findings },
    );

    expect(document.decisions[0]?.supportingFindingSemanticSupportBands).toBeUndefined();
    expect(document.semanticSupportBandStamp).toBeUndefined();
  });

  it("includes semantic support band stamp and supporting finding bands when context is provided (AS-071)", () => {
    const findings: QuickDecisionFinding[] = [
      {
        findingId: "finding-1",
        title: "Private endpoints",
        recommendation: "Adopt private endpoints.",
        severityValue: 2,
        findingOrder: 0,
        aiReasoning: { wireJson: "{}", reasoningTrace: "" },
        isMuted: false,
        muteReason: null,
        enforcementTier: "PolicyViolation",
        classification: FINDING_CLASSIFICATION_DECISION_GRADE,
        semanticSupportBand: "Supported",
        semanticSupportBandScorerVersion: FINDING_SEMANTIC_SUPPORT_BAND_SCORER_VERSION,
      },
    ];
    const context = { runId: decisions[0].runId, manifestId: decisions[0].manifestId,
      findingsSnapshotId: "pinned-findings", findings };
    const document = buildDecisionRegisterExportDocument(decisions, context);

    expect(document.semanticSupportBandStamp?.scorerVersion).toBe(
      FINDING_SEMANTIC_SUPPORT_BAND_SCORER_VERSION,
    );
    expect(document.semanticSupportBandStamp?.supported).toBe(1);
    expect(document.decisions[0]?.supportingFindingSemanticSupportBands).toEqual({
      "finding-1": "Supported",
    });
    const mismatched = buildDecisionRegisterExportDocument(decisions, { ...context, findingsSnapshotId: "newer-findings" });
    expect(mismatched.semanticSupportBandStamp).toBeUndefined();
    expect(mismatched.decisions[0]?.supportingFindingSemanticSupportBands).toBeUndefined();

    const heldDecisions = [{ ...decisions[0], temporallyHeldSupportingFindingIds: ["finding-1"] }];
    const held = buildDecisionRegisterExportDocument(heldDecisions, context);
    expect(held.decisions[0]).toMatchObject({
      temporalEvidenceStatus: "held", confidence: "0.9", supportingFindingIds: ["finding-1"],
    });
    expect(held.decisions[0]?.supportingFindingSemanticSupportBands).toBeUndefined();
    expect(held.semanticSupportBandStamp).toBeUndefined();
    expect(formatDecisionRegisterExportCsv(heldDecisions)).toContain(",finding-1,held\n");
  });

  it("ignores whitespace-only held finding ids when building semantic context", () => {
    const findings: QuickDecisionFinding[] = [
      {
        findingId: "   ",
        title: "Orphan hold marker",
        recommendation: "Ignore empty citation.",
        severityValue: 2,
        findingOrder: 0,
        aiReasoning: { wireJson: "{}", reasoningTrace: "" },
        isMuted: false,
        muteReason: null,
        enforcementTier: "PolicyViolation",
        classification: FINDING_CLASSIFICATION_DECISION_GRADE,
        semanticSupportBand: "Supported",
        semanticSupportBandScorerVersion: FINDING_SEMANTIC_SUPPORT_BAND_SCORER_VERSION,
        temporalConclusionHold: "unknown",
      },
      {
        findingId: "finding-1",
        title: "Private endpoints",
        recommendation: "Adopt private endpoints.",
        severityValue: 2,
        findingOrder: 1,
        aiReasoning: { wireJson: "{}", reasoningTrace: "" },
        isMuted: false,
        muteReason: null,
        enforcementTier: "PolicyViolation",
        classification: FINDING_CLASSIFICATION_DECISION_GRADE,
        semanticSupportBand: "Supported",
        semanticSupportBandScorerVersion: FINDING_SEMANTIC_SUPPORT_BAND_SCORER_VERSION,
      },
    ];
    const context = {
      runId: decisions[0].runId,
      manifestId: decisions[0].manifestId,
      findingsSnapshotId: "pinned-findings",
      findings,
    };
    const document = buildDecisionRegisterExportDocument(
      [{ ...decisions[0], temporallyHeldSupportingFindingIds: ["   "] }],
      context,
    );

    expect(document.decisions[0]?.supportingFindingSemanticSupportBands).toEqual({
      "finding-1": "Supported",
    });
    expect(document.semanticSupportBandStamp?.supported).toBe(1);
  });

  it("keeps a multiline rationale in one CSV cell without shifting later fields", () => {
    const csv = formatDecisionRegisterExportCsv([
      { ...decisions[0], rationale: "Reduce queue depth.\nRetain the fallback." },
    ]);

    expect(csv).toContain(
      'Adopt private endpoints,"Reduce queue depth.\nRetain the fallback.",0.9,Evidence-backed,Evidence-backed,',
    );
  });
});
