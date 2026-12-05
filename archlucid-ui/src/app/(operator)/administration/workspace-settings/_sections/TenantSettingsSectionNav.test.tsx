import { act, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("next/navigation", () => ({
  usePathname: () => "/administration/workspace-settings",
  useSearchParams: () => new URLSearchParams(),
}));

import { TenantSettingsSectionNav } from "./TenantSettingsSectionNav";

describe("TenantSettingsSectionNav", () => {
  it("keeps the most visible section when another section's observer entry changes", () => {
    let onChange!: IntersectionObserverCallback;
    class Observer {
      constructor(callback: IntersectionObserverCallback) { onChange = callback; }
      observe() {}
      disconnect() {}
    }
    vi.stubGlobal("IntersectionObserver", Observer);

    try {
      render(<><TenantSettingsSectionNav /><section id="tenant-settings-section-general" /><section id="tenant-settings-section-business" /></>);
      const entry = (id: string, intersectionRatio: number) => ({
        target: document.getElementById(id)!, intersectionRatio, isIntersecting: intersectionRatio > 0,
      } as IntersectionObserverEntry);
      const signal = (entries: IntersectionObserverEntry[]) =>
        act(() => onChange(entries, {} as IntersectionObserver));
      signal([entry("tenant-settings-section-general", 0.8), entry("tenant-settings-section-business", 0.2)]);
      signal([entry("tenant-settings-section-business", 0.3)]);

      expect(screen.getByRole("link", { name: "General" })).toHaveAttribute("aria-current", "page");
      expect(window.location.hash).toBe("#tenant-settings-section-general");
      signal([entry("tenant-settings-section-general", 0)]);
      expect(screen.getByRole("link", { name: "Business settings" })).toHaveAttribute("aria-current", "page");
    } finally {
      vi.unstubAllGlobals();
      window.history.replaceState(null, "", "/");
    }
  });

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
