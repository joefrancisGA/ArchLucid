import { describe, expect, it } from "vitest";

import { StructuralExecutionModeWire, type StructuralExecutionModeInput } from "@/lib/structural-execution-mode";
import { resolveCompareExecutionModeHonesty } from "@/lib/compare-execution-mode-honesty";
import type { RunSummary } from "@/types/authority";

function summary(mode: StructuralExecutionModeInput): RunSummary {
  // Legacy payloads can carry numeric ordinals even when the generated summary lists only wire names.
  return { runId: "run-1", structuralExecutionMode: mode } as RunSummary;
}

describe("resolveCompareExecutionModeHonesty", () => {
  it("returns null when both runs omit execution mode", () => {
    expect(resolveCompareExecutionModeHonesty(null, null)).toBeNull();
  });

  it("flags mode mismatch between baseline and updated", () => {
    const honesty = resolveCompareExecutionModeHonesty(
      summary(StructuralExecutionModeWire.Real),
      summary(StructuralExecutionModeWire.Simulator),
    );

    expect(honesty?.modesDiffer).toBe(true);
    expect(honesty?.advisoryParagraph).toContain("may not be directly comparable");
    expect(honesty?.advisoryParagraph).toContain("trust labels");
  });

  it("warns when both sides share a non-real mode", () => {
    const honesty = resolveCompareExecutionModeHonesty(
      summary(StructuralExecutionModeWire.Fallback),
      summary(StructuralExecutionModeWire.Fallback),
    );

    expect(honesty?.modesDiffer).toBe(false);
    expect(honesty?.anyNonReal).toBe(true);
    expect(honesty?.advisoryParagraph).toContain("directional only");
  });

  it.each([undefined, null, 42] as const)("treats %s as unavailable without claiming mixed execution", (mode) => {
    const honesty = resolveCompareExecutionModeHonesty(
      summary(StructuralExecutionModeWire.Real),
      summary(mode),
    );

    expect(honesty).toMatchObject({
      modeUnavailable: true,
      modesDiffer: false,
      anyNonReal: false,
    });
    expect(honesty?.advisoryParagraph).toContain("Execution mode metadata was not available");
    expect(honesty?.advisoryParagraph).not.toContain("updated used");
  });

  it("does not describe two unrecognized modes as a shared execution mode", () => {
    const unrecognized = 42;
    const honesty = resolveCompareExecutionModeHonesty(summary(unrecognized), summary(unrecognized));

    expect(honesty).toMatchObject({ modeUnavailable: true, modesDiffer: false, anyNonReal: false });
    expect(honesty?.advisoryParagraph).not.toContain("Both reviews used");
  });

  it("preserves legacy numeric modes when comparing equivalent wire values", () => {
    const honesty = resolveCompareExecutionModeHonesty(
      summary(0),
      summary(StructuralExecutionModeWire.Simulator),
    );

    expect(honesty).toMatchObject({ modeUnavailable: false, modesDiffer: false, anyNonReal: true });
    expect(honesty?.advisoryParagraph).toContain("Both reviews used Simulator execution");
  });

  it("returns null advisory when both runs are Real", () => {
    const honesty = resolveCompareExecutionModeHonesty(
      summary(StructuralExecutionModeWire.Real),
      summary(StructuralExecutionModeWire.Real),
    );

    expect(honesty?.modesDiffer).toBe(false);
    expect(honesty?.anyNonReal).toBe(false);
    expect(honesty?.advisoryParagraph).toBeNull();
  });
});
