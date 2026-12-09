import { afterEach, describe, expect, it } from "vitest";

import {
  COMPARE_BASELINE_CHANGED_EVENT,
  COMPARE_BASELINE_RUN_STORAGE_KEY,
  COMPARE_BASELINE_RUN_STORAGE_KEY_PREFIX,
  isRunCommittedForBaseline,
  persistCompareBaselineRunId,
  readCompareBaselineRunId,
} from "@/lib/compare-baseline-run";
import { writeOperatorScopeToStorage } from "@/lib/operator/operator-scope-storage";
import type { RunSummary } from "@/types/authority";

function minimalRun(overrides: Partial<RunSummary>): RunSummary {
  return {
    runId: "r1",
    projectId: "default",
    createdUtc: "2024-01-01T00:00:00Z",
    description: "d",
    ...overrides,
  };
}

function clearCompareBaselineRunStorageKeys(): void {
  const keys = Object.keys(window.localStorage);

  for (const key of keys) {
    if (key === COMPARE_BASELINE_RUN_STORAGE_KEY || key.startsWith(COMPARE_BASELINE_RUN_STORAGE_KEY_PREFIX)) {
      window.localStorage.removeItem(key);
    }
  }
}

describe("compare-baseline-run", () => {
  afterEach(() => {
    clearCompareBaselineRunStorageKeys();
    window.localStorage.removeItem("archlucid_operator_scope_v1");
  });

  it("notifies same-tab listeners after storing the normalized baseline ID", () => {
    const observed: (string | null)[] = [];
    const listener = () => observed.push(readCompareBaselineRunId());
    window.addEventListener(COMPARE_BASELINE_CHANGED_EVENT, listener);

    try {
      persistCompareBaselineRunId("  review-42  ");
      expect(observed).toEqual(["review-42"]);
    } finally {
      window.removeEventListener(COMPARE_BASELINE_CHANGED_EVENT, listener);
    }
  });

  it("isRunCommittedForBaseline respects hasGoldenManifest", () => {
    expect(isRunCommittedForBaseline(minimalRun({ hasGoldenManifest: false }))).toBe(false);
    expect(isRunCommittedForBaseline(minimalRun({ hasGoldenManifest: true }))).toBe(true);
  });

  it("persists and reads baseline run id", () => {
    expect(readCompareBaselineRunId()).toBeNull();
    persistCompareBaselineRunId("abc-123");
    expect(readCompareBaselineRunId()).toBe("abc-123");
  });

  it("ignores empty persist", () => {
    persistCompareBaselineRunId("   ");
    expect(readCompareBaselineRunId()).toBeNull();
  });

  it("scopes baseline id per operator workspace selection", () => {
    writeOperatorScopeToStorage({
      tenantId: "tenant-a",
      workspaceId: "workspace-a",
      projectId: "project-a",
      workspaceLabel: "",
      projectLabel: "",
    });
    persistCompareBaselineRunId("baseline-a");

    writeOperatorScopeToStorage({
      tenantId: "tenant-b",
      workspaceId: "workspace-b",
      projectId: "project-b",
      workspaceLabel: "",
      projectLabel: "",
    });
    expect(readCompareBaselineRunId()).toBeNull();

    persistCompareBaselineRunId("baseline-b");
    expect(readCompareBaselineRunId()).toBe("baseline-b");

    writeOperatorScopeToStorage({
      tenantId: "tenant-a",
      workspaceId: "workspace-a",
      projectId: "project-a",
      workspaceLabel: "",
      projectLabel: "",
    });
    expect(readCompareBaselineRunId()).toBe("baseline-a");
  });
});
