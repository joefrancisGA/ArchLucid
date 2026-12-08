import { describe, expect, it } from "vitest";

import { evidenceContradictionEngineeringImpactsShellHref } from "@/lib/findings/evidence-contradiction-engineering-impacts-shell-href";

const hubSnapshotId = "11111111-1111-1111-1111-111111111111";
const hubRunId = "c3064e60-85f6-41af-96d6-e8374e7b60b6";

describe("ResourceHubSnapshotEvidenceContradiction engineering impacts shell href", () => {
  it("includes hub snapshotId on the operator impacts shell path", () => {
    const href = evidenceContradictionEngineeringImpactsShellHref(
      "/v1/internal/engineering/coverage-gaps/11111111-1111-4111-8111-111111111111/impacts",
      {
        runId: hubRunId,
        snapshotId: hubSnapshotId,
        findingId: "scoped-conflict",
      },
    );

    expect(href).toContain(`snapshotId=${encodeURIComponent(hubSnapshotId)}`);
    expect(href).toContain(`runId=${encodeURIComponent(hubRunId)}`);
    expect(href).toContain(`findingId=${encodeURIComponent("scoped-conflict")}`);
  });
});