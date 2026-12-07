import { beforeEach, describe, expect, it, vi } from "vitest";

import { loadGovernanceFindingsFilterPresets } from "@/components/governance/findings/governance-findings-filter-presets";

describe("governance-findings-filter-presets (ASPECTS-FE-D-45864)", () => {
  beforeEach(() => {
    const store = new Map<string, string>();
    vi.stubGlobal("localStorage", {
      getItem: (key: string) => store.get(key) ?? null,
      setItem: (key: string, value: string) => {
        store.set(key, value);
      },
    });
  });

  it("drops presets whose filter id is not a valid risk register filter", () => {
    localStorage.setItem(
      "archlucid.governance.filterPresets.v1",
      JSON.stringify([
        { id: "valid", label: "Open only", filter: "open" },
        { id: "invalid", label: "Bad preset", filter: "not-a-real-filter" },
      ]),
    );

    expect(loadGovernanceFindingsFilterPresets()).toEqual([
      { id: "valid", label: "Open only", filter: "open" },
    ]);
  });
});