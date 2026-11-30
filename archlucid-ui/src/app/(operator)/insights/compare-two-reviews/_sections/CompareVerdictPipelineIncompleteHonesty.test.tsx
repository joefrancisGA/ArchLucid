import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { CompareVerdictPipelineIncompleteHonesty } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareVerdictPipelineIncompleteHonesty";
import { COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-pipeline-incomplete-not-load-failure-copy";
import type { RunSummary } from "@/types/authority";

describe("CompareVerdictPipelineIncompleteHonesty", () => {
  const incomplete = {
    runId: "run-1",
    projectId: "proj",
    createdUtc: "2026-01-01T00:00:00Z",
    authorityLifecyclePhase: "InProgress",
  } satisfies RunSummary;

  it("renders when either picked review pipeline is not complete", () => {
    render(<CompareVerdictPipelineIncompleteHonesty baselinePickedSummary={incomplete} updatedPickedSummary={null} />);
    expect(screen.getByTestId("compare-verdict-pipeline-incomplete-not-load-failure")).toHaveTextContent(
      COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE,
    );
  });

  it("renders nothing when both pipelines are complete", () => {
    const complete = { ...incomplete, authorityLifecyclePhase: "Complete" } satisfies RunSummary;
    const { container } = render(
      <CompareVerdictPipelineIncompleteHonesty baselinePickedSummary={complete} updatedPickedSummary={complete} />,
    );
    expect(container).toBeEmptyDOMElement();
  });
});