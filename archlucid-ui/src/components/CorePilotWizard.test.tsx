import { render, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { CORE_PILOT_WIZARD_STORAGE_KEY } from "@/lib/core-pilot-wizard-state";

const replaceMock = vi.fn();
const pilotWizardSearch = { value: "" };

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture",
  useRouter: () => ({
  replace: replaceMock,
  push: vi.fn(),
  prefetch: vi.fn(),
  back: vi.fn(),
  forward: vi.fn(),
  refresh: vi.fn(),
}),
  useSearchParams: () => new URLSearchParams(pilotWizardSearch.value),
}));

vi.mock("@/components/GlossaryTooltip", () => ({
  GlossaryTooltip: ({ children }: { children: React.ReactNode }) => <span>{children}</span>,
}));

vi.mock("@/components/InAppHelpLink", () => ({
  InAppHelpLink: () => null,
}));

import { CorePilotWizardLauncher } from "./CorePilotWizard";

describe("CorePilotWizardLauncher URL sync", () => {
  beforeEach(() => {
    replaceMock.mockClear();
    pilotWizardSearch.value = "";
    window.localStorage.removeItem(CORE_PILOT_WIZARD_STORAGE_KEY);
  });

  afterEach(() => {
    window.localStorage.removeItem(CORE_PILOT_WIZARD_STORAGE_KEY);
  });

  it("strips pilotWizard params when navigator is suppressed via stored preference", async () => {
    pilotWizardSearch.value = "pilotWizard=1&pilotWizardStep=2";
    window.localStorage.setItem(
      CORE_PILOT_WIZARD_STORAGE_KEY,
      JSON.stringify({
        schemaVersion: 1,
        stepIndex: 0,
        status: "in_progress",
        preferences: { dontShowNavigator: true },
        updatedAtUtc: "2026-01-01T00:00:00.000Z",
      }),
    );

    const { container } = render(<CorePilotWizardLauncher />);

    await waitFor(() => {
      expect(replaceMock).toHaveBeenCalledWith("/architecture", { scroll: false });
    });

    expect(container).toBeEmptyDOMElement();
  });

  it("syncs open state to URL when navigator is allowed and pilotWizard=1", async () => {
    pilotWizardSearch.value = "pilotWizard=1";

    render(<CorePilotWizardLauncher />);

    await waitFor(() => {
      expect(replaceMock).toHaveBeenCalledWith(
        expect.stringContaining("pilotWizard=1"),
        { scroll: false },
      );
    });
  });
});