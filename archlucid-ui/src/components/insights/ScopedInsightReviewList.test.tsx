import { act, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { AskNextReviewFooterClient } from "@/app/(operator)/insights/ask-review-questions/_sections/AskNextReviewFooterClient";
import { CompareNextReviewFooterClient } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareNextReviewFooterClient";
import {
  clearOperatorScopeStorage,
  writeOperatorScopeToStorage,
} from "@/lib/operator/operator-scope-storage";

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

function reviewPage(...runIds: string[]) {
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

describe("Insights next-review footers", () => {
  beforeEach(() => {
    list.mockReset();
    selectProject("project-a");
  });

  afterEach(() => {
    clearOperatorScopeStorage();
  });

  it.each([
    ["Open next ask", <AskNextReviewFooterClient runId="current" key="ask" />],
    ["Open next compare", <CompareNextReviewFooterClient priorRunId="baseline" laterRunId="current" key="compare" />],
  ])("removes the previous project's %s link while the new list is loading", async (name, footer) => {
    let finishNew!: (value: ReturnType<typeof reviewPage>) => void;
    list
      .mockResolvedValueOnce(reviewPage("current", "old-next"))
      .mockImplementationOnce(() => new Promise((resolve) => { finishNew = resolve; }));

    render(footer);
    expect(await screen.findByRole("link", { name })).toHaveAttribute("href", expect.stringContaining("old-next"));

    act(() => selectProject("project-b"));
    expect(screen.queryByRole("link", { name })).not.toBeInTheDocument();
    expect(list).toHaveBeenLastCalledWith("project-b", 1, 100, {
      scopeHeaders: { "x-tenant-id": "tenant", "x-workspace-id": "workspace", "x-project-id": "project-b" },
    });

    await act(async () => { finishNew(reviewPage("current", "new-next")); });
    expect(screen.getByRole("link", { name })).toHaveAttribute("href", expect.stringContaining("new-next"));
  });

  it("does not apply a list for an earlier Ask review after navigating to another review", async () => {
    let finishOld!: (value: ReturnType<typeof reviewPage>) => void;
    list
      .mockImplementationOnce(() => new Promise((resolve) => { finishOld = resolve; }))
      .mockResolvedValueOnce(reviewPage("review-b", "next-b"));

    const { rerender } = render(<AskNextReviewFooterClient runId="review-a" />);
    rerender(<AskNextReviewFooterClient runId="review-b" />);
    const name = "Open next ask";
    expect(await screen.findByRole("link", { name })).toHaveAttribute("href", expect.stringContaining("next-b"));

    await act(async () => { finishOld(reviewPage("review-b", "stale-next")); });
    expect(screen.getByRole("link", { name })).toHaveAttribute("href", expect.stringContaining("next-b"));
  });

  it("keeps the Compare baseline and skips it when selecting the next review", async () => {
    list.mockResolvedValueOnce(reviewPage("current", "baseline", "next-distinct"));
    render(<CompareNextReviewFooterClient priorRunId="baseline" laterRunId="current" />);

    const link = await screen.findByRole("link", { name: "Open next compare" });
    const params = new URL(link.getAttribute("href")!, window.location.origin).searchParams;
    expect(params.get("priorRunId") ?? params.get("leftRunId")).toBe("baseline");
    expect(params.get("laterRunId") ?? params.get("rightRunId")).toBe("next-distinct");
  });
});
