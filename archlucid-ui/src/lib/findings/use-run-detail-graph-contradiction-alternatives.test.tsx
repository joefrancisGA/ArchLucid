// @vitest-environment jsdom

import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useRunDetailGraphContradictionAlternatives } from "./use-run-detail-graph-contradiction-alternatives";

const { getRunDetail, resolveChecklist } = vi.hoisted(() => ({
  getRunDetail: vi.fn(),
  resolveChecklist: vi.fn(),
}));

vi.mock("@/lib/api/architecture-runs-read-detail-artifacts", () => ({ getRunDetail }));
vi.mock("@/lib/findings/resolve-scoped-contradiction-checklist", () => ({
  resolveScopedContradictionChecklist: resolveChecklist,
}));

const reviewA = "81d51a6e-f861-42d0-af93-b8f187eb51f2";
const reviewB = "4cea54fe-b512-41a7-b02f-01f059f6c9d4";

function deferredReview() {
  let resolve!: (response: { data: { runId: string } }) => void;
  const promise = new Promise<{ data: { runId: string } }>((done) => { resolve = done; });

  return { promise, resolve };
}

describe("useRunDetailGraphContradictionAlternatives", () => {
  beforeEach(() => {
    getRunDetail.mockReset();
    resolveChecklist.mockReset();
    resolveChecklist.mockImplementation((id: string) => ({
      checklistCoverage: [
        { contradiction: { observations: [{ value: id === reviewA ? "Alpha evidence" : "Beta evidence" }] } },
      ],
    }));
  });

  it("clears the old annotations while the next review is loading", async () => {
    const next = deferredReview();
    getRunDetail.mockResolvedValueOnce({ data: { runId: reviewA } }).mockReturnValueOnce(next.promise);
    const { result, rerender } = renderHook(
      ({ runId }) => useRunDetailGraphContradictionAlternatives(runId),
      { initialProps: { runId: reviewA } },
    );

    await waitFor(() => expect(result.current).toEqual(["Alpha evidence"]));
    rerender({ runId: reviewB });
    expect(getRunDetail).toHaveBeenLastCalledWith(reviewB);
    expect(result.current).toEqual([]);

    await act(async () => { next.resolve({ data: { runId: reviewB } }); });
    expect(result.current).toEqual(["Beta evidence"]);
  });

  it("does not let a superseded review replace the current annotations", async () => {
    const older = deferredReview();
    getRunDetail.mockReturnValueOnce(older.promise).mockResolvedValueOnce({ data: { runId: reviewB } });
    const { result, rerender } = renderHook(
      ({ runId }) => useRunDetailGraphContradictionAlternatives(runId),
      { initialProps: { runId: reviewA } },
    );

    rerender({ runId: reviewB });
    await waitFor(() => expect(result.current).toEqual(["Beta evidence"]));
    await act(async () => { older.resolve({ data: { runId: reviewA } }); });
    expect(result.current).toEqual(["Beta evidence"]);
  });
});
