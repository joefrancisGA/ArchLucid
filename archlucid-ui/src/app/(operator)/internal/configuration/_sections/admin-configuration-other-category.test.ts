import { act, renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { ADMIN_CONFIGURATION_SUMMARY_PATH } from "./admin-configuration-constants";
import { useAdminConfigurationPage } from "./use-admin-configuration-page";

describe("configuration category filters", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("lets operators filter to the rendered Other category", async () => {
    vi.stubGlobal("fetch", vi.fn(async (url: string) =>
      Response.json(url === ADMIN_CONFIGURATION_SUMMARY_PATH
        ? { keys: [{ configPath: "no-category" }, { configPath: "has-category", section: "Storage" }] }
        : { ok: true })));
    const { result } = renderHook(() => useAdminConfigurationPage({ demo: false }));

    await waitFor(() => {
      expect(result.current.loadState).toBe("ok");
    });
    expect(result.current.rowsBySection.map((group) => group.section)).toEqual(["Other", "Storage"]);
    expect(result.current.sections).toContain("Other");

    act(() => result.current.setSectionFilter("Other"));
    expect(result.current.filteredRows.map((row) => row.configPath)).toEqual(["no-category"]);

    act(() => result.current.setSectionFilter("Storage"));
    expect(result.current.filteredRows.map((row) => row.configPath)).toEqual(["has-category"]);
  });
});
