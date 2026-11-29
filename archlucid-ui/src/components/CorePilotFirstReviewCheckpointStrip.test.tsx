import { render, screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { CorePilotFirstReviewCheckpointStrip } from "./CorePilotFirstReviewCheckpointStrip";

describe("CorePilotFirstReviewCheckpointStrip", () => {
  it("shows only intake as actionable on the first visit", () => {
    render(
      <CorePilotFirstReviewCheckpointStrip
        pilotState="no-run"
        latestRunId={null}
        firstCommittedRunId={null}
        latestRunReadyToFinalize={false}
      />,
    );

    const checkpoints = within(screen.getByRole("region", { name: "First review checkpoints" }));
    expect(checkpoints.getAllByText("Upcoming")).toHaveLength(4);
    expect(checkpoints.queryByText("Needs attention")).not.toBeInTheDocument();
    expect(checkpoints.getAllByRole("link")).toHaveLength(1);
    expect(checkpoints.getByRole("link", { name: "Intake" })).toHaveAttribute("href", "/architecture/reviews/new");
    expect(checkpoints.getByRole("listitem", { current: "step" })).toHaveTextContent("Intake");
  });

  it("marks Finalize as current once the review is ready", () => {
    render(
      <CorePilotFirstReviewCheckpointStrip
        pilotState="has-run"
        latestRunId="run-1"
        firstCommittedRunId={null}
        latestRunReadyToFinalize
      />,
    );

    const checkpoints = within(screen.getByRole("region", { name: "First review checkpoints" }));
    expect(checkpoints.getByRole("listitem", { current: "step" })).toHaveTextContent("Finalize");
    expect(checkpoints.getAllByText("Complete")).toHaveLength(2);
    expect(checkpoints.getAllByText("Upcoming")).toHaveLength(2);
  });

  it("keeps the sponsor dashboard unavailable from the strip after finalize but before export", () => {
    render(
      <CorePilotFirstReviewCheckpointStrip
        pilotState="committed"
        latestRunId="run-2"
        firstCommittedRunId="run-1"
        latestRunReadyToFinalize={false}
      />,
    );

    const checkpoints = within(screen.getByRole("region", { name: "First review checkpoints" }));
    expect(checkpoints.getByRole("listitem", { current: "step" })).toHaveTextContent("Export");
    expect(checkpoints.getByText("Export-ready").closest("li")).toHaveTextContent("Upcoming");
    expect(checkpoints.queryByRole("link", { name: "Export-ready" })).not.toBeInTheDocument();
    expect(checkpoints.getByRole("link", { name: "Export" })).toHaveAttribute("href", expect.stringContaining("run-1"));
  });
});
