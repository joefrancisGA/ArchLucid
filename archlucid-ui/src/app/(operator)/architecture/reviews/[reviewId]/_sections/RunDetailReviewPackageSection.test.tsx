import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { RunDetailReviewPackageSection } from "./RunDetailReviewPackageSection";

describe("RunDetailReviewPackageSection", () => {
  it("states when artifact and decision counts were not stored", () => {
    render(
      <RunDetailReviewPackageSection
        manifestId="manifest-1"
        runId="run-1"
        artifactCount={null}
        findingCount={3}
        storedDecisionCount={null}
        showExportActions={false}
      />,
    );

    expect(screen.queryByText(/0 artifacts/i)).not.toBeInTheDocument();
    expect(screen.getByText("Decision count was not stored.")).toBeInTheDocument();
    expect(screen.getByText("Findings report (3 findings)")).toBeInTheDocument();
  });

  it("renders zero and positive decision counts", () => {
    const { rerender } = render(
      <RunDetailReviewPackageSection
        manifestId="manifest-1"
        runId="run-1"
        artifactCount={0}
        findingCount={0}
        storedDecisionCount={0}
        showExportActions={true}
      />,
    );

    expect(screen.getByText("Decisions (0)")).toBeInTheDocument();

    rerender(
      <RunDetailReviewPackageSection
        manifestId="manifest-1"
        runId="run-1"
        artifactCount={1}
        findingCount={1}
        storedDecisionCount={2}
        showExportActions={true}
      />,
    );

    expect(screen.getByText("Decisions (2)")).toBeInTheDocument();
  });
});
