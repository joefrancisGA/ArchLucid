import { describe, expect, it, vi } from "vitest";

import type { RunDetailCriticalPageBundle } from "@/lib/fetch-run-detail-page-bundle-client";

const fetchBundleMock = vi.hoisted(() => vi.fn());
const scopeHeadersMock = vi.hoisted(() => vi.fn());

vi.mock("@/lib/fetch-run-detail-page-bundle-client", () => ({
  fetchRunDetailCriticalPageBundle: fetchBundleMock,
}));

vi.mock("@/lib/server-run-scope", () => ({
  resolveServerScopeHeadersForRun: scopeHeadersMock,
}));

import { loadInhabitedFindingsInitialTrailBundle } from "@/lib/inhabit/load-inhabited-findings-initial-trail-bundle";

function sampleBundle(architectureId: string | null): RunDetailCriticalPageBundle {
  return {
    buyerSummary: {
      run: {
        runId: "run-a",
        projectId: "project-a",
        createdUtc: "2026-09-13T12:00:00.000Z",
        architectureId,
      },
      hasContextSnapshot: false,
      hasGraphSnapshot: false,
      hasFindingsSnapshot: false,
      hasGoldenManifest: false,
    },
    progressSummary: null,
    manifestSummary: null,
    artifacts: [],
  };
}

describe("loadInhabitedFindingsInitialTrailBundle", () => {
  it("returns null when scoped runId belongs to a different architecture desk", async () => {
    scopeHeadersMock.mockResolvedValue({});
    fetchBundleMock.mockResolvedValue({
      data: sampleBundle("architecture-other"),
    });

    await expect(
      loadInhabitedFindingsInitialTrailBundle("run-a", {
        expectedArchitectureId: "architecture-identity-001",
      }),
    ).resolves.toBeNull();
  });

  it("returns inhabited trail snapshot when run matches expected architecture", async () => {
    scopeHeadersMock.mockResolvedValue({});
    fetchBundleMock.mockResolvedValue({
      data: sampleBundle("architecture-identity-001"),
    });

    const snapshot = await loadInhabitedFindingsInitialTrailBundle("run-a", {
      expectedArchitectureId: "architecture-identity-001",
    });

    expect(snapshot).not.toBeNull();
    expect(snapshot?.runId).toBe("run-a");
  });
});