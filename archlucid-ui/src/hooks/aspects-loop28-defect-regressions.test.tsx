import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { createRef } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

vi.unmock("@/hooks/use-core-pilot-commit-context-query");

import { useCompareAgentResultsQuery } from "@/hooks/use-compare-agent-results-query";
import { useCompareRunsEndToEndQuery } from "@/hooks/use-compare-runs-end-to-end-query";
import { useComplianceDriftTrendRangeQuery } from "@/hooks/use-compliance-drift-trend-range-query";
import { useCorePilotCommitContextQuery } from "@/hooks/use-core-pilot-commit-context-query";
import { useElementOutOfView } from "@/hooks/use-element-out-of-view";
import { useExportRecordCompareQuery } from "@/hooks/use-export-record-compare-query";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";

const {
  compareAgentResultsMock,
  compareRunsEndToEndMock,
  getComplianceDriftTrendMock,
  compareExportRecordsMock,
  resolveCorePilotCommitContextFromRunItemsMock,
  fetchCorePilotCommitContextMock,
  concernFetchEnabledMock,
} = vi.hoisted(() => ({
  compareAgentResultsMock: vi.fn(),
  compareRunsEndToEndMock: vi.fn(),
  getComplianceDriftTrendMock: vi.fn(),
  compareExportRecordsMock: vi.fn(),
  resolveCorePilotCommitContextFromRunItemsMock: vi.fn(),
  fetchCorePilotCommitContextMock: vi.fn(),
  concernFetchEnabledMock: vi.fn(() => true),
}));

vi.mock("@/lib/api/architecture-runs-compare", () => ({
  compareAgentResults: compareAgentResultsMock,
}));

vi.mock("@/lib/api/architecture-runs", () => ({
  compareRunsEndToEnd: compareRunsEndToEndMock,
}));

vi.mock("@/lib/api", () => ({
  getComplianceDriftTrend: getComplianceDriftTrendMock,
}));

vi.mock("@/lib/api/export-record-compare-api", () => ({
  compareExportRecords: compareExportRecordsMock,
}));

vi.mock("@/lib/core-pilot-commit-context", () => ({
  resolveCorePilotCommitContextFromRunItems: resolveCorePilotCommitContextFromRunItemsMock,
  fetchCorePilotCommitContext: fetchCorePilotCommitContextMock,
}));

vi.mock("@/lib/product-line/architecture-only-proxy-api", () => ({
  shouldSkipArchitectureOnlyProxyApi: () => false,
}));

vi.mock("@/lib/operator/operator-home-lifecycle-notify", () => ({
  subscribeOperatorHomeLifecycleRefresh: () => () => {},
}));

vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => "scope-test",
}));

vi.mock("@/components/shell/OperatorShellStatusQueryGate", () => ({
  useOperatorShellStatusConcernFetchEnabled: concernFetchEnabledMock,
}));

function createWrapper(queryClient: QueryClient) {
  return function Wrapper({ children }: { children: React.ReactNode }) {
    return <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>;
  };
}

function hookSource(relativePath: string): string {
  return readFileSync(join(process.cwd(), relativePath), "utf8");
}

describe("ASPECTS-FE-D-47697-attention-partition-alerts-page-ungated", () => {
  it("gates alerts inbox page query behind shell concern fetch enabled", () => {
    const source = hookSource("src/hooks/use-attention-partition-previews.ts");

    expect(source).toContain("useOperatorShellStatusConcernFetchEnabled");
    expect(source).toMatch(/enabled:\s*concernFetchEnabled/);
  });
});

describe("ASPECTS-FE-D-47702-compare-agent-results-same-run-enabled", () => {
  beforeEach(() => {
    compareAgentResultsMock.mockReset();
  });

  it("does not fetch when left and right run ids match", async () => {
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    });

    renderHook(
      () =>
        useCompareAgentResultsQuery({
          leftRunId: "run-a",
          rightRunId: "run-a",
        }),
      { wrapper: createWrapper(queryClient) },
    );

    await waitFor(() => {
      expect(compareAgentResultsMock).not.toHaveBeenCalled();
    });
  });
});

describe("ASPECTS-FE-D-47706-compare-e2e-same-run-enabled", () => {
  beforeEach(() => {
    compareRunsEndToEndMock.mockReset();
  });

  it("does not fetch end-to-end compare for the same run id", async () => {
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    });

    renderHook(() => useCompareRunsEndToEndQuery("run-a", "run-a"), {
      wrapper: createWrapper(queryClient),
    });

    await waitFor(() => {
      expect(compareRunsEndToEndMock).not.toHaveBeenCalled();
    });
  });
});

