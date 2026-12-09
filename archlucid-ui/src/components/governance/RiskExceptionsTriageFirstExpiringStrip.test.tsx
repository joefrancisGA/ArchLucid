import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { RiskExceptionsTriageFirstExpiringStrip } from "./RiskExceptionsTriageFirstExpiringStrip";

describe("RiskExceptionsTriageFirstExpiringStrip", () => {
  beforeEach(() => {
    window.localStorage.removeItem("archlucid_risk_exceptions_triage_first_expiring_strip_dismissed_v1");
  });

  it("calls extend for the target waiver", async () => {
    const onExtend = vi.fn();

    render(
      <RiskExceptionsTriageFirstExpiringStrip
        target={{
          riskExceptionId: "exc-1",
          findingId: "finding-phi",
          expiresAtUtc: "2026-09-01T00:00:00.000Z",
          rationale: "Temporary waiver",
        }}
        onExtend={onExtend}
      />,
    );

    await waitFor(() => {
      expect(screen.getByTestId("risk-exceptions-triage-first-expiring-strip")).toBeInTheDocument();
    });
    expect(screen.getByRole("note")).toBeInTheDocument();
    expect(screen.getByText(/finding-phi/)).toBeInTheDocument();
    screen.getByTestId("risk-exceptions-triage-first-expiring-extend").click();
    expect(onExtend).toHaveBeenCalledOnce();
    expect(onExtend).toHaveBeenCalledWith("exc-1");
  });
});
