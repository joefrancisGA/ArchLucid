import { describe, expect, it } from "vitest";

import { evidenceContradictionEngineeringImpactsShellHref } from "@/lib/findings/evidence-contradiction-engineering-impacts-shell-href";

const driftSnapshotId = "22222222-2222-2222-2222-222222222222";
const linkedRunId = "f0011500-0000-4000-8000-000000000002";

describe("DriftSnapshotEvidenceCoverage engineering impacts shell href", () => {
  it("includes drift snapshotId on the operator impacts shell path", () => {
    const href = evidenceContradictionEngineeringImpactsShellHref(
      "/v1/internal/engineering/coverage-gaps/11111111-1111-4111-8111-111111111111/impacts",
      {
        runId: linkedRunId,
        snapshotId: driftSnapshotId,
        findingId: "fnd115-drift-conflict",
      },
    );

    expect(href).toContain(`snapshotId=${encodeURIComponent(driftSnapshotId)}`);
    expect(href).toContain(`runId=${encodeURIComponent(linkedRunId)}`);
    expect(href).toContain(`findingId=${encodeURIComponent("fnd115-drift-conflict")}`);
  });
});