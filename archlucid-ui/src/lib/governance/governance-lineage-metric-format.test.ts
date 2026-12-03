import { describe, expect, it } from "vitest";

import {
  formatGovernanceLineageCompletenessPercent,
  formatGovernanceLineageWholeCount,
} from "./governance-lineage-metric-format";

describe("formatGovernanceLineageWholeCount", () => {
  it("formats finite numbers with rounding", () => {
    expect(formatGovernanceLineageWholeCount(3)).toBe("3");
    expect(formatGovernanceLineageWholeCount(3.6)).toBe("4");
  });

  it("returns Not returned for unusable inputs", () => {
    expect(formatGovernanceLineageWholeCount(NaN)).toBe("Not returned");
    expect(formatGovernanceLineageWholeCount(Number.POSITIVE_INFINITY)).toBe("Not returned");
    expect(formatGovernanceLineageWholeCount("42")).toBe("Not returned");
    expect(formatGovernanceLineageWholeCount(null)).toBe("Not returned");
    expect(formatGovernanceLineageWholeCount(undefined)).toBe("Not returned");
  });
});

describe("formatGovernanceLineageCompletenessPercent", () => {
  it("keeps whole percent points on their original scale", () => {
    expect(formatGovernanceLineageCompletenessPercent(42)).toBe("42%");
    expect(formatGovernanceLineageCompletenessPercent(100)).toBe("100%");
    expect(formatGovernanceLineageCompletenessPercent(0)).toBe("0%");
  });

  it("formats ratio to whole percent", () => {
    expect(formatGovernanceLineageCompletenessPercent(0.42)).toBe("42%");

    // Boundary behavior: values <= 1 are treated as ratios (0–1), not percent-points (0–100).
    expect(formatGovernanceLineageCompletenessPercent(1)).toBe("100%");
    expect(formatGovernanceLineageCompletenessPercent(1.0)).toBe("100%");
  });

  it("returns Not returned for unusable inputs", () => {
    expect(formatGovernanceLineageCompletenessPercent(NaN)).toBe("Not returned");
    expect(formatGovernanceLineageCompletenessPercent(null)).toBe("Not returned");
  });
});
