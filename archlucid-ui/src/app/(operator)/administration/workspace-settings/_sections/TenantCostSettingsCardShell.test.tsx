import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { TenantCostSettingsCardShell } from "@/app/(operator)/administration/workspace-settings/_sections/TenantCostSettingsCardShell";
import type { TenantCostSettingsFormState } from "@/app/(operator)/administration/workspace-settings/_sections/use-tenant-cost-settings-form";

function buildCostSettingsShellState(
  overrides: Partial<TenantCostSettingsFormState> & { readonly tenantDisplayName: string },
): TenantCostSettingsFormState & { readonly tenantDisplayName: string } {
  const refetch = vi.fn();

  return {
    canEdit: true,
    costSettingsQuery: { isFetching: false, refetch } as TenantCostSettingsFormState["costSettingsQuery"],
    saving: false,
    isTenantConfigured: false,
    updatedUtc: null,
    hourlyRate: "150",
    incidentCost: "25000",
    eaDiscountPercentage: "0",
    setHourlyRate: vi.fn(),
    setIncidentCost: vi.fn(),
    setEaDiscountPercentage: vi.fn(),
    saveConfirmation: null,
    setSaveConfirmation: vi.fn(),
    saveError: null,
    fieldValidation: {
      valid: true,
      hourlyError: null,
      incidentError: null,
      eaError: null,
    },
    onSave: vi.fn(),
    loadFailure: null,
    loading: false,
    helperCopy: "Helper copy",
    saveSteps: [],
    saveEmphasizedStepId: null,
    documentGuards: {
      dialogOpen: false,
      dialogMessage: "",
      confirmLeave: vi.fn(),
      cancelLeave: vi.fn(),
    },
    demoMode: false,
    dirty: false,
    ...overrides,
  };
}

describe("TenantCostSettingsCardShell (ASPECTS-41522)", () => {
  it("shows only load failure recovery when hydrate failed", () => {
    render(
      <TenantCostSettingsCardShell
        {...buildCostSettingsShellState({
          tenantDisplayName: "Acme Architecture",
          loadFailure: "Cost settings could not be loaded.",
          loading: false,
        })}
      />,
    );

    expect(screen.getByTestId("tenant-cost-settings-load-failure")).toBeInTheDocument();
    expect(screen.queryByTestId("tenant-cost-hourly-rate")).not.toBeInTheDocument();
    expect(screen.queryByTestId("tenant-cost-settings-save")).not.toBeInTheDocument();
    expect(screen.queryByText("Loading cost settings…")).not.toBeInTheDocument();
  });

  it("shows loading copy until hydrate succeeds", () => {
    render(
      <TenantCostSettingsCardShell
        {...buildCostSettingsShellState({
          tenantDisplayName: "Acme Architecture",
          loadFailure: null,
          loading: true,
        })}
      />,
    );

    expect(screen.getByText("Loading cost settings…")).toBeInTheDocument();
    expect(screen.queryByTestId("tenant-cost-settings-load-failure")).not.toBeInTheDocument();
    expect(screen.queryByTestId("tenant-cost-hourly-rate")).not.toBeInTheDocument();
  });
});