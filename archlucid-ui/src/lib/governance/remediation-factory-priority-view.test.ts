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
      "retrieval-store-write-exposure": 0,
      "ai-egress-exposure": 0,
      "declared-influence-exposure": 0,
    });
  });

  it("filters ranked findings by aiDeclaredInfluenceExposure flag", () => {
    const rows = [
      { findingId: "a", aiDeclaredInfluenceExposure: true },
      { findingId: "b", aiDeclaredInfluenceExposure: false },
    ] as const;

    expect(
      rows.filter((row) => remediationFactoryPriorityFindingMatchesView("declared-influence-exposure", row)),
    ).toHaveLength(1);
  });

  it("filters ranked findings by aiRetrievalStoreWriteExposure flag", () => {
    const rows = [
      { findingId: "a", aiRetrievalStoreWriteExposure: true },
      { findingId: "b", aiRetrievalStoreWriteExposure: false },
    ] as const;

    expect(
      rows.filter((row) => remediationFactoryPriorityFindingMatchesView("retrieval-store-write-exposure", row)),
    ).toHaveLength(1);
  });
});