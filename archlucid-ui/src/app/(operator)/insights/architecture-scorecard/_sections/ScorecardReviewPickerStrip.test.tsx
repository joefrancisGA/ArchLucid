import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "workspace-run-1", setActiveRunId: vi.fn() }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: {
    readonly value: string;
    readonly onChange: (value: string) => void;
  }) => (
    <select
      data-testid="scorecard-review-picker-mock"
      value={props.value}
      onChange={(event) => props.onChange(event.target.value)}
    >
      <option value="">Select…</option>
      <option value="workspace-run-1">Workspace run</option>
      <option value="other-run">Other run</option>
    </select>
  ),
}));

import { ScorecardReviewPickerStrip } from "./ScorecardReviewPickerStrip";

describe("ScorecardReviewPickerStrip", () => {
  it("lets the operator explicitly pick the workspace active review", () => {
    const onSelectReview = vi.fn();

    render(<ScorecardReviewPickerStrip selectedReviewId="" onSelectReview={onSelectReview} />);

    expect(onSelectReview).not.toHaveBeenCalled();
    expect(screen.getByTestId("scorecard-pick-review-before-metrics-strip")).toBeInTheDocument();
    expect(screen.getByText(/Pick a review before scoring/)).toBeInTheDocument();

    const picker = screen.getByRole("combobox");
    expect(picker).toHaveValue("");
    fireEvent.change(picker, { target: { value: "workspace-run-1" } });
    expect(onSelectReview).toHaveBeenCalledWith("workspace-run-1");
  });

  it("forwards manual review selection", () => {
    const onSelectReview = vi.fn();

    render(<ScorecardReviewPickerStrip selectedReviewId="workspace-run-1" onSelectReview={onSelectReview} />);

    expect(screen.getByRole("combobox")).toHaveValue("workspace-run-1");
    fireEvent.change(screen.getByTestId("scorecard-review-picker-mock"), {
      target: { value: "other-run" },
    });

    expect(onSelectReview).toHaveBeenCalledWith("other-run");
  });
});
