import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const fixtures = vi.hoisted(() => ({
  search: new URLSearchParams(),
  replace: vi.fn(),
  mutations: {
    pendingReview: null,
    pendingPromote: null,
    pendingActivate: { activationId: "existing-activation", env: "test" },
    setPendingReview: vi.fn(),
    setPendingPromote: vi.fn(),
    setPendingPromoteRequest: vi.fn(),
  },
  lists: {
    approvals: [{
      approvalRequestId: "request-1",
      runId: "review-1",
      manifestVersion: "manifest-1",
      targetEnvironment: "test",
    }],
    promotions: [],
    activations: [],
    isPending: false,
  },
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/governance/approval-queue",
  useRouter: () => ({ replace: fixtures.replace }),
  useSearchParams: () => fixtures.search,
}));

vi.mock("@/hooks/use-governance-workflow-mutations", () => ({
  useGovernanceWorkflowMutations: () => fixtures.mutations,
}));
vi.mock("@/hooks/use-governance-workflow-run-lists-query", () => ({
  useGovernanceWorkflowRunListsQuery: () => fixtures.lists,
}));
vi.mock("@/hooks/use-governance-review-context-query", () => ({
  useGovernanceReviewContextQuery: () => ({}),
}));
vi.mock("@/hooks/use-operate-capability", () => ({ useOperateCapability: () => true }));

import { useGovernanceWorkflowPageMutations } from "./use-governance-workflow-page-mutations";

const retained = "runId=review-1&status=Submitted&activateId=existing-activation";

function replacedSearch(): URLSearchParams {
  expect(fixtures.replace).toHaveBeenCalledTimes(1);
  const [href, options] = fixtures.replace.mock.calls[0]!;
  expect(options).toEqual({ scroll: false });
  return new URL(href, "http://localhost").searchParams;
}

describe("approval queue disclosure navigation", () => {
  beforeEach(() => vi.clearAllMocks());

  it.each(["approve", "reject"] as const)("opens %s and clears an old promotion in one URL update", (mode) => {
    fixtures.search = new URLSearchParams(`${retained}&promoteManifest=manifest-1&promoteEnv=test`);
    const { result } = renderHook(useGovernanceWorkflowPageMutations);
    const review = { approvalRequestId: "request-1", mode, runId: "review-1" };

    act(() => result.current.setPendingReview(review));

    expect(fixtures.mutations.setPendingReview).toHaveBeenLastCalledWith(review);
    expect(fixtures.mutations.setPendingPromote).toHaveBeenLastCalledWith(null);
    expect(fixtures.mutations.setPendingPromoteRequest).toHaveBeenLastCalledWith(null);
    expect(Object.fromEntries(replacedSearch())).toEqual({
      ...Object.fromEntries(new URLSearchParams(retained)),
      approvalId: "request-1",
      reviewMode: mode,
    });
  });

  it("switches from a review to promotion without rewriting filters or activation state", () => {
    fixtures.search = new URLSearchParams(`${retained}&approvalId=request-1&reviewMode=approve`);
    const { result } = renderHook(useGovernanceWorkflowPageMutations);
    const promote = { manifestId: "manifest-1", targetEnv: "test" };

    act(() => result.current.setPendingPromote(promote));

    expect(fixtures.mutations.setPendingReview).toHaveBeenLastCalledWith(null);
    expect(fixtures.mutations.setPendingPromote).toHaveBeenLastCalledWith(promote);
    expect(Object.fromEntries(replacedSearch())).toEqual({
      ...Object.fromEntries(new URLSearchParams(retained)),
      promoteManifest: "manifest-1",
      promoteEnv: "test",
    });
  });

  it("restores a promotion deep link without a second navigation", () => {
    fixtures.search = new URLSearchParams(`${retained}&promoteManifest=manifest-1&promoteEnv=test`);
    renderHook(useGovernanceWorkflowPageMutations);

    expect(fixtures.mutations.setPendingPromote).toHaveBeenCalledWith({ manifestId: "manifest-1", targetEnv: "test" });
    expect(fixtures.mutations.setPendingPromoteRequest).toHaveBeenCalledWith(fixtures.lists.approvals[0]);
    expect(fixtures.replace).not.toHaveBeenCalled();
  });
});
