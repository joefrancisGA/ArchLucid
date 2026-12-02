import { renderHook, waitFor } from "@testing-library/react";
import { afterEach, expect, it, vi } from "vitest";

import { AUTHORITY_RANK } from "@/lib/nav-authority";
import { useSettingsRolesPage } from "./use-settings-roles-page";

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({ callerAuthorityRank: AUTHORITY_RANK.AdminAuthority, isAuthorityLoading: false }),
}));
vi.mock("@/lib/api-keys-settings-access", () => ({
  isApiKeysSettingsSurfaceEnabled: () => false,
}));

afterEach(() => {
  vi.unstubAllGlobals();
});

it("keeps the loaded user directory when the optional SCIM source check drops", async () => {
  vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
    if (String(input).endsWith("/admin/scim/tokens")) {
      throw new TypeError("Network request failed (fixture)");
    }
    return Response.json({ users: [{ userId: "user-1", displayName: "Sample User", email: "user@example.test", role: "Operator" }] });
  }));

  const { result } = renderHook(() => useSettingsRolesPage({ demo: false }));

  await waitFor(() => expect(result.current.loading).toBe(false));
  expect(result.current.sortedRows).toEqual([expect.objectContaining({ id: "user-1", name: "Sample User" })]);
  expect(result.current.usersNote).toBeNull();
  expect(result.current.usersDirectorySource).toBeNull();
});
