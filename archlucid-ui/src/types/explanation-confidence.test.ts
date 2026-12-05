import { describe, expect, it } from "vitest";
import { normalizeFiniteRatio, traceCompletenessPercent } from "./explanation-confidence";

describe("explanation ratio display", () => {
  it.each(["", "  ", "\t\n"])("treats blank values as missing (%j)", (value) => {
    expect(normalizeFiniteRatio(value)).toBeNull();
    expect(traceCompletenessPercent(value)).toBeNull();
  });

  it("preserves measured zero, ratios and legacy percentages", () => {
    expect(normalizeFiniteRatio("0")).toBe(0);
    expect(traceCompletenessPercent(0)).toBe(0);
    expect(traceCompletenessPercent(" 0.75 ")).toBe(75);
    expect(traceCompletenessPercent("75")).toBe(75);
  });
});
