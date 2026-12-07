import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { GovernanceApprovalQueuePickReviewBeforeSubmittingStrip } from "./GovernanceApprovalQueuePickReviewBeforeSubmittingStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-gov-1" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string }) => <div data-testid="ask-run-id-picker">{props.value}</div>,
}));

describe("GovernanceApprovalQueuePickReviewBeforeSubmittingStrip", () => {
  it("renders review picker guidance", () => {
    render(
      <GovernanceApprovalQueuePickReviewBeforeSubmittingStrip
        selectedReviewId=""
        onSelectReview={() => undefined}
      />,
    );

    expect(screen.getByTestId("governance-approval-queue-pick-review-before-submitting-strip")).toBeInTheDocument();
    expect(screen.getByText(/Pick a review before submitting/)).toBeInTheDocument();
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-gov-1");
  });

  it("auto-picks the workspace run once even when onSelectReview identity changes", () => {
    const onSelectReview = vi.fn();
    const { rerender } = render(
      <GovernanceApprovalQueuePickReviewBeforeSubmittingStrip
        selectedReviewId=""
        onSelectReview={onSelectReview}
      />,
    );

    expect(onSelectReview).toHaveBeenCalledTimes(1);
    expect(onSelectReview).toHaveBeenCalledWith("run-gov-1");

    rerender(
      <GovernanceApprovalQueuePickReviewBeforeSubmittingStrip
        selectedReviewId=""
        onSelectReview={() => {
          onSelectReview();
        }}
      />,
    );

    expect(onSelectReview).toHaveBeenCalledTimes(1);
  });

  it("does not auto-pick when a review is already selected", () => {
    const onSelectReview = vi.fn();

    render(
      <GovernanceApprovalQueuePickReviewBeforeSubmittingStrip
        selectedReviewId="run-explicit"
        onSelectReview={onSelectReview}
      />,
    );

    expect(onSelectReview).not.toHaveBeenCalled();
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-explicit");
  });
});
