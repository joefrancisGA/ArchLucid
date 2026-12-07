import { act, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { RunDetailNextReviewFooterClient } from "./RunDetailNextReviewFooterClient";

const harness = vi.hoisted(() => ({ project: "project-a", list: vi.fn() }));

vi.mock("@/lib/api", () => ({ listRunsByProjectPaged: harness.list }));
vi.mock("@/hooks/use-operator-scope-record", () => ({
  useOperatorScopeRecord: () => ({ tenantId: "tenant", workspaceId: "workspace", projectId: harness.project }),
}));
vi.mock("@/lib/operator/operator-scope-storage", () => ({
  getEffectiveBrowserProxyScopeHeaders: () => ({ "x-project-id": harness.project }),
}));
vi.mock("@/lib/operator/operator-response-guards", () => ({
  coerceRunSummaryPaged: (items: unknown) => ({ ok: true, value: { items } }),
}));
vi.mock("@/lib/operator/operator-runs-list-with-demo-fallback", () => ({
  enrichRunsListWithStaticDemoFallback: (items: unknown) => items,
}));
vi.mock("@/lib/operator-static-demo/run-scoped-live-api", () => ({
  shouldSkipLiveAuthorityRunScopedApi: () => false,
}));

function list(current: string, next: string) {
  return [
    { runId: current, displayName: current, createdUtc: "2026-11-02T00:00:00Z" },
    { runId: next, displayName: next, createdUtc: "2026-11-01T00:00:00Z" },
  ];
}

describe("RunDetailNextReviewFooterClient", () => {
  beforeEach(() => {
    harness.project = "project-a";
    harness.list.mockReset();
  });

  it("ignores an older list response after the review changes", async () => {
    let resolveOld!: (value: unknown) => void;
    harness.list
      .mockImplementationOnce(() => new Promise((resolve) => { resolveOld = resolve; }))
      .mockResolvedValueOnce(list("review-b", "next-b"));

    const { rerender } = render(<RunDetailNextReviewFooterClient runId="review-a" />);
    rerender(<RunDetailNextReviewFooterClient runId="review-b" />);
    expect(await screen.findByTestId("run-detail-next-review-action")).toHaveAttribute("href", expect.stringContaining("next-b"));

    await act(async () => { resolveOld(list("review-a", "next-a")); });
    expect(screen.getByTestId("run-detail-next-review-action")).toHaveAttribute("href", expect.stringContaining("next-b"));
  });

  it("reloads after a scope change even when the current review ID stays the same", async () => {
    harness.list
      .mockResolvedValueOnce(list("current", "next-a"))
      .mockResolvedValueOnce(list("current", "next-b"));

    const { rerender } = render(<RunDetailNextReviewFooterClient runId="current" />);
    expect(await screen.findByTestId("run-detail-next-review-action")).toHaveAttribute("href", expect.stringContaining("next-a"));

    harness.project = "project-b";
    rerender(<RunDetailNextReviewFooterClient runId="current" />);
    expect(screen.queryByTestId("run-detail-next-review-action")).not.toBeInTheDocument();

    expect(await screen.findByTestId("run-detail-next-review-action")).toHaveAttribute("href", expect.stringContaining("next-b"));
    expect(harness.list).toHaveBeenLastCalledWith("project-b", 1, 100, expect.anything());
  });
});
