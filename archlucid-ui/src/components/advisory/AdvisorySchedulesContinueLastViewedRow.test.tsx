import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AdvisorySchedulesContinueLastViewedRow } from "./AdvisorySchedulesContinueLastViewedRow";

describe("AdvisorySchedulesContinueLastViewedRow", () => {
  it("renders continue row for last viewed schedule", () => {
    const onOpen = vi.fn();
    render(
      <AdvisorySchedulesContinueLastViewedRow
        target={{ scheduleId: "sched-1", name: "Weekly advisory scan" }}
        onOpen={onOpen}
      />,
    );

    expect(screen.getByTestId("advisory-schedules-continue-last-viewed-row")).toBeInTheDocument();
    const open = screen.getByRole("button", { name: "Open schedule" });
    expect(open).toBe(screen.getByTestId("advisory-schedules-continue-last-viewed-open"));
    expect(screen.getByText("Weekly advisory scan")).toBeInTheDocument();
    expect(onOpen).not.toHaveBeenCalled();
    fireEvent.click(open);
    expect(onOpen).toHaveBeenCalledExactlyOnceWith("sched-1");
  });
});
