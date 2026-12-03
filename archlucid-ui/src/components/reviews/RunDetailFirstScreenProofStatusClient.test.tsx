import { QueryClient } from "@tanstack/react-query";
import { fireEvent, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  RUN_DETAIL_PROOF_STATUS_UNAVAILABLE_BODY,
  RUN_DETAIL_PROOF_STATUS_UNAVAILABLE_HEADING,
} from "@/lib/runs/run-detail-first-screen-proof-status";
import { renderWithOperatorQuery } from "@/testing/operator-query-test-helpers";

import { RunDetailFirstScreenProofStatusClient } from "./RunDetailFirstScreenProofStatusClient";

/** No retries, so a fetch count assertion measures the retry button rather than TanStack backoff. */
function createNoRetryQueryClient(): QueryClient {
  return new QueryClient({ defaultOptions: { queries: { retry: false } } });
}

describe("RunDetailFirstScreenProofStatusClient", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("renders nothing when execution failed before a sendable review existed", () => {
    vi.stubGlobal("fetch", vi.fn());

    renderWithOperatorQuery(
      <RunDetailFirstScreenProofStatusClient runId="run-1" legacyRunStatus="Failed" />,
      { queryClient: createNoRetryQueryClient() },
    );

    expect(screen.queryByTestId("run-detail-first-screen-proof-status")).not.toBeInTheDocument();
    expect(screen.queryByTestId("run-detail-first-screen-proof-status-load-failed")).not.toBeInTheDocument();
    expect(vi.mocked(fetch)).not.toHaveBeenCalled();
  });

  it("shows retry instead of vanishing when proof status fails to load", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () => new Response("boom", { status: 503 })),
    );

    renderWithOperatorQuery(<RunDetailFirstScreenProofStatusClient runId="run-1" />, {
      queryClient: createNoRetryQueryClient(),
    });

    expect(await screen.findByTestId("run-detail-first-screen-proof-status-load-failed")).toBeInTheDocument();
    expect(screen.getByText(RUN_DETAIL_PROOF_STATUS_UNAVAILABLE_HEADING)).toBeInTheDocument();
    expect(screen.getByText(RUN_DETAIL_PROOF_STATUS_UNAVAILABLE_BODY)).toBeInTheDocument();
    expect(screen.getByText("Needs attention")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open Activity tab" })).toHaveAttribute(
      "href",
      "/architecture/reviews/run-1?reviewTab=activity",
    );
    expect(screen.queryByTestId("run-detail-first-screen-proof-status")).not.toBeInTheDocument();
    const fetchCallsBeforeRetry = vi.mocked(fetch).mock.calls.length;
    expect(fetchCallsBeforeRetry).toBeGreaterThanOrEqual(1);

    fireEvent.click(screen.getByTestId("run-detail-first-screen-proof-status-retry"));

    await waitFor(() => {
      expect(vi.mocked(fetch).mock.calls.length).toBeGreaterThan(fetchCallsBeforeRetry);
    });
  });

  it("replaces the load failure with the returned proof state after retry succeeds", async () => {
    const fetchProof = vi.fn<() => Promise<Response>>()
      .mockResolvedValueOnce(new Response("temporarily unavailable", { status: 503 }))
      .mockResolvedValueOnce(Response.json({ proofPackageCompleteness: null }));
    vi.stubGlobal("fetch", vi.fn(async (path: RequestInfo | URL) => {
      if (path === "/api/proxy/v1/pilots/runs/run-1/pilot-run-deltas") {
        return fetchProof();
      }
      if (path === "/api/proxy/v1/diagnostics/client-error") {
        return new Response(null, { status: 204 });
      }
      throw new Error("Unexpected URL in proof-status test.");
    }));

    renderWithOperatorQuery(<RunDetailFirstScreenProofStatusClient runId="run-1" />, {
      queryClient: createNoRetryQueryClient(),
    });

    const retry = await screen.findByRole("button", { name: "Retry load" });
    fireEvent.click(retry);

    const proof = await screen.findByTestId("run-detail-first-screen-proof-status");
    expect(proof).toHaveTextContent(/\bHOLD\b/);
    expect(screen.queryByTestId("run-detail-first-screen-proof-status-load-failed")).not.toBeInTheDocument();
    expect(fetchProof).toHaveBeenCalledTimes(2);
  });
});
