import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { SignedRecordsListPickReviewBeforeFilteringStrip } from "./SignedRecordsListPickReviewBeforeFilteringStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-sealed-1", runId: "run-sealed-1" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string }) => <div data-testid="ask-run-id-picker">{props.value}</div>,
}));

describe("SignedRecordsListPickReviewBeforeFilteringStrip", () => {
  it("renders pick review strip", () => {
    render(
      <SignedRecordsListPickReviewBeforeFilteringStrip selectedReviewId="" onSelectReview={vi.fn()} />,
    );

    expect(screen.getByTestId("signed-records-list-pick-review-before-filtering-strip")).toBeInTheDocument();
    expect(screen.getByText("Pick a review before filtering")).toBeInTheDocument();
  });

  it("auto-picks the workspace run once even when onSelectReview identity changes", () => {
    const onSelectReview = vi.fn();
    const { rerender } = render(
      <SignedRecordsListPickReviewBeforeFilteringStrip selectedReviewId="" onSelectReview={onSelectReview} />,
    );

    expect(onSelectReview).toHaveBeenCalledTimes(1);
    expect(onSelectReview).toHaveBeenCalledWith("run-sealed-1");

    rerender(
      <SignedRecordsListPickReviewBeforeFilteringStrip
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
      <SignedRecordsListPickReviewBeforeFilteringStrip
        selectedReviewId="run-explicit"
        onSelectReview={onSelectReview}
      />,
    );

    expect(onSelectReview).not.toHaveBeenCalled();
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-explicit");
  });
});
