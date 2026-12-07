import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { GraphPickReviewBeforeCanvasStrip } from "./GraphPickReviewBeforeCanvasStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-graph-1", setActiveRunId: () => undefined }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string; onChange: (value: string) => void }) => (
    <button type="button" data-testid="ask-run-id-picker" onClick={() => props.onChange("run-picked-1")}>
      {props.value}
    </button>
  ),
}));

describe("GraphPickReviewBeforeCanvasStrip", () => {
  it("renders review picker guidance", () => {
    render(<GraphPickReviewBeforeCanvasStrip selectedReviewId="" onSelectReview={() => undefined} />);

    expect(screen.getByTestId("graph-pick-review-before-canvas-strip")).toBeInTheDocument();
    expect(screen.getByText(/Pick a review before opening the graph/)).toBeInTheDocument();
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-graph-1");
  });

  it("forwards a picked review without auto-selecting workspace", () => {
    const onSelectReview = vi.fn();
    render(<GraphPickReviewBeforeCanvasStrip selectedReviewId="" onSelectReview={onSelectReview} />);

    expect(onSelectReview).not.toHaveBeenCalled();

    fireEvent.click(screen.getByTestId("ask-run-id-picker"));

    expect(onSelectReview).toHaveBeenCalledWith("run-picked-1");
  });
});
