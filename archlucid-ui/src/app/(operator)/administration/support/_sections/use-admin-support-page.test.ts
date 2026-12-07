import { act, renderHook } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { AUTHORITY_RANK } from "@/lib/nav-authority";
import { ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT } from "@/lib/operator/operator-scope-storage";
import { useAdminSupportPage } from "./use-admin-support-page";

const readOperatorScopeFromStorageMock = vi.fn();

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({ callerAuthorityRank: AUTHORITY_RANK.ExecuteAuthority }),
}));

vi.mock("@/lib/features", () => ({
  isShowSystemAdministrationNavEnabled: () => false,
}));

vi.mock("@/lib/use-support-bundle-download", () => ({
  useSupportBundleDownload: () => ({
    downloading: false,
    bundleStatus: "idle" as const,
    error: null,
    lastGeneratedAt: null,
    onDownload: async () => undefined,
  }),
}));

vi.mock("@/lib/operator/operator-scope-storage", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/operator/operator-scope-storage")>();

  return {
    ...actual,
    readOperatorScopeFromStorage: () => readOperatorScopeFromStorageMock(),
  };
});

describe("useAdminSupportPage", () => {
  afterEach(() => {
    vi.clearAllMocks();
  });

  it("recomputes workspaceLabel when operator workspace scope changes", () => {
    let scopeLabel = "Pilot workspace";

    readOperatorScopeFromStorageMock.mockImplementation(() => ({
      tenantId: "tenant-1",
      workspaceId: scopeLabel === "Pilot workspace" ? "workspace-a" : "workspace-b",
      projectId: "project-1",
      workspaceLabel: scopeLabel,
      projectLabel: "Default",
    }));

    const { result } = renderHook(() => useAdminSupportPage({ demo: false }));

    expect(result.current.workspaceLabel).toBe("Pilot workspace");

    scopeLabel = "Production workspace";

    act(() => {
      window.dispatchEvent(new Event(ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT));
    });

    expect(result.current.workspaceLabel).toBe("Production workspace");
  });

  it("falls back to workspace id when scope has no workspace label", () => {
    readOperatorScopeFromStorageMock.mockReturnValue({
      tenantId: "tenant-1",
      workspaceId: "workspace-raw-id",
      projectId: "project-1",
      workspaceLabel: "   ",
      projectLabel: "Default",
    });

    const { result } = renderHook(() => useAdminSupportPage({ demo: false }));

    expect(result.current.workspaceLabel).toBe("workspace-raw-id");
  });
});