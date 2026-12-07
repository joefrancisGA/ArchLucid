import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

let searchParams = new URLSearchParams();

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal, {
    usePathname: () => "/architecture/reviews/new",
    useSearchParams: () => searchParams,
  });
});

import { ArchitectureRequestWizardHelpDrawer } from "@/components/wizard/ArchitectureRequestWizardHelpDrawer";

describe("ArchitectureRequestWizardHelpDrawer", () => {
  it("opens a side panel with documentation links", () => {
    searchParams = new URLSearchParams();
    render(<ArchitectureRequestWizardHelpDrawer />);

    fireEvent.click(screen.getByTestId("architecture-wizard-help-drawer-trigger"));

    expect(screen.getByRole("dialog", { name: /documentation/i })).toBeInTheDocument();
    expect(screen.getAllByRole("link", { name: /^view in help$/i }).length).toBeGreaterThanOrEqual(4);
  });

  it("does not link wizard help to eng API contracts (TB-1387)", () => {
    searchParams = new URLSearchParams();
    render(<ArchitectureRequestWizardHelpDrawer />);

    fireEvent.click(screen.getByTestId("architecture-wizard-help-drawer-trigger"));

    for (const link of screen.getAllByRole("link", { name: /^view in help$/i })) {
      expect(link.getAttribute("href")).not.toContain("governance-api-contracts");
    }

    expect(screen.queryByText(/HTTP API contracts/i)).not.toBeInTheDocument();
    expect(screen.getByText(/Integration readiness/i)).toBeInTheDocument();
  });

  it("resyncs dialog open state when wizardHelpOpen search param changes", () => {
    searchParams = new URLSearchParams("wizardHelpOpen=1");
    const { rerender } = render(<ArchitectureRequestWizardHelpDrawer />);

    expect(screen.getByRole("dialog", { name: /documentation/i })).toBeInTheDocument();

    searchParams = new URLSearchParams();
    rerender(<ArchitectureRequestWizardHelpDrawer />);

    expect(screen.queryByRole("dialog", { name: /documentation/i })).not.toBeInTheDocument();
  });
});