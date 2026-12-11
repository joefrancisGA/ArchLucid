import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal, {
    usePathname: () => "/administration/identity-providers/diagnostics",
  });
});

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: (): boolean => true,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/lib/internal-operator-env", () => ({
  isArchLucidInternalOperatorShellEnv: () => false,
}));

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PAGE_HELP_SHORT_TRIGGER_TEXT: "Help",
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
}));

import { IdentityProvidersDiagnosticsPageView } from "./IdentityProvidersDiagnosticsPageView";
import type { UseIdentityProvidersSettingsPageModel } from "./use-identity-providers-settings-page";
import {
  BUYER_IDENTITY_PROVIDERS_DIAGNOSTICS_PAGE_SUBTITLE,
  IDENTITY_PROVIDERS_DIAGNOSTICS_PAGE_SUBTITLE,
} from "@/lib/identity-providers-settings-copy";
import {
  DIAGNOSTICS_SETTINGS_FIRST_VIEWPORT_TEST_ID,
  DIAGNOSTICS_SETTINGS_PRIMARY_CONTENT_ID,
  DIAGNOSTICS_SETTINGS_SKIP_LINK_LABEL,
  DIAGNOSTICS_SETTINGS_SKIP_TARGET_ID,
} from "./diagnostics-settings-page-copy";

function buildModel(
  overrides: Partial<UseIdentityProvidersSettingsPageModel> = {},
): UseIdentityProvidersSettingsPageModel {
  return {
    identityProviderDiagnostics: null,
    identityProviderDiagnosticsNote: null,
    identityProviderDiagnosticsLoaded: true,
    authConfigurationDiagnostics: {
      authMode: "JwtBearer",
      audienceConfigured: true,
      issuerOrAuthorityConfigured: true,
      openIdDiscoverySucceeded: true,
      saml2Enabled: false,
      spEntityIdConfigured: null,
      samlRoleClaimSourcesConfigured: null,
      tenantClaimMappingConfigured: true,
      tenantIdentityProviderProtocol: null,
      jwksConfigured: null,
      scimProvisioningConfigured: null,
      scimBearerTokenActive: null,
      roleClaimNameConfigured: true,
      misconfigurationHints: [],
    },
    authConfigurationDiagnosticsNote: null,
    authConfigurationDiagnosticsLoaded: true,
    oidcDiagnostics: {
      authMode: "JwtBearer",
      configuredAuthority: "https://login.example.com/",
      configuredAudience: "api://demo",
      discoveryAttempted: true,
      discoverySucceeded: true,
      openIdConfigurationUrl: "https://login.example.com/.well-known/openid-configuration",
    },
    oidcDiagnosticsNote: null,
    oidcDiagnosticsLoaded: true,
    samlOperationalHealth: { saml2Enabled: false },
    samlOperationalHealthNote: null,
    samlOperationalHealthLoaded: true,
    dataLoaded: true,
    refreshing: false,
    lastRefreshedAt: new Date("2026-07-09T12:00:00.000Z"),
    diagnosticsDataUnavailable: false,
    overviewStatusFailure: null,
    refresh: vi.fn(async () => undefined),
    accessDenied: false,
    overview: {
      authenticationModeLabel: "OIDC / JWT",
      usesLocalDevelopmentSignIn: false,
      ssoStatus: "Enabled",
      samlStatus: "Not configured",
      oidcStatus: "Healthy",
      roleMappingStatus: "Configured",
      validationStatusLabel: "Today",
      tileCaptions: {},
      recommendedNextStep: "Validate role mapping",
      recommendedNextHref: "/administration/identity-providers/role-mapping",
      headerStatusAvailable: true,
    },
    ...overrides,
  };
}

describe("IdentityProvidersDiagnosticsPageView buyer-polished shell (SEI)", () => {
  it("renders skip link, orientation strip, and buyer subtitle", () => {
    render(<IdentityProvidersDiagnosticsPageView model={buildModel()} />);

    expect(screen.getByRole("link", { name: DIAGNOSTICS_SETTINGS_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${DIAGNOSTICS_SETTINGS_SKIP_TARGET_ID}`,
    );
    expect(screen.getByTestId(DIAGNOSTICS_SETTINGS_FIRST_VIEWPORT_TEST_ID)).toHaveAttribute(
      "id",
      DIAGNOSTICS_SETTINGS_SKIP_TARGET_ID,
    );
    expect(screen.getByTestId("identity-providers-settings-primary-content")).toHaveAttribute(
      "id",
      DIAGNOSTICS_SETTINGS_PRIMARY_CONTENT_ID,
    );
    expect(screen.queryByTestId("identity-providers-diagnostics-breadcrumb")).not.toBeInTheDocument();
    expect(screen.getByTestId("identity-providers-diagnostics-orientation-top")).toBeInTheDocument();
    expect(screen.getByTestId("identity-providers-diagnostics-settings-sources")).toBeInTheDocument();
    expect(screen.getByText(BUYER_IDENTITY_PROVIDERS_DIAGNOSTICS_PAGE_SUBTITLE)).toBeInTheDocument();
    expect(screen.queryByText(IDENTITY_PROVIDERS_DIAGNOSTICS_PAGE_SUBTITLE)).not.toBeInTheDocument();
    expect(screen.queryByTestId("page-contextual-help-button")).not.toBeInTheDocument();

    const primaryContent = screen.getByTestId("identity-providers-settings-primary-content");
    expect(primaryContent).toBeVisible();
    const orderedLandmarks = [
      "identity-providers-diagnostics-orientation-top",
      "identity-providers-diagnostics-primary-lead",
    ]
      .map((testId) => primaryContent.querySelector(`[data-testid="${testId}"]`))
      .filter((node): node is HTMLElement => node !== null)
      .map((node) => node.getAttribute("data-testid"));

    expect(orderedLandmarks).toEqual([
      "identity-providers-diagnostics-orientation-top",
      "identity-providers-diagnostics-primary-lead",
    ]);
  });
});

vi.mock("@/components/WorkspaceModeProvider", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/WorkspaceModeProvider")>();
  const guidedWorkspace = {
    mode: "guided" as const,
    mounted: true,
    accountSyncState: "synced" as const,
    isWorkingMode: false,
    setAndPersist: vi.fn(),
  };

  return {
    ...actual,
    useWorkspaceMode: () => guidedWorkspace,
    useWorkspaceModeOrDefault: () => guidedWorkspace,
  };
});


