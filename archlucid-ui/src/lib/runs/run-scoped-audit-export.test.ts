import { describe, expect, it } from "vitest";

import { buildRunScopedAuditExportParams } from "@/lib/runs/run-scoped-audit-export";

describe("buildRunScopedAuditExportParams", () => {
  it("returns a five-year window scoped to the run id", () => {
    const params = buildRunScopedAuditExportParams(" run-abc ");

    expect(params.runId).toBe("run-abc");
    expect(params.maxRows).toBe(10_000);
    const toUtc = new Date(params.toUtcIso);
    const fromUtc = new Date(params.fromUtcIso);

    expect(toUtc.getTime()).toBeGreaterThan(fromUtc.getTime());
    expect(params.fromUtcIso).toMatch(/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z$/);
    expect(params.toUtcIso).toMatch(/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(\.\d+)?Z$/);
    expect(toUtc.getUTCFullYear() - fromUtc.getUTCFullYear()).toBe(5);

    const fiveYearsMs = 5 * 365.25 * 24 * 60 * 60 * 1000;

    expect(toUtc.getTime() - fromUtc.getTime()).toBeGreaterThanOrEqual(fiveYearsMs - 24 * 60 * 60 * 1000);
    expect(toUtc.getTime() - fromUtc.getTime()).toBeLessThanOrEqual(fiveYearsMs + 24 * 60 * 60 * 1000);
  });

  it("throws when run id is missing", () => {
    expect(() => buildRunScopedAuditExportParams("   ")).toThrow("Run id was not stored.");
  });
});
