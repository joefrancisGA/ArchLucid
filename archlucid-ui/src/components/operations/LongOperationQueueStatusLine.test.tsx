import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { LongOperationQueueStatusLine } from "@/components/operations/LongOperationQueueStatusLine";

describe("LongOperationQueueStatusLine", () => {
  it("first displays elapsed time at the ten-second refresh boundary", () => {
    const { rerender } = render(
      <LongOperationQueueStatusLine stageLabel="Queued" elapsedMs={9_999} testId="queue-status-line" />,
    );

    const line = screen.getByTestId("queue-status-line");
    expect(line).toHaveTextContent(/Queue status:/);
    expect(line).toHaveTextContent(/Queued/);
    expect(line).not.toHaveTextContent(/\(10s\)/);

    rerender(
      <LongOperationQueueStatusLine stageLabel="Queued" elapsedMs={10_000} testId="queue-status-line" />,
    );

    expect(line).toHaveTextContent(/Queue status:/);
    expect(line).toHaveTextContent(/Queued/);
    expect(line).toHaveTextContent(/\(10s\)/);
  });

  it("renders a bold queue status label with the stage value", () => {
    render(<LongOperationQueueStatusLine stageLabel="Queued" testId="queue-status-line" />);

    const line = screen.getByTestId("queue-status-line");
    expect(line).toHaveTextContent("Queue status: Queued");
    expect(line.querySelector("span")).toHaveClass("font-semibold");
    expect(line.querySelector("span")).toHaveTextContent("Queue status:");
  });

  it("appends elapsed duration after the first 10s refresh", () => {
    render(
      <LongOperationQueueStatusLine stageLabel="Queued" elapsedMs={12_000} testId="queue-status-line" />,
    );

    expect(screen.getByTestId("queue-status-line")).toHaveTextContent("Queue status: Queued (12s)");
  });
});
