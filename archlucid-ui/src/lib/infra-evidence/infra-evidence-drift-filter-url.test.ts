import { describe, expect, it } from "vitest";

import { driftWorkbenchHrefFromSearch } from "@/lib/infra-evidence/infra-evidence-drift-filter-url";
import { RESOURCE_HUB_RUN_ID_PARAM } from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import { DRIFT_WORKBENCH_RUN_ID_PARAM } from "@/lib/infra-evidence/infra-evidence-workbench-url";

describe("infra-evidence-drift-filter-url", () => {
  it("preserves hub runId when rebuilding drift workbench links", () => {
    const searchParams = new URLSearchParams();
    searchParams.set(RESOURCE_HUB_RUN_ID_PARAM, "run-from-hub");

    const href = driftWorkbenchHrefFromSearch(searchParams, {
      snapshotId: "22222222-2222-2222-2222-222222222222",
      cloudResourceId: "11111111-1111-1111-1111-111111111111",
    });

    expect(href).toContain(`${DRIFT_WORKBENCH_RUN_ID_PARAM}=run-from-hub`);
  });

  it("carries explicit patch runId when search params omit run context", () => {
    const href = driftWorkbenchHrefFromSearch(new URLSearchParams(), {
      snapshotId: "22222222-2222-2222-2222-222222222222",
      runId: "run-linked-for-fnd115",
    });

    expect(href).toContain(`${DRIFT_WORKBENCH_RUN_ID_PARAM}=run-linked-for-fnd115`);
  });

  it("prefers explicit drift runId param over hub alias", () => {
    const searchParams = new URLSearchParams();
    searchParams.set(RESOURCE_HUB_RUN_ID_PARAM, "run-from-hub");
    searchParams.set(DRIFT_WORKBENCH_RUN_ID_PARAM, "run-from-drift");

    const href = driftWorkbenchHrefFromSearch(searchParams, {
      snapshotId: "22222222-2222-2222-2222-222222222222",
    });

    expect(href).toContain(`${DRIFT_WORKBENCH_RUN_ID_PARAM}=run-from-drift`);
    expect(href).not.toContain("run-from-hub");
  });
});