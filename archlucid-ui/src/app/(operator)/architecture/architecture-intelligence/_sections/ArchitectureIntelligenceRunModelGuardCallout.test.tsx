import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { ApiLoadFailureState } from "@/lib/api-load-failure";

const runModelQueryMock = vi.hoisted(() => ({
  blockedReason: null as string | null,
  failure: null as ApiLoadFailureState | null,
}));

vi.mock("@/hooks/use-architecture-intelligence-run-model-query", () => ({
  useArchitectureIntelligenceRunModelQuery: () => runModelQueryMock,
}));

import { ArchitectureIntelligenceRunModelGuardCallout } from "./ArchitectureIntelligenceRunModelGuardCallout";

describe("ArchitectureIntelligenceRunModelGuardCallout", () => {
  it("renders nothing when load succeeds", () => {
    runModelQueryMock.blockedReason = null;
    runModelQueryMock.failure = null;

    const { container } = render(<ArchitectureIntelligenceRunModelGuardCallout runId="run-1" />);

    expect(container).toBeEmptyDOMElement();
  });

  it("renders blocked reason as an alert with warning typography", () => {
    runModelQueryMock.blockedReason = "Run model blocked: sealed manifest required.";
    runModelQueryMock.failure = {
      httpStatus: 409,
      message: "Conflict",
      problem: { detail: "Run model blocked: sealed manifest required." },
      correlationId: null,
      retryAfterSeconds: null,
    };

    render(<ArchitectureIntelligenceRunModelGuardCallout runId="run-1" />);

    const alert = screen.getByRole("alert");

    expect(alert).toHaveAttribute("data-testid", "architecture-intelligence-run-model-blocked");
    expect(alert).toHaveTextContent("Run model blocked: sealed manifest required.");
    expect(alert.className).toMatch(/text-rose-700/);
  });

  it("renders OperatorApiProblem on non-blocked fetch failure", () => {
    runModelQueryMock.blockedReason = null;
    runModelQueryMock.failure = {
      httpStatus: 500,
      message: "Server error",
      problem: null,
      correlationId: null,
      retryAfterSeconds: null,
    };

    render(<ArchitectureIntelligenceRunModelGuardCallout runId="run-1" />);

    expect(screen.getByTestId("architecture-intelligence-run-model-blocked")).toBeInTheDocument();
    expect(screen.getByText("Server error")).toBeInTheDocument();
  });
});