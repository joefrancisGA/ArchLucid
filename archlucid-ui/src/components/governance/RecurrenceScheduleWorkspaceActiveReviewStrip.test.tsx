import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RecurrenceScheduleWorkspaceActiveReviewStrip } from "./RecurrenceScheduleWorkspaceActiveReviewStrip";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "run-workspace-1", displayTitle: "Workspace review" }),
}));

describe("RecurrenceScheduleWorkspaceActiveReviewStrip", () => {
  it("renders schedule action for workspace active review", () => {
    render(<RecurrenceScheduleWorkspaceActiveReviewStrip onScheduleFromWorkspaceActive={() => undefined} />);

    expect(screen.getByTestId("recurrence-schedule-workspace-active-review-strip")).toBeInTheDocument();
    expect(screen.getByTestId("recurrence-schedule-workspace-active-schedule")).toBeInTheDocument();
    expect(screen.getByText(/Use the workspace active review you are working in/i)).toBeInTheDocument();
    expect(screen.queryByText(/finalized review/i)).not.toBeInTheDocument();
  });
});