describe("ASPECTS-FE-D-47711-compliance-drift-range-empty-bounds", () => {
  beforeEach(() => {
    getComplianceDriftTrendMock.mockReset();
  });

  it("does not fetch when from or to bounds are empty", async () => {
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    });

    renderHook(() => useComplianceDriftTrendRangeQuery("", "2026-01-02T00:00:00Z"), {
      wrapper: createWrapper(queryClient),
    });

    await waitFor(() => {
      expect(getComplianceDriftTrendMock).not.toHaveBeenCalled();
    });
  });
});

describe("ASPECTS-FE-D-47713-core-pilot-seed-not-in-query-key", () => {
  beforeEach(() => {
    resolveCorePilotCommitContextFromRunItemsMock.mockReset();
    fetchCorePilotCommitContextMock.mockReset();
    resolveCorePilotCommitContextFromRunItemsMock.mockResolvedValue({
      hasCommittedManifest: true,
      committedReviewCount: 1,
      latestRunId: "run-seed",
      firstCommittedRunId: "run-seed",
      secondCommittedRunId: null,
      latestRunReadyToFinalize: false,
      sealedReviewRecord: null,
    });
    fetchCorePilotCommitContextMock.mockResolvedValue({
      hasCommittedManifest: false,
      committedReviewCount: 0,
      latestRunId: null,
      firstCommittedRunId: null,
      secondCommittedRunId: null,
      latestRunReadyToFinalize: false,
      sealedReviewRecord: null,
    });
  });

  it("keys seeded and unseeded commit-context queries separately", async () => {
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    });

    const { rerender } = renderHook(
      ({ seedRunItems }: { seedRunItems?: readonly { runId: string }[] }) =>
        useCorePilotCommitContextQuery({ seedRunItems }),
      {
        wrapper: createWrapper(queryClient),
        initialProps: { seedRunItems: [{ runId: "run-seed" }] },
      },
    );

    await waitFor(() => {
      expect(resolveCorePilotCommitContextFromRunItemsMock).toHaveBeenCalledTimes(1);
    });

    rerender({ seedRunItems: undefined });

    await waitFor(() => {
      expect(fetchCorePilotCommitContextMock).toHaveBeenCalledTimes(1);
    });

    const seededKey = operatorQueryKeys.corePilotCommitContextQueryKey(["run-seed"]);
    const unseededKey = operatorQueryKeys.corePilotCommitContextQueryKey(null);

    expect(seededKey).not.toEqual(unseededKey);
  });
});

describe("ASPECTS-FE-D-47727-element-out-of-view-missed-late-ref", () => {
  let intersectionCallback: ((entries: IntersectionObserverEntry[]) => void) | null = null;

  beforeEach(() => {
    intersectionCallback = null;

    class MockIntersectionObserver {
      constructor(callback: IntersectionObserverCallback) {
        intersectionCallback = callback as (entries: IntersectionObserverEntry[]) => void;
      }

      observe(): void {
        return;
      }

      disconnect(): void {
        return;
      }
    }

    vi.stubGlobal("IntersectionObserver", MockIntersectionObserver);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("reattaches when the ref target mounts after the hook enables", async () => {
    const elementRef = createRef<HTMLDivElement>();
    const queryClient = new QueryClient();

    const { rerender } = renderHook(
      ({ enabled }) => useElementOutOfView(elementRef, enabled),
      {
        wrapper: createWrapper(queryClient),
        initialProps: { enabled: false },
      },
    );

    rerender({ enabled: true });
    const element = document.createElement("div");
    elementRef.current = element;

    await waitFor(() => {
      expect(intersectionCallback).not.toBeNull();
    });

    intersectionCallback?.([{ isIntersecting: false } as IntersectionObserverEntry]);
  });
});

describe("ASPECTS-FE-D-47731-export-record-compare-same-id", () => {
  beforeEach(() => {
    compareExportRecordsMock.mockReset();
  });

  it("does not fetch when both export record ids are identical", async () => {
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    });

    renderHook(
      () =>
        useExportRecordCompareQuery({
          leftExportRecordId: "export-a",
          rightExportRecordId: "export-a",
        }),
      { wrapper: createWrapper(queryClient) },
    );

    await waitFor(() => {
      expect(compareExportRecordsMock).not.toHaveBeenCalled();
    });
  });
});