import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { SearchPickReviewBeforeSearchStrip } from "./SearchPickReviewBeforeSearchStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-search-1", displayTitle: "Claims review" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: ({ value, onChange }: { value: string; onChange: (value: string) => void }) => (
    <select value={value} onChange={(event) => onChange(event.target.value)}>
      <option value="">Choose a review</option>
      <option value="run-search-1">Claims review</option>
      <option value="explicit-review">Another review</option>
    </select>
  ),
}));

describe("SearchPickReviewBeforeSearchStrip", () => {
  it("keeps the active workspace review available for explicit selection", () => {
    const onSelectReview = vi.fn();
    const view = render(<SearchPickReviewBeforeSearchStrip selectedReviewId="" onSelectReview={onSelectReview} />);

    expect(screen.getByTestId("search-pick-review-before-search-strip")).toBeInTheDocument();
    expect(screen.getByText(/Pick a review before searching evidence/)).toBeInTheDocument();
    const picker = screen.getByRole("combobox");
    expect(picker).toHaveValue("");
    expect(onSelectReview).not.toHaveBeenCalled();

    fireEvent.change(picker, { target: { value: "run-search-1" } });
    expect(onSelectReview).toHaveBeenCalledWith("run-search-1");

    view.rerender(<SearchPickReviewBeforeSearchStrip selectedReviewId="explicit-review" onSelectReview={onSelectReview} />);
    expect(picker).toHaveValue("explicit-review");
  });
});
