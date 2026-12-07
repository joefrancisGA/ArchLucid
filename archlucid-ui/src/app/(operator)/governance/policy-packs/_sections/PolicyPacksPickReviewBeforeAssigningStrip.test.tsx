import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { PolicyPacksPickReviewBeforeAssigningStrip } from "./PolicyPacksPickReviewBeforeAssigningStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-pack-1", runId: "run-pack-1" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string }) => <div data-testid="ask-run-id-picker">{props.value}</div>,
}));

describe("PolicyPacksPickReviewBeforeAssigningStrip", () => {
  it("renders pick review strip", () => {
    render(
      <PolicyPacksPickReviewBeforeAssigningStrip selectedReviewId="" onSelectReview={vi.fn()} />,
    );

    expect(screen.getByTestId("policy-packs-pick-review-before-assigning-strip")).toBeInTheDocument();
    expect(screen.getByText("Pick a review before assigning")).toBeInTheDocument();
  });

  it("auto-selects workspace run once and does not re-inject after clear", () => {
    const onSelectReview = vi.fn();
    const { rerender } = render(
      <PolicyPacksPickReviewBeforeAssigningStrip selectedReviewId="" onSelectReview={onSelectReview} />,
    );

    expect(onSelectReview).toHaveBeenCalledTimes(1);
    expect(onSelectReview).toHaveBeenCalledWith("run-pack-1");

    rerender(
      <PolicyPacksPickReviewBeforeAssigningStrip selectedReviewId="" onSelectReview={onSelectReview} />,
    );

    expect(onSelectReview).toHaveBeenCalledTimes(1);
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("");
  });
});
