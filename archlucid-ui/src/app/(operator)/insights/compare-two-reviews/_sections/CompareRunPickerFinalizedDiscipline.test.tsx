import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { CompareRunPickerFinalizedDiscipline } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickerFinalizedDiscipline";
import { COMPARE_RUN_PICKER_FINALIZED_DISCIPLINE_LINE } from "@/lib/architecture/compare-run-picker-finalized-discipline-copy";
import type { RunSummary } from "@/types/authority";

describe("CompareRunPickerFinalizedDiscipline", () => {
  const summary = {
    runId: "run-1",
    projectId: "proj",
    createdUtc: "2026-01-01T00:00:00Z",
    authorityLifecyclePhase: "InProgress",
  } satisfies RunSummary;

  it("renders pipeline phase and discipline copy when list selection matches", () => {
    render(<CompareRunPickerFinalizedDiscipline runId="run-1" pickedSummary={summary} testId="compare-run-picker-finalized-discipline-left" />);
    expect(screen.getByTestId("compare-run-picker-finalized-discipline-left")).toHaveTextContent("Pipeline: In progress");
    expect(screen.getByText(COMPARE_RUN_PICKER_FINALIZED_DISCIPLINE_LINE)).toBeInTheDocument();
  });

  it("renders nothing when ids do not match", () => {
    const { container } = render(
      <CompareRunPickerFinalizedDiscipline runId="other" pickedSummary={summary} testId="compare-run-picker-finalized-discipline-left" />,
    );
    expect(container).toBeEmptyDOMElement();
  });
});