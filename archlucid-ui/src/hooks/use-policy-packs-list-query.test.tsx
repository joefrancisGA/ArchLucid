import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { writeOperatorScopeToStorage } from "@/lib/operator/operator-scope-storage";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";

const listPolicyPacks = vi.hoisted(() => vi.fn());

vi.mock("@/lib/api", () => ({
  listPolicyPacks,
}));

import { usePolicyPacksListQuery } from "./use-policy-packs-list-query";

const tenantA = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
const workspaceA = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
const projectA = "cccccccc-cccc-cccc-cccc-cccccccccccc";
const tenantB = "dddddddd-dddd-dddd-dddd-dddddddddddd";

function createWrapper() {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });

  return function Wrapper({ children }: { children: ReactNode }) {
    return <QueryClientProvider client={client}>{children}</QueryClientProvider>;
  };
}

describe("usePolicyPacksListQuery", () => {
  beforeEach(() => {
    writeOperatorScopeToStorage({ tenantId: tenantA, workspaceId: workspaceA, projectId: projectA });
    listPolicyPacks.mockResolvedValue([]);
  });

  afterEach(() => {
    listPolicyPacks.mockReset();
  });

  it("includes operator scope in the query key", () => {
    const scope = { tenantId: tenantA, workspaceId: workspaceA, projectId: projectA };

    expect(operatorQueryKeys.policyPacksList(scope)).toEqual([
      "operator",
      "governance",
      "policy-packs-list",
      scope,
    ]);
  });

  it("refetches when operator scope changes", async () => {
    const { result, rerender } = renderHook(() => usePolicyPacksListQuery(), {
      wrapper: createWrapper(),
    });

    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(listPolicyPacks).toHaveBeenCalledTimes(1);

    writeOperatorScopeToStorage({ tenantId: tenantB, workspaceId: workspaceA, projectId: projectA });
    rerender();

    await waitFor(() => expect(listPolicyPacks).toHaveBeenCalledTimes(2));
  });
});
