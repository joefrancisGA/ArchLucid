import { describe, expect, it } from "vitest";

import { evidenceContradictionEngineeringImpactsShellHref } from "./evidence-contradiction-engineering-impacts-shell-href";

describe("evidenceContradictionEngineeringImpactsShellHref", () => {
  it("builds operator shell path from impacts API path and scope pins", () => {
    const href = evidenceContradictionEngineeringImpactsShellHref(
      "/v1/internal/engineering/coverage-gaps/11111111-1111-4111-8111-111111111111/impacts",
      {
        runId: "f0011500-0000-4000-8000-000000000001",
        snapshotId: "snap-1",
        findingId: "finding-a",
      },
    );

    expect(href).toContain("/governance/infrastructure/engineering-coverage-impacts");
    expect(href).toContain("caseId=11111111-1111-4111-8111-111111111111");
    expect(href).toContain("snapshotId=snap-1");
    expect(href).toContain("findingId=finding-a");
  });
});