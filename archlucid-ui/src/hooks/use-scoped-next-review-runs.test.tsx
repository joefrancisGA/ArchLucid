import { act, cleanup, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import {
  clearOperatorScopeStorage,
  getEffectiveBrowserProxyScopeHeaders,
  writeOperatorScopeToStorage,
} from "@/lib/operator/operator-scope-storage";
import { resetOperatorQueryClientForTests } from "@/lib/query/operator-query-client";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

const { list } = vi.hoisted(() => ({ list: vi.fn() }));
vi.mock("@/lib/api", () => ({ listRunsByProjectPaged: list }));

function selectScope(projectId: string, workspaceId = "workspace-a") {
  writeOperatorScopeToStorage({
    tenantId: "tenant",
    workspaceId,
    projectId,
    workspaceLabel: workspaceId,
    projectLabel: projectId,
  });
}

function page(...runIds: string[]) {
  return {
    items: runIds.map((runId, index) => ({
      runId,
      displayName: runId,
      createdUtc: new Date(Date.UTC(2026, 10, 20 - index)).toISOString(),
    })),
    requestedTake: 100,
    hasMore: false,
    nextCursor: null,
  };
}

function Link({ anchor }: { readonly anchor: string }) {
  const runs = useScopedNextReviewRuns(anchor);
  const target = resolveNextRunsListRow(runs, anchor);
  return target === null ? null : <a href={target.href}>{target.runId}</a>;
}

describe("useScopedNextReviewRuns", () => {
  beforeEach(() => {
    list.mockReset();
    selectScope("project-a");
  });

  afterEach(() => {
    cleanup();
    clearOperatorScopeStorage();
    resetOperatorQueryClientForTests();
  });

  it("clears the old link while loading the new project, then shows the new link", async () => {
    let finish!: (value: ReturnType<typeof page>) => void;
    list
      .mockResolvedValueOnce(page("current", "old-next"))
      .mockImplementationOnce(() => new Promise((resolve) => { finish = resolve; }));

    render(<Link anchor="current" />);
    expect(await screen.findByRole("link", { name: "old-next" })).toBeInTheDocument();

    act(() => selectScope("project-b"));
    expect(screen.queryByRole("link")).not.toBeInTheDocument();
    expect(list).toHaveBeenLastCalledWith("project-b", 1, 100, {
      scopeHeaders: { "x-tenant-id": "tenant", "x-workspace-id": "workspace-a", "x-project-id": "project-b" },
    });

    await act(async () => { finish(page("current", "new-next")); });
    expect(await screen.findByRole("link", { name: "new-next" })).toBeInTheDocument();
  });

  it("does not apply a late reply from another workspace with the same project ID", async () => {
    let finishOld!: (value: ReturnType<typeof page>) => void;
    list
      .mockImplementationOnce(() => new Promise((resolve) => { finishOld = resolve; }))
      .mockResolvedValueOnce(page("current", "fresh-next"));

    render(<Link anchor="current" />);
    act(() => selectScope("project-a", "workspace-b"));
    expect(list).toHaveBeenLastCalledWith("project-a", 1, 100, {
      scopeHeaders: { "x-tenant-id": "tenant", "x-workspace-id": "workspace-b", "x-project-id": "project-a" },
    });
    expect(await screen.findByRole("link", { name: "fresh-next" })).toBeInTheDocument();

    await act(async () => { finishOld(page("current", "late-next")); });
    expect(screen.getByRole("link")).toHaveTextContent("fresh-next");
  });

  it("does not let an older failed request remove the link for a new anchor", async () => {
    let rejectOld!: (reason: Error) => void;
    list
      .mockImplementationOnce(() => new Promise((_resolve, reject) => { rejectOld = reject; }))
      .mockResolvedValueOnce(page("review-b", "next-b"));

    const view = render(<Link anchor="review-a" />);
    view.rerender(<Link anchor="review-b" />);
    expect(await screen.findByRole("link", { name: "next-b" })).toBeInTheDocument();

    await act(async () => { rejectOld(new Error("old read failed")); });
    expect(screen.getByRole("link")).toHaveTextContent("next-b");
  });

  it("uses the effective fallback scope after scope is cleared and keeps the link hidden without an anchor match", async () => {
    let finish!: (value: ReturnType<typeof page>) => void;
    list
      .mockResolvedValueOnce(page("current", "old-next"))
      .mockImplementationOnce(() => new Promise((resolve) => { finish = resolve; }));

    render(<Link anchor="current" />);
    expect(await screen.findByRole("link", { name: "old-next" })).toBeInTheDocument();

    act(() => clearOperatorScopeStorage());
    const scopeHeaders = getEffectiveBrowserProxyScopeHeaders();
    expect(list).toHaveBeenLastCalledWith(scopeHeaders["x-project-id"]?.trim() || "default", 1, 100, { scopeHeaders });
    expect(screen.queryByRole("link")).not.toBeInTheDocument();

    await act(async () => { finish(page("unrelated", "unrelated-next")); });
    expect(screen.queryByRole("link")).not.toBeInTheDocument();
  });

  it("does not load a footer without an anchor", async () => {
    await act(async () => { render(<Link anchor=" " />); });
    expect(list).not.toHaveBeenCalled();
    expect(screen.queryByRole("link")).not.toBeInTheDocument();
  });
});
