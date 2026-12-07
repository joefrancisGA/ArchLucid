import { describe, expect, it } from "vitest";

import { buildEvidenceContradictionDiagramReconcileWorkbenchHref } from "./build-evidence-contradiction-diagram-reconcile-workbench-href";

describe("buildEvidenceContradictionDiagramReconcileWorkbenchHref", () => {
  it("includes runId snapshotId and optional findingId", () => {
    const href = buildEvidenceContradictionDiagramReconcileWorkbenchHref({
      runId: "f0011500-0000-4000-8000-000000000001",
      snapshotId: "snap-1",
      findingId: "finding-a",
    });

    expect(href).toContain("runId=f0011500-0000-4000-8000-000000000001");
    expect(href).toContain("snapshotId=snap-1");
    expect(href).toContain("findingId=finding-a");
  });
});