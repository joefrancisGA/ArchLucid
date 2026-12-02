import { renderHook } from "@testing-library/react";
import { expect, it, vi } from "vitest";

import { useGovernanceOverviewLoadState } from "./use-governance-overview-load-state";

const fixtures = vi.hoisted(() => ({
  dashboard: { isPending: false, isError: false, isFetching: false, refetch: vi.fn() },
  decisions: { isPending: false, isError: false, isFetching: false, refetch: vi.fn() },
  attestation: {
    isPending: false,
    isError: true,
    error: new Error("Attestation unavailable"),
    isFetching: false,
    refetch: vi.fn(),
  },
}));

vi.mock("@/hooks/use-governance-dashboard-query", () => ({
  useGovernanceDashboardQuery: () => fixtures.dashboard,
}));
vi.mock("@/hooks/use-governance-decisions-needed-summary-query", () => ({
  useGovernanceDecisionsNeededSummaryQuery: () => fixtures.decisions,
}));
vi.mock("@/hooks/use-realized-value-attestation-query", () => ({
  useRealizedValueAttestationQuery: () => fixtures.attestation,
}));

it("retries the failed attestation and reports its refresh in progress", () => {
  const { result, rerender } = renderHook(useGovernanceOverviewLoadState);
  expect(result.current.loadState.status).toBe("error");

  result.current.retryOverview();
  expect(fixtures.dashboard.refetch).toHaveBeenCalledOnce();
  expect(fixtures.decisions.refetch).toHaveBeenCalledOnce();
  expect(fixtures.attestation.refetch).toHaveBeenCalledOnce();

  fixtures.attestation.isFetching = true;
  rerender();
  expect(result.current.summaryRefreshing).toBe(true);
});
