import { describe, expect, it } from "vitest";

import {
  architectureIntelligenceDescriptionStepComplete,
  hasActionableArchitectureIntelligenceResult,
  resolveArchitectureIntelligenceAnalysisEmphasizedStepId,
  resolveArchitectureIntelligenceAnalysisSteps,
} from "@/lib/architecture-intelligence-analysis-checklist";

describe("architecture-intelligence-analysis-checklist", () => {
  it("does not complete analysis for an empty reasoning payload", () => {
    expect(
      hasActionableArchitectureIntelligenceResult({
        kind: "reasoning",
        result: {
          model: { elements: [] },
          specialistReviews: [],
          recommendations: [],
          mustNotFailViolations: [],
        },
      }),
    ).toBe(false);
  });

  it("completes analysis when the reasoning payload contains actionable output", () => {
    expect(
      hasActionableArchitectureIntelligenceResult({
        kind: "reasoning",
        result: {
          model: { elements: [] },
          specialistReviews: [{ findings: [{ title: "Finding", severity: "High", conclusion: "Act." }] }],
          recommendations: [],
          mustNotFailViolations: [],
        },
      }),
    ).toBe(true);
  });

  it("marks description complete for attachment-only hydrated intake without textarea text", () => {
    expect(
      architectureIntelligenceDescriptionStepComplete("", [
        {
          fileName: "network-diagram.png",
          contentType: "image/png",
          content: "attachment body",
        },
      ]),
    ).toBe(true);
  });
  it("emphasizes the first incomplete step", () => {
    expect(
      resolveArchitectureIntelligenceAnalysisEmphasizedStepId({
        reviewPicked: false,
        descriptionWritten: false,
        analysisComplete: false,
      }),
    ).toBe("review");

    expect(
      resolveArchitectureIntelligenceAnalysisEmphasizedStepId({
        reviewPicked: true,
        descriptionWritten: false,
        analysisComplete: false,
      }),
    ).toBe("description");

    expect(
      resolveArchitectureIntelligenceAnalysisEmphasizedStepId({
        reviewPicked: true,
        descriptionWritten: true,
        analysisComplete: false,
      }),
    ).toBe("analyze");
  });

  it("returns three analysis steps", () => {
    const steps = resolveArchitectureIntelligenceAnalysisSteps({
      reviewPicked: true,
      descriptionWritten: true,
      analysisComplete: false,
    });

    expect(steps).toHaveLength(3);
    expect(steps[0]?.complete).toBe(true);
    expect(steps[1]?.complete).toBe(true);
    expect(steps[2]?.complete).toBe(false);
  });

  it("hasActionableArchitectureIntelligenceResult is false for golden-only runState", () => {
    expect(hasActionableArchitectureIntelligenceResult({ kind: "golden", result: { specialistReviews: [{ findings: [{ title: "Harness", severity: "High", conclusion: "Gap." }] }] } })).toBe(false);
  });
  it("emphasizes analyze when every step is complete", () => {
    expect(
      resolveArchitectureIntelligenceAnalysisEmphasizedStepId({
        reviewPicked: true,
        descriptionWritten: true,
        analysisComplete: true,
      }),
    ).toBe("analyze");
  });
});
