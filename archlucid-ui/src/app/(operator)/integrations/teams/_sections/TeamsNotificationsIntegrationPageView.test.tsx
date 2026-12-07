import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => null,
}));

vi.mock("@/hooks/use-localized-product-copy", () => ({
  useLocalizedProductCopy: () => ({ localize: (value: string) => value }),
}));

vi.mock("@/lib/features", () => ({
  isShowSystemAdministrationNavEnabled: () => false,
}));

import { TEAMS_INTEGRATION_SECRET_NAME_LABEL } from "@/lib/teams-integration-page-copy";

import { TeamsNotificationsIntegrationPageView } from "./TeamsNotificationsIntegrationPageView";
import type { TeamsNotificationsIntegrationPageViewModel } from "./teams-notifications-integration-view-model";

function buildModel(
  overrides: Partial<TeamsNotificationsIntegrationPageViewModel>,
): TeamsNotificationsIntegrationPageViewModel {
  return {
    isDemo: false,
    canMutate: true,
    loading: false,
    saving: false,
    validating: false,
    testing: false,
    failure: null,
    conn: null,
    connectionStatus: "not-configured",
    secretName: "",
    setSecretName: vi.fn(),
    label: "",
    setLabel: vi.fn(),
    catalog: [],
    enabledTriggers: new Set(),
    secretValidation: null,
    testMessage: null,
    testKind: null,
    lastTestMessage: null,
    showTriggerValidationError: false,
    mutationSuccessMessage: null,
    setMutationSuccessMessage: vi.fn(),
    canSendTest: false,
    toggleTrigger: vi.fn(),
    onSelectRecommended: vi.fn(),
    onSelectAll: vi.fn(),
    onClearAll: vi.fn(),
    onValidateSecret: vi.fn(),
    onSendTest: vi.fn(),
    onSave: vi.fn(),
    pendingRemoveConfirm: false,
    requestRemove: vi.fn(),
    cancelRemove: vi.fn(),
    confirmRemove: vi.fn(),
    hasUnsavedEdits: false,
    ...overrides,
  };
}

describe("TeamsNotificationsIntegrationPageView (ASPECTS-FE-D-43948)", () => {
  it("omits kv-secret-error from aria-describedby when there is no name validation error", () => {
    render(<TeamsNotificationsIntegrationPageView model={buildModel({ secretValidation: null })} />);

    const secretInput = screen.getByLabelText(TEAMS_INTEGRATION_SECRET_NAME_LABEL);
    expect(secretInput).toHaveAttribute("aria-describedby", "kv-secret-helper kv-secret-security");
    expect(document.getElementById("kv-secret-error")).toBeNull();
  });

  it("includes kv-secret-error in aria-describedby when secret name validation fails", () => {
    render(
      <TeamsNotificationsIntegrationPageView
        model={buildModel({
          secretValidation: { outcome: "invalid-name", message: "Enter a secret name, not a URL." },
        })}
      />,
    );

    const secretInput = screen.getByLabelText(TEAMS_INTEGRATION_SECRET_NAME_LABEL);
    expect(secretInput).toHaveAttribute(
      "aria-describedby",
      "kv-secret-helper kv-secret-security kv-secret-error",
    );
    expect(document.getElementById("kv-secret-error")).toBeInTheDocument();
  });
});