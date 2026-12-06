import { describe, expect, it } from "vitest";

import { parseAlertTuningCandidateThresholds } from "./alert-tuning-candidate-thresholds";

describe("parseAlertTuningCandidateThresholds", () => {
  it.each(["", "  ", " , , "])("does not manufacture zero from blank input %j", (input) => {
    expect(parseAlertTuningCandidateThresholds(input)).toEqual([]);
  });

  it("ignores blank cells between or after actual thresholds", () => {
    expect(parseAlertTuningCandidateThresholds(" , 5,,10, ")).toEqual([5, 10]);
  });

  it("keeps explicit zero and finite numeric values only", () => {
    expect(parseAlertTuningCandidateThresholds("0, -3, 0.25, 2e2, Infinity, -Infinity, abc")).toEqual([
      0, -3, 0.25, 200,
    ]);
  });
});
