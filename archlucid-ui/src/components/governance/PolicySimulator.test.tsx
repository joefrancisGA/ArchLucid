import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { PolicySimulator } from "./PolicySimulator";

describe("PolicySimulator", () => {
  it("renders passed checks in green and failed checks in red sections", () => {
    render(
      <PolicySimulator
        result={{
          passedChecks: ["control.encryption.at-rest"],
          failedChecks: ["control.phi.minimization"],
          gateResult: { blocked: true, warnOnly: false },
          resolvedRunId: "run-001",
        }}
      />,
    );

    expect(screen.getByTestId("policy-simulator-passed-checks")).toHaveTextContent("control.encryption.at-rest");
    expect(screen.getByTestId("policy-simulator-failed-checks")).toHaveTextContent("control.phi.minimization");
    expect(screen.getByText(/would block finalizing/i)).toBeInTheDocument();
    expect(screen.getByTestId("policy-simulator")).toHaveAttribute("aria-label", expect.stringContaining("dry-run"));
    expect(screen.getByText(/Resolved run: run-001/)).toBeInTheDocument();
  });

  it("shows allow-finalizing copy with warn-only suffix when gate is not blocked", () => {
    render(
      <PolicySimulator
        result={{
          passedChecks: [],
          failedChecks: [],
          gateResult: { blocked: false, warnOnly: true },
          resolvedRunId: "run-warn",
        }}
      />,
    );

    expect(screen.getByText(/would allow finalizing/i)).toBeInTheDocument();
    expect(screen.getByText(/\(warn-only\)/i)).toBeInTheDocument();
  });

  it("renders fallback copy when no passed, failed, or warning checks are returned", () => {
    render(
      <PolicySimulator
        result={{
          passedChecks: [],
          failedChecks: [],
        }}
      />,
    );

    expect(screen.getByText(/No check details returned for this simulation/i)).toBeInTheDocument();
    expect(screen.queryByTestId("policy-simulator-passed-checks")).not.toBeInTheDocument();
  });
});