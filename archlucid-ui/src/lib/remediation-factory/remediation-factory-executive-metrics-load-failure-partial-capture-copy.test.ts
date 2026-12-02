import { describe, expect, it } from "vitest";

import { REMEDIATION_FACTORY_EXECUTIVE_METRICS_LOAD_FAILURE_PARTIAL_CAPTURE_LINE } from "@/lib/remediation-factory/remediation-factory-executive-metrics-load-failure-partial-capture-copy";

describe("executive metrics load failure partial capture", () => {
  it("calls the failed read workspace executive figures, not a snapshot of ranked findings", () => {
    expect(REMEDIATION_FACTORY_EXECUTIVE_METRICS_LOAD_FAILURE_PARTIAL_CAPTURE_LINE).toBe(
      "Executive metrics could not be read; that is not proof this workspace has no executive figures when inventory capture completed with gaps.",
    );
    expect(REMEDIATION_FACTORY_EXECUTIVE_METRICS_LOAD_FAILURE_PARTIAL_CAPTURE_LINE).not.toMatch(/snapshot/i);
    expect(REMEDIATION_FACTORY_EXECUTIVE_METRICS_LOAD_FAILURE_PARTIAL_CAPTURE_LINE).not.toMatch(/ranked findings/i);
  });
});
