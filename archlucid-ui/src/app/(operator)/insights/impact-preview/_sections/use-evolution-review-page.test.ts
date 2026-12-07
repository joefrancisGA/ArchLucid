import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import type { EvolutionResultsResponse } from "@/types/evolution";
import type { EvolutionReviewPageServerLoad } from "./load-evolution-review-page-data";
import { useEvolutionReviewPage } from "./use-evolution-review-page";

const { detail, replace } = vi.hoisted(() => ({ detail: vi.fn(), replace: vi.fn() }));
const router = { replace };
const search = new URLSearchParams();
vi.mock("next/navigation", () => ({ useRouter: () => router, useSearchParams: () => search }));
vi.mock("@/hooks/use-ask-project-runs-query", () => ({ useAskProjectRunsQuery: () => ({ data: undefined }) }));
vi.mock("@/lib/api", () => ({ fetchEvolutionResults: detail }));

function candidate(id: string): EvolutionResultsResponse {
  return { candidate: { candidateChangeSetId: id, sourcePlanId: "plan",
    status: "Proposed", title: id, summary: "", derivationRuleVersion: "1", createdUtc: "2026-12-01T00:00:00Z" },
  planSnapshotJson: "{}", simulationRuns: [] };
}

const initial: EvolutionReviewPageServerLoad = {
  mode: "live",
  candidates: [],
  selectedId: "initial",
  detail: candidate("initial"),
  listFailure: null,
  detailFailure: null,
};

describe("impact preview candidate details", () => {
  beforeEach(() => {
    detail.mockReset();
    search.delete("scope");
  });

  it("keeps a non-default scope URL stable and reacts when the URL changes", () => {
    search.set("scope", "risk");
    let renders = 0;
    const { result, rerender } = renderHook(() => {
      if (++renders > 12) {
        throw new Error("The same scope URL kept triggering renders");
      }

      return useEvolutionReviewPage(initial, "");
    });
    expect(result.current.comparisonScope).toEqual({
      findings: false, risk: true, cost: false, governance: false, evidence: false,
    });

    search.set("scope", "cost");
    rerender();
    expect(result.current.comparisonScope).toEqual({
      findings: false, risk: false, cost: true, governance: false, evidence: false,
    });
  });

  it("does not expose the previous candidate while the new candidate loads", () => {
    detail.mockReturnValue(new Promise(() => {}));
    const { result } = renderHook(() => useEvolutionReviewPage(initial, ""));
    expect(result.current.detail?.candidate.candidateChangeSetId).toBe("initial");

    act(() => result.current.selectCandidate("new"));
    expect(detail).toHaveBeenCalledWith("new");
    expect(result.current.selectedId).toBe("new");
    expect(result.current.detail).toBeNull();
    expect(result.current.detailLoading).toBe(true);
  });

  it("keeps newer detail when the previous candidate responds last", async () => {
    const first = Promise.withResolvers<EvolutionResultsResponse>();
    const second = Promise.withResolvers<EvolutionResultsResponse>();
    detail.mockReturnValueOnce(first.promise).mockReturnValueOnce(second.promise);
    const { result } = renderHook(() => useEvolutionReviewPage(initial, ""));

    act(() => result.current.selectCandidate("first"));
    act(() => result.current.selectCandidate("second"));
    expect(detail.mock.calls).toEqual([["first"], ["second"]]);
    await act(async () => second.resolve(candidate("second")));
    expect(result.current.detail?.candidate.candidateChangeSetId).toBe("second");
    await act(async () => first.resolve(candidate("first")));
    expect(result.current.detail?.candidate.candidateChangeSetId).toBe("second");
  });

  it("ignores stale failures after the selection is cleared", async () => {
    const first = Promise.withResolvers<EvolutionResultsResponse>();
    detail.mockReturnValueOnce(first.promise);
    const { result } = renderHook(() => useEvolutionReviewPage(initial, ""));

    act(() => result.current.selectCandidate("first"));
    act(() => result.current.setSelectedId(null));
    await act(async () => first.reject(new Error("old candidate failed")));
    expect(result.current.detailFailure).toBeNull();
    expect(result.current.detailLoading).toBe(false);
    expect(result.current.detail).toBeNull();
  });
});
