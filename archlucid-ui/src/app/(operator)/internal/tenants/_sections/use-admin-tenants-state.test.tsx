import { renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { useAdminTenantsState } from "./use-admin-tenants-state";

const replace = vi.fn();

vi.mock("next/navigation", () => ({
  usePathname: () => "/internal/tenants",
  useRouter: () => ({ replace }),
  useSearchParams: () => new URLSearchParams("tenantId=missing-tenant&tenantAction=shut-off"),
}));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({
    callerAuthorityRank: 100,
    isAuthorityLoading: false,
  }),
}));

vi.mock("@/lib/admin-tenants-ops", () => ({
  AUTHORITY_RANK: { AdminAuthority: 50 },
  canProvisionAdminTenantForm: () => false,
  listAdminTenants: vi.fn(async () => [
    { id: "tenant-1", name: "Example", slug: "example", tier: "Standard", createdUtc: null },
  ]),
  provisionAdminTenant: vi.fn(),
  resolveAdminTenantLifecycleStatus: () => "active",
  suspendAdminTenant: vi.fn(),
  unsuspendAdminTenant: vi.fn(),
}));

afterEach(() => {
  vi.clearAllMocks();
});

describe("useAdminTenantsState (ASPECTS-FE-D-44166)", () => {
  it("clears an invalid deep-linked tenant action after load and surfaces status", async () => {
    const { result } = renderHook(() => useAdminTenantsState());

    await waitFor(() => expect(result.current.loading).toBe(false));

    expect(replace).toHaveBeenCalled();
    expect(result.current.actionMessage).toMatch(/No tenant matched the link/);
    expect(result.current.pendingTenantAction).toBeNull();
  });
});