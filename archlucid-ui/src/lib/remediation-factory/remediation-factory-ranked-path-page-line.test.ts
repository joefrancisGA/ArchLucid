import { describe, expect, it } from "vitest";

import {
  formatRemediationFactoryRankedPathsPaginationLine,
  formatRemediationFactoryRankedPathsScopeCount,
} from "@/lib/remediation-factory/remediation-factory-ranked-path-page-line";

describe("formatRemediationFactoryRankedPathsPaginationLine", () => {
  it("uses a singular noun for one row and one ranked path", () => {
    expect(formatRemediationFactoryRankedPathsPaginationLine(2, 1, 1)).toBe(
      "Showing page 2 (1 row) of 1 ranked path.",
    );
    expect(formatRemediationFactoryRankedPathsPaginationLine(1, 0, 2)).toBe(
      "Showing page 1 (0 rows) of 2 ranked paths.",
    );
    expect(formatRemediationFactoryRankedPathsScopeCount(1, 1, 1)).toBe("Showing page 1 (1 row) of 1");
  });
});
