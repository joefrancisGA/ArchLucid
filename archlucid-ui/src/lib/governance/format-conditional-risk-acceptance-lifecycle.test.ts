import { describe, expect, it } from "vitest";

import { formatConditionalRiskAcceptanceLifecycleExport } from "./format-conditional-risk-acceptance-lifecycle";
import type { ConditionalRiskAcceptanceLifecycleView } from "./conditional-risk-acceptance-lifecycle-types";

describe("formatConditionalRiskAcceptanceLifecycleExport", () => {
  it("includes honesty line about notice delivery", () => {
    const view: ConditionalRiskAcceptanceLifecycleView = {
      riskExceptionId: "00000000-0000-0000-0000-000000000001",
      findingId: "finding-a",
      outcome: "EvidenceInsufficient",
      findingSuppressed: false,
      evaluatedAtUtc: "2026-01-01T00:00:00Z",
      approvalRevision: 1,
      episodes: [],
    };

    const text = formatConditionalRiskAcceptanceLifecycleExport(view);

    expect(text).toContain("no customer notices");
    expect(text).toContain("finding-a");
  });
});