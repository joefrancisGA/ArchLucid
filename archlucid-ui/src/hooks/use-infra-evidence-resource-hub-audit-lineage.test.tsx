import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { fetchCachedInfraEvidenceResourceHub } from "@/lib/infra-evidence/infra-evidence-resource-hub-cache";
import type { CloudResourceEvidenceHubResponse } from "@/lib/infra-evidence/infra-evidence-hub-types";

import { useInfraEvidenceResourceHubAuditLineage } from "./use-infra-evidence-resource-hub-audit-lineage";

vi.mock("@/lib/infra-evidence/infra-evidence-resource-hub-cache", () => ({
  fetchCachedInfraEvidenceResourceHub: vi.fn(),
}));
vi.mock("@/lib/infra-evidence/infra-evidence-hub-api", () => ({
  formatInfraEvidenceHubApiError: () => "Could not load resource evidence.",
}));

function deferredHub() {
  let resolve!: (response: CloudResourceEvidenceHubResponse) => void;
  const promise = new Promise<CloudResourceEvidenceHubResponse>((complete) => { resolve = complete; });
  return { promise, resolve };
}

function hub(id: string): CloudResourceEvidenceHubResponse {
  return { cloudResourceId: id } as CloudResourceEvidenceHubResponse;
}

describe("useInfraEvidenceResourceHubAuditLineage", () => {
  beforeEach(() => {
    vi.mocked(fetchCachedInfraEvidenceResourceHub).mockReset();
  });

  it.each([
    ["resource", "resource-b", "snapshot-a"],
    ["snapshot", "resource-a", "snapshot-b"],
  ])("hides the previous evidence while the next %s is loading", async (_kind, nextId, nextSnapshot) => {
    const first = hub("resource-a");
    const second = hub(nextId);
    const next = deferredHub();
    vi.mocked(fetchCachedInfraEvidenceResourceHub).mockResolvedValueOnce(first).mockReturnValueOnce(next.promise);

    const { result, rerender } = renderHook(
      ({ resourceId, snapshotId }) => useInfraEvidenceResourceHubAuditLineage(resourceId, snapshotId),
      { initialProps: { resourceId: "resource-a", snapshotId: "snapshot-a" } },
    );
    await waitFor(() => expect(result.current.hub).toBe(first));

    rerender({ resourceId: nextId, snapshotId: nextSnapshot });
    expect(result.current.loading).toBe(true);
    expect(result.current.hub).toBeNull();

    await act(async () => { next.resolve(second); });
    expect(result.current.hub).toBe(second);
    expect(result.current.loading).toBe(false);
  });

  it("does not publish an abandoned response after the selection has been cleared", async () => {
    const pending = deferredHub();
    vi.mocked(fetchCachedInfraEvidenceResourceHub).mockReturnValueOnce(pending.promise);

    const { result, rerender } = renderHook(
      ({ resourceId }) => useInfraEvidenceResourceHubAuditLineage(resourceId),
      { initialProps: { resourceId: "resource-a" } },
    );
    rerender({ resourceId: "" });
    await act(async () => { pending.resolve(hub("resource-a")); });

    expect(result.current).toEqual({ hub: null, loading: false, loadError: null });
  });
});
