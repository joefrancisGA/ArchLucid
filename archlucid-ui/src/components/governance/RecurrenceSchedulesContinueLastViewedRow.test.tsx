import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RecurrenceSchedulesContinueLastViewedRow } from "./RecurrenceSchedulesContinueLastViewedRow";

describe("RecurrenceSchedulesContinueLastViewedRow", () => {
  it("renders continue row for last viewed schedule", () => {
    const onOpen = vi.fn();

    render(
      <RecurrenceSchedulesContinueLastViewedRow
        target={{ scheduleId: "sched-1", name: "Weekly architecture review" }}
        onOpen={onOpen}
      />,
    );

    expect(screen.getByTestId("recurrence-schedules-continue-last-viewed-row")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Continue last viewed schedule" })).toBeInTheDocument();
    expect(screen.getByText("Weekly architecture review")).toBeInTheDocument();
    screen.getByRole("button", { name: "Open schedule" }).click();
    expect(onOpen).toHaveBeenCalledOnce();
    expect(onOpen).toHaveBeenCalledWith("sched-1");
  });
});
