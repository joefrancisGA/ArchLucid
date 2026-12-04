import { describe, expect, it } from "vitest";

import { buildAdrGeneratorRunInput, buildMadrMarkdownFromRun } from "@/lib/adr-from-run";
import { severityBadgeLabel, type QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";

describe("ADR reasoning excerpts", () => {
  it.each(["😀", "e\u0301", "👩‍💻"])(
    "does not split %s at the ADR reasoning excerpt boundary",
    (grapheme) => {
      const prefix = "a".repeat(1198);
      const finding: QuickDecisionFinding = {
        findingId: "f1",
        title: "A finding",
        category: "security",
        severityValue: 2,
        findingOrder: 0,
        isMuted: false,
        muteReason: null,
        enforcementTier: null,
        recommendation: "Check the policy",
        aiReasoning: { wireJson: "{}", reasoningTrace: `${prefix}${grapheme} remaining text` },
      };

      const input = buildAdrGeneratorRunInput({
        runId: "r",
        projectId: "p",
        reviewTitle: "ADR",
        createdUtc: "2026-05-01T12:00:00Z",
        manifestStatusLabel: "Committed",
        policyPackLabel: null,
        manifestCounts: null,
        explanationSummary: null,
        quickDecisionFindings: [finding],
        severityLabelForFinding: severityBadgeLabel,
      });

      expect(input.findings[0]?.aiReasoningExcerpt).toBe(`${prefix}…`);
      expect(buildMadrMarkdownFromRun(input)).toContain(`_AI reasoning excerpt:_ ${prefix}…`);
    },
  );
});
