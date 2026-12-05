import { act, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  clearOperatorScopeStorage,
  writeOperatorScopeToStorage,
} from "@/lib/operator/operator-scope-storage";

import { ScorecardNextReviewFooterClient } from "./ScorecardNextReviewFooterClient";

const { list } = vi.hoisted(() => ({ list: vi.fn() }));

vi.mock("@/lib/api", () => ({ listRunsByProjectPaged: list }));

function selectProject(projectId: string) {
  writeOperatorScopeToStorage({
    tenantId: "tenant",
    workspaceId: "workspace",
    projectId,
    workspaceLabel: "Workspace",
    projectLabel: projectId,
  });
}

function reviewPage(current: string, next: string) {
  return {
    items: [
      { runId: current, displayName: current, createdUtc: "2026-11-02T00:00:00Z" },
      { runId: next, displayName: next, createdUtc: "2026-11-01T00:00:00Z" },
    ],
    requestedTake: 100,
    hasMore: false,
    nextCursor: null,
  };
}

describe("ScorecardNextReviewFooterClient", () => {
  beforeEach(() => {
    list.mockReset();
    selectProject("project-a");
  });

  afterEach(() => {
    clearOperatorScopeStorage();
  });

  it("removes the old link immediately and loads the new project after an in-place scope switch", async () => {
    let finishNew!: (page: ReturnType<typeof reviewPage>) => void;
    list
      .mockResolvedValueOnce(reviewPage("current-review", "old-next"))
      .mockImplementationOnce(() => new Promise((resolve) => { finishNew = resolve; }));

    render(<ScorecardNextReviewFooterClient runId="current-review" />);
    const name = "Open next scorecard";
    expect(await screen.findByRole("link", { name })).toHaveAttribute("href", expect.stringContaining("?runId=old-next"));

    act(() => selectProject("project-b"));
    expect(screen.queryByRole("link", { name })).not.toBeInTheDocument();
    expect(list).toHaveBeenLastCalledWith("project-b", 1, 100, {
      scopeHeaders: { "x-tenant-id": "tenant", "x-workspace-id": "workspace", "x-project-id": "project-b" },
    });

    await act(async () => { finishNew(reviewPage("current-review", "new-next")); });
    expect(screen.getByRole("link", { name })).toHaveAttribute("href", expect.stringContaining("?runId=new-next"));
  });

  it("ignores an older reply after the scorecard review changes", async () => {
    let finishOld!: (page: ReturnType<typeof reviewPage>) => void;
    list
      .mockImplementationOnce(() => new Promise((resolve) => { finishOld = resolve; }))
      .mockResolvedValueOnce(reviewPage("review-b", "next-b"));

    const { rerender } = render(<ScorecardNextReviewFooterClient runId="review-a" />);
    rerender(<ScorecardNextReviewFooterClient runId="review-b" />);
    const name = "Open next scorecard";
    expect(await screen.findByRole("link", { name })).toHaveAttribute("href", expect.stringContaining("?runId=next-b"));

    await act(async () => { finishOld(reviewPage("review-b", "stale-next")); });
    expect(screen.getByRole("link", { name })).toHaveAttribute("href", expect.stringContaining("?runId=next-b"));
  });
});
