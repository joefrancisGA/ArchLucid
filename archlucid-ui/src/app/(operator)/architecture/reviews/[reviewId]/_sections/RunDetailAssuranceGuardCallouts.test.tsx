import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { ApiLoadFailureState } from "@/lib/api-load-failure";

const lineageQueryMock = vi.hoisted(() => ({
  blockedReason: null as string | null,
  failure: null as ApiLoadFailureState | null,
}));

const comparisonHistoryQueryMock = vi.hoisted(() => ({
  blockedReason: null as string | null,
  failure: null as ApiLoadFailureState | null,
}));

vi.mock("@/hooks/use-export-lineage-verify-query", () => ({
  useExportLineageVerifyQuery: () => lineageQueryMock,
}));

vi.mock("@/hooks/use-run-comparison-history-query", () => ({
  useRunComparisonHistoryQuery: () => comparisonHistoryQueryMock,
}));

vi.mock("@/components/operator/OperatorApiProblem", () => ({
  OperatorApiProblem: ({ failure }: { failure: ApiLoadFailureState }) => (
    <div data-testid="operator-api-problem">{failure.message}</div>
  ),
}));

import { RunDetailAssuranceGuardCallouts } from "./RunDetailAssuranceGuardCallouts";

describe("RunDetailAssuranceGuardCallouts", () => {
  it("renders independent lineage and comparison blocked copy when both surfaces fail", () => {
    lineageQueryMock.blockedReason = "Lineage verify is blocked until the package is sealed.";
    lineageQueryMock.failure = null;
    comparisonHistoryQueryMock.blockedReason = "Comparison history is unavailable for draft packages.";
    comparisonHistoryQueryMock.failure = null;

    render(<RunDetailAssuranceGuardCallouts runId="run-1" />);

    expect(screen.getByTestId("run-detail-assurance-guard-lineage")).toHaveTextContent(
      "Lineage verify is blocked until the package is sealed.",
    );
    expect(screen.getByTestId("run-detail-assurance-guard-comparison-history")).toHaveTextContent(
      "Comparison history is unavailable for draft packages.",
    );
  });

  it("keeps lineage failure visible when comparison history is healthy", () => {
    lineageQueryMock.blockedReason = null;
    lineageQueryMock.failure = {
      message: "Lineage verify failed",
      problem: null,
      correlationId: null,
      httpStatus: 503,
      retryAfterSeconds: null,
    };
    comparisonHistoryQueryMock.blockedReason = null;
    comparisonHistoryQueryMock.failure = null;

    render(<RunDetailAssuranceGuardCallouts runId="run-1" />);

    expect(screen.getByTestId("run-detail-assurance-guard-lineage")).toBeInTheDocument();
    expect(screen.getByTestId("operator-api-problem")).toHaveTextContent("Lineage verify failed");
    expect(screen.queryByTestId("run-detail-assurance-guard-comparison-history")).toBeNull();
  });
});