import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAssignedToMeFindingsQuery } from "@/components/governance/findings/use-assigned-to-me-findings-query";

const { fetchAssignedToMeFindingQueueRowsMock } = vi.hoisted(() => ({
  fetchAssignedToMeFindingQueueRowsMock: vi.fn(),
}));

vi.mock("@/components/governance/findings/governance-findings-query-fetch", () => ({
  fetchAssignedToMeFindingQueueRows: fetchAssignedToMeFindingQueueRowsMock,
}));

vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => "scope-test",
}));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({ currentPrincipal: { email: "alex@example.com" } }),
}));

function createWrapper(queryClient: QueryClient) {
  return function Wrapper({ children }: { children: React.ReactNode }) {
    return <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>;
  };
}

describe("useAssignedToMeFindingsQuery (ASPECTS-FE-D-45867)", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("keeps load failure visible while refresh is in flight", async () => {
    fetchAssignedToMeFindingQueueRowsMock
      .mockResolvedValueOnce({
        rows: [],
        loadFailed: true,
        failure: {
          correlationId: "corr-2",
          httpStatus: 503,
          errorCode: null,
          attemptedAtUtc: "2026-09-13T00:00:00.000Z",
          blockedReason: null,
        },
      })
      .mockImplementationOnce(
        () =>
          new Promise((resolve) => {
            setTimeout(() => {
              resolve({ rows: [], loadFailed: false, failure: null, assignedToMeBasis: "register-only" });
            }, 50);
          }),
      );

    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    });

    const { result } = renderHook(() => useAssignedToMeFindingsQuery(), {
      wrapper: createWrapper(queryClient),
    });

    await waitFor(() => {
      expect(result.current.loadFailed).toBe(true);
    });

    act(() => {
      result.current.refresh();
    });

    await waitFor(() => {
      expect(result.current.refreshing).toBe(true);
      expect(result.current.loadFailed).toBe(true);
      expect(result.current.loadFailure?.correlationId).toBe("corr-2");
    });
  });
});