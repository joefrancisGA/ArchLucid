import { describe, expect, it } from "vitest";

import {
  evidenceExtractionStageIndex,
  resolveEvidenceExtractionStages,
} from "@/lib/evidence/evidence-extraction-progress-stages";

describe("resolveEvidenceExtractionStages", () => {
  it("shows the first stage when the reported stage is not in this plan", () => {
    const stages = resolveEvidenceExtractionStages({
      hasBinaryDocuments: false,
      canDraftClarificationAnswers: false,
    });

    // If the reported stage is unknown (not in the plan), the UI should show the first visible stage.
    expect(stages[0]?.id).toBe("reading-evidence");
    expect(evidenceExtractionStageIndex(stages, "not-a-real-stage-id")).toBe(0);
  });

  it("omits binary extraction when there are no PDF or DOCX attachments", () => {
    const stages = resolveEvidenceExtractionStages({
      hasBinaryDocuments: false,
      canDraftClarificationAnswers: true,
    });

    expect(stages.map((stage) => stage.id)).toEqual([
      "reading-evidence",
      "identifying-architecture-content",
      "drafting-clarification-answers",
    ]);
  });

  it("includes binary extraction and omits drafting when rephrase is blocked", () => {
    const stages = resolveEvidenceExtractionStages({
      hasBinaryDocuments: true,
      canDraftClarificationAnswers: false,
    });

    expect(stages.map((stage) => stage.id)).toEqual([
      "reading-evidence",
      "extracting-document-text",
      "identifying-architecture-content",
    ]);
  });
});
