import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { PlanningPickReviewBeforePlanningStrip } from "./PlanningPickReviewBeforePlanningStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-plan-1", displayTitle: "Claims review" }),
}));

vi.mock("@/components/AskRunIdPicker", () => ({
  AskRunIdPicker: (props: {
    value: string;
    onChange: (value: string) => void;
    label?: string;
    fieldId?: string;
  }) => {
    const id = props.fieldId ?? "ask-run-id-picker";
    const ariaLabel = props.label ?? "Choose a review";

    return (
      <>
        {props.label ? <label htmlFor={id}>{props.label}</label> : null}
        <select
          id={id}
          aria-label={ariaLabel}
          value={props.value}
          onChange={(event) => props.onChange(event.target.value)}
        >
          <option value="">Choose a review</option>
          <option value="run-plan-1">Claims review</option>
          <option value="run-plan-2">Second review</option>
        </select>
      </>
    );
  },
}));

describe("PlanningPickReviewBeforePlanningStrip", () => {
  it("lets the operator explicitly pick the workspace's active review", () => {
    const onSelectReview = vi.fn();
    render(
      <PlanningPickReviewBeforePlanningStrip selectedReviewId="" onSelectReview={onSelectReview} />,
    );

    expect(screen.getByTestId("planning-pick-review-before-planning-strip")).toBeInTheDocument();
    expect(screen.getByText(/Pick a review before planning/)).toBeInTheDocument();
    const picker = screen.getByRole("combobox");
    expect(picker).toHaveValue("");
    expect(onSelectReview).not.toHaveBeenCalled();

    fireEvent.change(picker, { target: { value: "run-plan-1" } });
    expect(onSelectReview).toHaveBeenCalledWith("run-plan-1");
  });

  it("shows an explicitly selected review", () => {
    render(
      <PlanningPickReviewBeforePlanningStrip selectedReviewId="run-plan-2" onSelectReview={() => undefined} />,
    );
    expect(screen.getByRole("combobox")).toHaveValue("run-plan-2");
  });
});
