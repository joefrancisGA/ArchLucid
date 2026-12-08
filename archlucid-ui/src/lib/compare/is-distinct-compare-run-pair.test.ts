import { describe, expect, it } from "vitest";

import {
  isDistinctCompareRunPair,
  isDistinctExportRecordComparePair,
} from "@/lib/compare/is-distinct-compare-run-pair";

describe("isDistinctCompareRunPair", () => {
  it("rejects equal run ids", () => {
    expect(isDistinctCompareRunPair("run-a", "run-a")).toBe(false);
  });

  it("accepts distinct run ids", () => {
    expect(isDistinctCompareRunPair("run-a", "run-b")).toBe(true);
  });
});

describe("isDistinctExportRecordComparePair", () => {
  it("rejects identical export record ids", () => {
    expect(isDistinctExportRecordComparePair("export-1", "export-1")).toBe(false);
  });

  it("accepts distinct export record ids", () => {
    expect(isDistinctExportRecordComparePair("export-1", "export-2")).toBe(true);
  });
});