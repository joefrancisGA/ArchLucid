import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import type { GovernanceWorkflowPageMutationsModel } from "./use-governance-workflow-page-mutations";
import type { GovernanceApprovalRequest } from "@/types/governance-workflow";

const scrollIntoViewMock = vi.fn();

const fixtures = vi.hoisted(() => ({
  search: new URLSearchParams("runId=review-deep"),
}));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
  useSearchParams: () => fixtures.search,
}));

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: null }),
}));

vi.mock("@/lib/operator/operator-static-demo", () => ({
  isStaticDemoPayloadFallbackEnabled: () => false,
  warnStaticDemoPayloadFallbackOutsidePackagedDeployOnce: vi.fn(),
}));

import { useGovernanceWorkflowPageTabs } from "./use-governance-workflow-page-tabs";

function buildMutations(overrides: {
  approvals?: readonly GovernanceApprovalRequest[];
  listsLoading?: boolean;
}): GovernanceWorkflowPageMutationsModel {
  return {
    activeRunId: "review-deep",
    approvals: overrides.approvals ?? [],
    buyerPolishedShell: false,
    listsLoading: overrides.listsLoading ?? false,
    queryRunId: "review-deep",
    setActiveRunId: vi.fn(),
    setMutationErrorMessage: vi.fn(),
    setMutationSuccessMessage: vi.fn(),
    setPendingReview: vi.fn(),
    setQueryRunId: vi.fn(),
    setSubmitRunId: vi.fn(),
  } as GovernanceWorkflowPageMutationsModel;
}

describe("useGovernanceWorkflowPageTabs deep-link scroll", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    fixtures.search = new URLSearchParams("runId=review-deep");
    scrollIntoViewMock.mockReset();
    HTMLElement.prototype.scrollIntoView = scrollIntoViewMock;
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("scrolls to approvals when the queue transitions from no_requests to pending", () => {
    const submitRef = { current: document.createElement("div") };
    const approvalsRef = { current: document.createElement("section") };

    const { rerender } = renderHook(
      ({ mutations }) => {
        const tabs = useGovernanceWorkflowPageTabs(mutations);
        tabs.submitSectionRef.current = submitRef.current;
        tabs.approvalsSectionRef.current = approvalsRef.current;
        return tabs;
      },
      {
        initialProps: { mutations: buildMutations({ listsLoading: false, approvals: [] }) },
      },
    );

    act(() => {
      vi.runAllTimers();
    });

    expect(scrollIntoViewMock).toHaveBeenCalledTimes(1);
    expect(scrollIntoViewMock.mock.instances[0]).toBe(submitRef.current);

    scrollIntoViewMock.mockClear();

    rerender({
      mutations: buildMutations({
        listsLoading: false,
        approvals: [
          {
            approvalRequestId: "req-1",
            runId: "review-deep",
            manifestVersion: "v1",
            sourceEnvironment: "dev",
            targetEnvironment: "prod",
            status: "Submitted",
            requestedBy: "Taylor Morgan",
            reviewedBy: null,
            requestComment: null,
            reviewComment: null,
            requestedUtc: "2026-01-14T21:00:00.000Z",
            reviewedUtc: null,
          },
        ],
      }),
    });

    act(() => {
      vi.runAllTimers();
    });

    expect(scrollIntoViewMock).toHaveBeenCalledTimes(1);
    expect(scrollIntoViewMock.mock.instances[0]).toBe(approvalsRef.current);
  });
});