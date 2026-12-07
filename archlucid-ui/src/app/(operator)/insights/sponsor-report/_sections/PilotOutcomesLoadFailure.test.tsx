import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { PilotOutcomesLoadFailure } from "./PilotOutcomesLoadFailure";

const buildReportProblemContextMock = vi.fn();

vi.mock("@/components/support/FatalPageReportProblemAction", () => ({
  FatalPageReportProblemSupportRow: (props: Record<string, unknown>) => {
    buildReportProblemContextMock(props);
    return <div data-testid="fatal-page-report-problem-row" />;
  },
}));

describe("PilotOutcomesLoadFailure", () => {
  it("does not substitute a fake correlation id when the load failure has none", () => {
    render(
      <PilotOutcomesLoadFailure message="Could not load sponsor report." correlationId={null} onRetry={() => undefined} />,
    );

    expect(screen.getByTestId("pilot-outcomes-load-failure")).toBeInTheDocument();
    expect(buildReportProblemContextMock).toHaveBeenCalledWith(
      expect.objectContaining({
        correlationId: null,
        surfaceId: "sponsor-value-report-load-failure",
      }),
    );
    expect(buildReportProblemContextMock.mock.calls[0]?.[0]?.correlationId).not.toBe("sponsor-report-load");
  });

  it("threads a trimmed server correlation id when present", () => {
    render(
      <PilotOutcomesLoadFailure
        message="Could not load sponsor report."
        correlationId="  corr-abc-123  "
        onRetry={() => undefined}
      />,
    );

    expect(buildReportProblemContextMock).toHaveBeenCalledWith(
      expect.objectContaining({
        correlationId: "corr-abc-123",
      }),
    );
  });
});