// @vitest-environment jsdom
import { act, renderHook, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";

import { useTenantBrandingAdminSettings } from "@/app/(operator)/administration/branding/use-tenant-branding-admin-settings";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import type { TenantBrandingAdminState } from "@/types/tenant-branding-admin";

const productLineState = vi.hoisted(() => ({ productLine: "security" as const }));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => productLineState,
}));

vi.mock("@/lib/demo-ui-env", () => ({ isNextPublicDemoMode: () => false }));

vi.mock("@/hooks/use-tenant-branding-admin-query", () => ({
  useTenantBrandingAdminQuery: () => ({
    data: undefined,
    isLoading: false,
    error: null,
  }),
}));

const revertTenantBrandingToDefaults = vi.hoisted(() => vi.fn());

vi.mock("@/lib/tenant-branding-admin-client", async (importOriginal) => ({
  ...(await importOriginal<typeof import("@/lib/tenant-branding-admin-client")>()),
  revertTenantBrandingToDefaults,
  saveTenantBrandingDraft: vi.fn(),
  activateTenantBrandingDraft: vi.fn(),
  uploadBrandAsset: vi.fn(),
}));

const emptyAdminState: TenantBrandingAdminState = {
  draft: {},
  active: { isActive: false },
  productDefaults: {},
  validationIssues: [],
  canActivate: false,
};

describe("useTenantBrandingAdminSettings", () => {
  it("uses product line display name in revert confirmation", async () => {
    productLineState.productLine = "security";
    revertTenantBrandingToDefaults.mockResolvedValue(emptyAdminState);

    const client = new QueryClient();
    const wrapper = ({ children }: { children: ReactNode }) => (
      <QueryClientProvider client={client}>{children}</QueryClientProvider>
    );

    const { result, unmount } = renderHook(() => useTenantBrandingAdminSettings({ canEdit: true }), { wrapper });

    try {
      await act(async () => {
        await result.current.onRevert();
      });

      await waitFor(() => {
        expect(result.current.saveConfirmation).toBe("Reverted to SecureNow defaults.");
      });
      expect(revertTenantBrandingToDefaults).toHaveBeenCalled();
      expect(client.getQueryData(operatorQueryKeys.tenantBrandingAdmin)).toEqual(emptyAdminState);
    } finally {
      unmount();
      client.clear();
    }
  });
});