import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RoiSummaryPickReviewBeforeSummarizingStrip } from "./RoiSummaryPickReviewBeforeSummarizingStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-roi-1", displayTitle: "Claims review" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: ({ value, onChange }: { value: string; onChange: (value: string) => void }) => (
    <select value={value} onChange={(event) => onChange(event.target.value)}>
      <option value="">Choose a review</option>
      <option value="run-roi-1">Claims review</option>
      <option value="explicit-review">Another review</option>
    </select>
  ),
}));

describe("RoiSummaryPickReviewBeforeSummarizingStrip", () => {
  it("keeps the active workspace review available for explicit selection", () => {
    const onSelectReview = vi.fn();
    const view = render(<RoiSummaryPickReviewBeforeSummarizingStrip selectedReviewId="" onSelectReview={onSelectReview} />);

    expect(screen.getByTestId("roi-summary-pick-review-before-summarizing-strip")).toBeInTheDocument();
    expect(screen.getByText(/Pick a review before summarizing ROI/)).toBeInTheDocument();
    const picker = screen.getByRole("combobox");
    expect(picker).toHaveValue("");
    expect(onSelectReview).not.toHaveBeenCalled();

    fireEvent.change(picker, { target: { value: "run-roi-1" } });
    expect(onSelectReview).toHaveBeenCalledWith("run-roi-1");

    view.rerender(<RoiSummaryPickReviewBeforeSummarizingStrip selectedReviewId="explicit-review" onSelectReview={onSelectReview} />);
    expect(picker).toHaveValue("explicit-review");
  });
});
