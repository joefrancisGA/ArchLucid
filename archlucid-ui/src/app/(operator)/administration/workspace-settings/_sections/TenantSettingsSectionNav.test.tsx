import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("next/navigation", () => ({
  usePathname: () => "/administration/workspace-settings",
  useSearchParams: () => new URLSearchParams(),
}));

import { TenantSettingsSectionNav } from "./TenantSettingsSectionNav";

describe("TenantSettingsSectionNav", () => {
  it("renders same-page links for every workspace settings section", () => {
    render(<TenantSettingsSectionNav />);

    const nav = screen.getByRole("navigation", { name: "Workspace settings sections" });

    expect(nav).toBeInTheDocument();

    const requiredSectionLinks = [
      ["General", "#tenant-settings-section-general"],
      ["Business settings", "#tenant-settings-section-business"],
      ["Support & diagnostics", "#tenant-settings-section-support"],
      ["Governance", "#tenant-settings-section-governance"],
      ["Advanced", "/administration/workspace-settings?settingsQualityAdvancedOpen=1"],
    ] as const;

    for (const [name, href] of requiredSectionLinks) {
      expect(screen.getByRole("link", { name, exact: true })).toHaveAttribute("href", href);
    }

    expect(screen.getByRole("link", { name: "General" })).toHaveAttribute("aria-current", "page");
  });
});
