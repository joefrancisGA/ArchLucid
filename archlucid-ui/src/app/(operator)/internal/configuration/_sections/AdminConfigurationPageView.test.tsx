import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
}));

import { AdminConfigurationPageView } from "./AdminConfigurationPageView";
import type { AdminConfigurationPageViewModel } from "./admin-configuration-view-model";

function buildModel(overrides: Partial<AdminConfigurationPageViewModel>): AdminConfigurationPageViewModel {
  return {
    isDemo: false,
    loadState: "ok",
    lintState: "idle",
    lint: null,
    search: "",
    setSearch: vi.fn(),
    sectionFilter: "__all__",
    setSectionFilter: vi.fn(),
    sections: ["Hosting"],
    filteredRows: [],
    rowsBySection: [{ section: "Hosting", items: [] }],
    refreshAll: vi.fn(),
    ...overrides,
  };
}

describe("AdminConfigurationPageView (ASPECTS-FE-D-43962)", () => {
  it("hides catalog tables and shows busy chrome while loading", () => {
    render(
      <AdminConfigurationPageView
        model={buildModel({
          loadState: "loading",
          rowsBySection: [
            {
              section: "Hosting",
              items: [
                {
                  section: "Hosting",
                  configPath: "Hosting:Role",
                  isSet: true,
                  requirementKind: "None",
                  description: "Stale row",
                  sources: ["appsettings"],
                  effectiveValue: "Combined",
                },
              ],
            },
          ],
        })}
      />,
    );

    const loading = screen.getByTestId("admin-configuration-catalog-loading");
    expect(loading).toHaveAttribute("aria-busy", "true");
    expect(screen.queryByTestId("admin-configuration-table-hosting")).not.toBeInTheDocument();
  });
});