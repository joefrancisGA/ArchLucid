import { describe, expect, it } from "vitest";

import {
  computeRemediationFactoryPriorityViewCounts,
  remediationFactoryPriorityFindingMatchesView,
} from "@/lib/governance/remediation-factory-priority-view";

describe("remediation-factory-priority-view", () => {
  it("filters ranked findings by aiAgentExposure flag", () => {
    const rows = [
      { findingId: "a", aiAgentExposure: true },
      { findingId: "b", aiAgentExposure: false },
    ] as const;

    expect(
      rows.filter((row) => remediationFactoryPriorityFindingMatchesView("ai-agent-exposure", row)),
    ).toHaveLength(1);

    expect(computeRemediationFactoryPriorityViewCounts(rows)).toEqual({
      all: 2,
      "ai-agent-exposure": 1,
    });
  });
});