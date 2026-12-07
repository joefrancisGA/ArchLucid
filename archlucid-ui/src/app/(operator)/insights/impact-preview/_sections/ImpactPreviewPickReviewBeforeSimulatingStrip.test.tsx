import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ImpactPreviewPickReviewBeforeSimulatingStrip } from "./ImpactPreviewPickReviewBeforeSimulatingStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-preview-1", runId: "run-preview-1" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: { value: string; onChange: (value: string) => void }) => (
    <button type="button" data-testid="ask-run-id-picker" onClick={() => props.onChange("run-picked-1")}>
      {props.value}
    </button>
  ),
}));

describe("ImpactPreviewPickReviewBeforeSimulatingStrip", () => {
  it("renders review picker guidance", () => {
    render(
      <ImpactPreviewPickReviewBeforeSimulatingStrip selectedReviewId="" onSelectReview={() => undefined} />,
    );

    expect(screen.getByTestId("impact-preview-pick-review-before-simulating-strip")).toBeInTheDocument();
    expect(screen.getByText(/Pick a review before simulating/)).toBeInTheDocument();
    expect(screen.getByTestId("ask-run-id-picker")).toHaveTextContent("run-preview-1");
  });

  it("forwards a picked review without auto-selecting workspace", () => {
    const onSelectReview = vi.fn();
    render(
      <ImpactPreviewPickReviewBeforeSimulatingStrip selectedReviewId="" onSelectReview={onSelectReview} />,
    );

    expect(onSelectReview).not.toHaveBeenCalled();

    fireEvent.click(screen.getByTestId("ask-run-id-picker"));

    expect(onSelectReview).toHaveBeenCalledWith("run-picked-1");
  });
});
