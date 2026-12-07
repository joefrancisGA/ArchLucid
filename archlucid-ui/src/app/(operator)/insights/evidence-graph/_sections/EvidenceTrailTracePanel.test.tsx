import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, cleanup, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { EvidenceTrailTracePanel } from "./EvidenceTrailTracePanel";

const { load, staticSummary, scope } = vi.hoisted(() => ({
  load: vi.fn(),
  staticSummary: vi.fn(),
  scope: { tenantId: "tenant", workspaceId: "workspace-a", projectId: "project" },
}));

vi.mock("@/lib/api/architecture-runs", () => ({ getRunExplanationSummary: load }));
vi.mock("@/lib/operator/operator-static-demo", () => ({ tryStaticDemoExplanationSummary: staticSummary }));
vi.mock("@/hooks/use-operator-scope-query-key", () => ({ useOperatorScopeQueryKey: () => ({ ...scope }) }));
vi.mock("./EvidenceTrailBuyerTraceTable", () => ({
  EvidenceTrailBuyerTraceTable: ({ runId, rows }: {
    runId: string;
    rows: readonly { findingId: string }[];
  }) => (
    <ul>{rows.map(({ findingId }) => <li key={findingId}>{runId}/{findingId}</li>)}</ul>
  ),
}));

function summary(findingId: string) {
  return { findingTraceConfidences: [{ findingId }] };
}

let client: QueryClient;

function panel(runId: string) {
  return (
    <QueryClientProvider client={client}>
      <EvidenceTrailTracePanel runId={runId} />
    </QueryClientProvider>
  );
}

describe("EvidenceTrailTracePanel review context", () => {
  beforeEach(() => {
    load.mockReset();
    staticSummary.mockReset().mockReturnValue(null);
    scope.workspaceId = "workspace-a";
    client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  });

  afterEach(() => {
    cleanup();
    client.clear();
  });

  it("never shows old evidence under the new review while the trace loads", async () => {
    let finish!: (value: ReturnType<typeof summary>) => void;
    load
      .mockResolvedValueOnce(summary("old-finding"))
      .mockImplementationOnce(() => new Promise((resolve) => { finish = resolve; }));

    const view = render(panel("review-a"));
    expect(await screen.findByText("review-a/old-finding")).toBeInTheDocument();
    view.rerender(panel("review-b"));

    expect(screen.queryByText(/old-finding/)).not.toBeInTheDocument();
    expect(screen.getByText("Loading trace table")).toBeInTheDocument();
    await act(async () => { finish(summary("new-finding")); });
    expect(await screen.findByText("review-b/new-finding")).toBeInTheDocument();
  });

  it("ignores a late reply from the old workspace when the review ID is unchanged", async () => {
    let finishOld!: (value: ReturnType<typeof summary>) => void;
    let oldSignal: AbortSignal | undefined;
    load
      .mockImplementationOnce((_runId: string, { signal }: { signal: AbortSignal }) => {
        oldSignal = signal;
        return new Promise((resolve) => { finishOld = resolve; });
      })
      .mockResolvedValueOnce(summary("new-finding"));

    const view = render(panel("current-review"));
    scope.workspaceId = "workspace-b";
    view.rerender(panel("current-review"));

    expect(await screen.findByText("current-review/new-finding")).toBeInTheDocument();
    expect(oldSignal?.aborted).toBe(true);
    expect(load).toHaveBeenLastCalledWith("current-review", {
      scopeHeaders: { "x-tenant-id": "tenant", "x-workspace-id": "workspace-b", "x-project-id": "project" },
      signal: expect.any(AbortSignal),
    });
    await act(async () => { finishOld(summary("old-finding")); });
    expect(screen.queryByText(/old-finding/)).not.toBeInTheDocument();
    expect(screen.getByText("current-review/new-finding")).toBeInTheDocument();
  });

  it("renders static demo rows without a live read", () => {
    staticSummary.mockReturnValue(summary("demo-finding"));
    render(panel("demo-review"));
    expect(screen.getByText("demo-review/demo-finding")).toBeInTheDocument();
    expect(load).not.toHaveBeenCalled();
  });
});
