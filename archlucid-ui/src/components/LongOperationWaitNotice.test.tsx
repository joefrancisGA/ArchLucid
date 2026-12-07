import { act, render, screen } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { LongOperationWaitNotice } from "@/components/LongOperationWaitNotice";

describe("LongOperationWaitNotice", () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("renders nothing when inactive", () => {
    const { container } = render(
      <LongOperationWaitNotice active={false} operationLabel="Finalizing architecture review" />,
    );
    expect(container).toBeEmptyDOMElement();
  });

  it("shows named stage while active and escalates with fake timers", async () => {
    render(
      <LongOperationWaitNotice
        active
        operationLabel="Finalizing architecture review"
        stageLabel="Saving finalized review record"
      />,
    );

    expect(screen.getByTestId("long-operation-wait-notice")).toHaveTextContent(
      "Saving finalized review record",
    );
    expect(screen.getByTestId("long-operation-queue-status")).toHaveTextContent(
      "Queue status: Saving finalized review record",
    );
    expect(screen.getByTestId("long-operation-home-page-status-hint")).toHaveTextContent(/Home/i);
    expect(screen.getByTestId("long-operation-wait-notice")).toHaveAttribute("aria-live", "polite");

    await act(async () => {
      vi.advanceTimersByTime(10_500);
    });

    expect(screen.getByTestId("long-operation-wait-notice")).toHaveAttribute(
      "data-escalation-level",
      "after10s",
    );

    await act(async () => {
      vi.advanceTimersByTime(50_000);
    });

    expect(screen.getByTestId("long-operation-wait-notice")).toHaveAttribute(
      "data-escalation-level",
      "timeoutHint",
    );
    const reviewsLink = screen.getByRole("link", { name: "Reviews" });
    expect(reviewsLink).toBeInTheDocument();
    expect(reviewsLink).toHaveAttribute("href", "/architecture/reviews");
    expect(reviewsLink.getAttribute("href")).not.toContain("projectId=default");
  });

  it("keeps the timeout status without recovery links when the caller opts out", async () => {
    render(
      <LongOperationWaitNotice active operationLabel="Preparing suggestions" showTimeoutRecovery={false} />,
    );

    await act(async () => {
      vi.advanceTimersByTime(60_500);
    });

    expect(screen.getByRole("status")).toHaveAttribute("data-escalation-level", "timeoutHint");
    expect(screen.queryByRole("link", { name: "Reviews" })).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: "Help" })).not.toBeInTheDocument();
  });
});
