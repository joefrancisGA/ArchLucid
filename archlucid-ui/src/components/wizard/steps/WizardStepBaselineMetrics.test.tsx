import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { WizardStepBaselineMetrics } from "@/components/wizard/steps/WizardStepBaselineMetrics";

describe("WizardStepBaselineMetrics", () => {
  it("renders required hours input and confidence select", () => {
    render(
      <WizardStepBaselineMetrics
        reviewCycleHours=""
        confidence="unsure"
        fieldError={null}
        onReviewCycleHoursChange={vi.fn()}
        onConfidenceChange={vi.fn()}
      />,
    );

    expect(screen.getByTestId("wizard-baseline-metrics-step")).toBeInTheDocument();
    expect(screen.getByTestId("wizard-baseline-review-cycle-hours")).toBeRequired();
    expect(screen.getByTestId("wizard-baseline-confidence")).toBeInTheDocument();
    expect(screen.queryByTestId("wizard-baseline-metrics-skip")).not.toBeInTheDocument();
  });

  it("forwards decimal review hours and confidence through their own callbacks", () => {
    const onReviewCycleHoursChange = vi.fn();
    const onConfidenceChange = vi.fn();
    render(
      <WizardStepBaselineMetrics
        reviewCycleHours=""
        confidence="unsure"
        fieldError={null}
        onReviewCycleHoursChange={onReviewCycleHoursChange}
        onConfidenceChange={onConfidenceChange}
      />,
    );

    fireEvent.change(screen.getByRole("textbox", { name: /current review cycle time/i }), {
      target: { value: "12.5" },
    });
    expect(onReviewCycleHoursChange).toHaveBeenCalledTimes(1);
    expect(onReviewCycleHoursChange).toHaveBeenCalledWith("12.5");
    expect(onConfidenceChange).not.toHaveBeenCalled();

    fireEvent.change(screen.getByRole("combobox", { name: /how confident are you/i }), {
      target: { value: "measured" },
    });
    expect(onConfidenceChange).toHaveBeenCalledTimes(1);
    expect(onConfidenceChange).toHaveBeenCalledWith("measured");
    expect(onReviewCycleHoursChange).toHaveBeenCalledTimes(1);
  });
});
