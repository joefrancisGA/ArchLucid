import { act, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { createElement, useSyncExternalStore, type ReactNode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { notifyExternalStoreListeners } from "@/testing/search-params-url-sync-harness";

const searchParamsHarness = vi.hoisted(() => {
  const listeners = new Set<() => void>();
  const state = { pathname: "/administration/auth-domains", query: "" };

  return {
    state,
    subscribe(listener: () => void): () => void {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyHref(href: string): void {
      const qIndex = href.indexOf("?");
      state.query = qIndex >= 0 ? href.slice(qIndex + 1) : "";

      notifyExternalStoreListeners(listeners);
    },
    reset(): void {
      state.pathname = "/administration/auth-domains";
      state.query = "";
    },
  };
});

vi.mock("next/navigation", () => ({
  usePathname: () => searchParamsHarness.state.pathname,
  useSearchParams: () => new URLSearchParams(searchParamsHarness.state.query),
  useRouter: () => ({
    back: vi.fn(),
    forward: vi.fn(),
    prefetch: vi.fn(),
    push: vi.fn(),
    refresh: vi.fn(),
    replace: (href: string) => {
      searchParamsHarness.applyHref(href);
    },
    bfcacheId: null,
  }),
  redirect: vi.fn(),
  permanentRedirect: vi.fn(),
  notFound: vi.fn(),
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: (): boolean => false,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

import { AuthDomainsPageClient } from "./AuthDomainsPageClient";
import { expectClaimDisciplineBand } from "@/lib/claim-discipline-test-helpers";
import {
  enableTenantAuthDomainEnforcement,
  fetchTenantAuthDomainEnforcementReadiness,
  fetchTenantAuthDomainRecoveryAdmins,
  fetchTenantAuthDomains,
  proposeTenantAuthDomain,
  removeTenantAuthDomainRecoveryAdmin,
  setTenantAuthDomainEnforcement,
} from "@/lib/admin-auth-domains-api";
import {
  AUTH_DOMAINS_ENABLE_ENFORCEMENT_CONFIRM_TITLE,
  AUTH_DOMAINS_RECOVERY_REMOVE_CONFIRM_TITLE,
  AUTH_DOMAINS_SET_ENFORCEMENT_CONFIRM_TITLE,
  AUTH_DOMAINS_SET_ENFORCEMENT_DOWNGRADE_CONFIRM_TITLE,
} from "@/lib/auth-domains-confirm-copy";
import { AUTHORITY_RANK } from "@/lib/nav-authority";
import {
  AUTH_DOMAINS_ADD_DOMAIN_READINESS,
  AUTH_DOMAINS_ADMIN_AUTHORITY_BLOCKED_LABEL,
  AUTH_DOMAINS_ADMIN_AUTHORITY_READY_LABEL,
  AUTH_DOMAINS_AUTHENTICATION_HELP_CTA,
  AUTH_DOMAINS_EMPTY_TITLE,
  AUTH_DOMAINS_MUTATION_ERROR_SUMMARY,
  AUTH_DOMAINS_PAGE_TITLE,
  AUTH_DOMAINS_ZERO_DOMAIN_POSTURE_DETAIL,
  AUTH_DOMAINS_ZERO_DOMAIN_POSTURE_LABEL,
  AUTH_DOMAINS_ADD_DOMAIN_PREREQUISITES_TITLE,
  authDomainsJourneyStepAriaLabel,
} from "@/lib/auth-domains-page-copy";
import { AUTH_DOMAINS_ZERO_DOMAIN_ENFORCEMENT_CALLOUT } from "@/lib/auth-domains-confirm-copy";
import {
  AUTH_DOMAINS_SETTINGS_CLAIM_DISCIPLINE,
  AUTH_DOMAINS_SETTINGS_SOURCES,
} from "@/lib/auth-domains-settings-evidence-copy";
import {
  AUTH_DOMAINS_SETTINGS_FIRST_VIEWPORT_TEST_ID,
  AUTH_DOMAINS_SETTINGS_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  AUTH_DOMAINS_PAGE_SUBTITLE_OPERATOR,
} from "@/lib/auth-domains-settings-page-copy";
import { filterWhereToGoNextFollowUpLinks } from "@/lib/evidence-orientation/where-to-go-next-follow-up-links";
import { formatHelpFollowUpLinkAccessibleName } from "@/lib/help/help-follow-up-link-label";
import { PAGE_HELP_SHORT_TRIGGER_TEXT } from "@/components/usability/PageContextualHelpButton";
import { inAppHelpHref } from "@/lib/product-documentation-registry";

vi.mock("@/lib/admin-auth-domains-api", () => ({
  fetchTenantAuthDomains: vi.fn(),
  fetchTenantAuthDomainRecoveryAdmins: vi.fn().mockResolvedValue([]),
  fetchTenantAuthDomainEnforcementReadiness: vi.fn(),
  proposeTenantAuthDomain: vi.fn(),
  startTenantAuthDomainVerification: vi.fn(),
  checkTenantAuthDomainVerification: vi.fn(),
  testTenantAuthDomainRouting: vi.fn(),
  markTenantAuthDomainRoutingTested: vi.fn(),
  setTenantAuthDomainEnforcement: vi.fn(),
  enableTenantAuthDomainEnforcement: vi.fn(),
  addTenantAuthDomainRecoveryAdmin: vi.fn(),
  removeTenantAuthDomainRecoveryAdmin: vi.fn(),
}));

// Hoisted so individual tests can lower the caller rank without re-mocking the provider module.
const authorityState = { callerAuthorityRank: AUTHORITY_RANK.AdminAuthority };

vi.mock("@/components/operator/OperatorNavAuthorityProvider", async (importOriginal) => {
  const actual =
    await importOriginal<typeof import("@/components/operator/OperatorNavAuthorityProvider")>();

  return {
    ...actual,
    useOperatorNavAuthority: () => ({
      ...actual.useOperatorNavAuthority(),
      callerAuthorityRank: authorityState.callerAuthorityRank,
    }),
  };
});

vi.mock("@/lib/operator/operator-scope-storage", () => ({
  readOperatorScopeFromStorage: () => ({
    tenantId: "tenant-1",
    workspaceId: "workspace-1",
    projectId: "project-1",
    workspaceLabel: "Claims Intake Demo",
    projectLabel: "Default project",
  }),
}));

const sampleDomain = {
  tenantId: "tenant-1",
  displayDomain: "example.com",
  normalizedDomain: "example.com",
  verificationStatus: "Verified",
  enforcementMode: "SsoOptional",
  requireEnterpriseSso: false,
  allowEmailOtpRecovery: true,
  createdUtc: "2026-07-01T00:00:00.000Z",
  routingTestPassedUtc: "2026-07-02T00:00:00.000Z",
  isEnforcementActive: false,
};

const recoveryDomain = {
  ...sampleDomain,
  enforcementMode: "SsoRequiredWithRecoveryException",
};

const recoveryAdmin = {
  tenantId: "tenant-1",
  normalizedDomain: "example.com",
  displayRecoveryAdminEmail: "breakglass@example.com",
  normalizedRecoveryAdminEmail: "breakglass@example.com",
  createdUtc: "2026-06-30T00:00:00.000Z",
  createdByActorId: "test-admin",
  authenticationVerifiedUtc: "2026-07-01T00:00:00.000Z",
};

const readyReadiness = {
  canEnableEnforcement: true,
  hasRecoveryRoute: true,
  blockEnforcement: false,
  checklist: [],
};

function SearchParamsRerenderHost({ children }: { readonly children: ReactNode }): React.JSX.Element {
  useSyncExternalStore(
    searchParamsHarness.subscribe,
    () => searchParamsHarness.state.query,
    () => "",
  );

  return createElement("div", null, children);
}

function renderAuthDomainsPage(): ReturnType<typeof render> {
  return render(
    createElement(SearchParamsRerenderHost, null, createElement(AuthDomainsPageClient)),
  );
}

describe("AuthDomainsPageClient", () => {
  beforeEach(() => {
    authorityState.callerAuthorityRank = AUTHORITY_RANK.AdminAuthority;
    searchParamsHarness.reset();
  });

  afterEach(() => {
    vi.clearAllMocks();
  });

  it("renders shared page chrome, tenant scope, and journey strip", async () => {
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([]);

    renderAuthDomainsPage();

    expect(screen.queryByTestId("auth-domains-page-breadcrumb")).toBeNull();
    expect(screen.getByTestId("auth-domains-page-title")).toHaveTextContent(AUTH_DOMAINS_PAGE_TITLE);
    expect(screen.queryByRole("heading", { level: 1 })).not.toBeInTheDocument();
    expect(screen.getByTestId("page-contextual-help-button")).toHaveTextContent(PAGE_HELP_SHORT_TRIGGER_TEXT);
    expect(screen.getByTestId("auth-domains-tenant-scope")).toHaveTextContent("Claims Intake Demo");
    expect(screen.getByTestId("auth-domains-admin-authority-tag")).toHaveTextContent(
      AUTH_DOMAINS_ADMIN_AUTHORITY_READY_LABEL,
    );
    expect(await screen.findByTestId("auth-domains-sign-in-posture-tag")).toHaveTextContent(
      AUTH_DOMAINS_ZERO_DOMAIN_POSTURE_LABEL,
    );
    expect(screen.getByTestId("auth-domains-sign-in-posture")).toHaveTextContent(AUTH_DOMAINS_ZERO_DOMAIN_POSTURE_DETAIL);
    expect(screen.getByTestId("auth-domains-zero-domain-enforcement-callout")).toHaveTextContent(
      AUTH_DOMAINS_ZERO_DOMAIN_ENFORCEMENT_CALLOUT,
    );
    expect(screen.getByTestId("auth-domains-add-prerequisites")).toHaveTextContent(
      AUTH_DOMAINS_ADD_DOMAIN_PREREQUISITES_TITLE,
    );
    expect(screen.getByRole("button", { name: authDomainsJourneyStepAriaLabel(0, "Add domain") })).toBeInTheDocument();
    expect(screen.getByTestId("auth-domains-journey-step-add")).toHaveAttribute("aria-current", "step");
    expect(screen.getByTestId("auth-domains-add-readiness")).toHaveTextContent(AUTH_DOMAINS_ADD_DOMAIN_READINESS);
    expect(screen.getByTestId("auth-domains-empty-state")).toHaveTextContent(AUTH_DOMAINS_EMPTY_TITLE);
    expect(screen.queryByTestId("auth-domains-continue-last-viewed-row")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Add your first domain" })).not.toBeInTheDocument();
    expect(screen.getAllByRole("button", { name: "Add domain" })).toHaveLength(1);
    expect(screen.getByRole("link", { name: AUTH_DOMAINS_AUTHENTICATION_HELP_CTA })).toHaveAttribute(
      "href",
      inAppHelpHref("authentication-sign-in"),
    );
    expect(screen.getByText(AUTH_DOMAINS_PAGE_SUBTITLE_OPERATOR)).toBeInTheDocument();
    expect(screen.getByTestId(AUTH_DOMAINS_SETTINGS_HEADER_CLAIM_DISCIPLINE_TEST_ID)).toHaveTextContent(
      AUTH_DOMAINS_SETTINGS_CLAIM_DISCIPLINE,
    );
    expectClaimDisciplineBand(screen, "auth-domains-settings", "auth-domains-settings-claim-discipline");

    const firstViewport = await screen.findByTestId(AUTH_DOMAINS_SETTINGS_FIRST_VIEWPORT_TEST_ID);
    const orientationBottom = screen.getByTestId("auth-domains-orientation-bottom");
    expect(firstViewport).toContainElement(screen.getByTestId("auth-domains-journey-strip"));
    expect(
      firstViewport.compareDocumentPosition(orientationBottom) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();

    const sources = screen.getByTestId("auth-domains-settings-sources");
    for (const source of filterWhereToGoNextFollowUpLinks(AUTH_DOMAINS_SETTINGS_SOURCES)) {
      const accessibleName = formatHelpFollowUpLinkAccessibleName(source.href, source.label);
      expect(within(sources).getByRole("link", { name: accessibleName })).toHaveAttribute("href", source.href);
    }
    expect(within(sources).queryByRole("link", { name: "Open SSO and identity" })).not.toBeInTheDocument();
    expect(screen.getByTestId("auth-domains-identity-providers-vocabulary-peer-link")).toHaveAttribute(
      "href",
      "/administration/identity-providers",
    );
  });

  it("does not show sign-in posture until domains finish loading", async () => {
    let resolveDomains: ((domains: typeof sampleDomain[]) => void) | undefined;
    const domainsPromise = new Promise<typeof sampleDomain[]>((resolve) => {
      resolveDomains = resolve;
    });
    vi.mocked(fetchTenantAuthDomains).mockReturnValue(domainsPromise);

    renderAuthDomainsPage();

    expect(screen.queryByTestId("auth-domains-sign-in-posture")).not.toBeInTheDocument();
    expect(screen.queryByTestId("auth-domains-zero-domain-enforcement-callout")).not.toBeInTheDocument();

    resolveDomains?.([sampleDomain]);

    await waitFor(() => {
      expect(screen.getByTestId("auth-domains-sign-in-posture")).toBeInTheDocument();
    });
    expect(screen.queryByTestId("auth-domains-zero-domain-enforcement-callout")).not.toBeInTheDocument();
  });

  it("humanizes verification and enforcement enums in the domain list", async () => {
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain]);

    renderAuthDomainsPage();

    const statusRow = await screen.findByTestId("auth-domain-status-example.com");

    expect(statusRow).toHaveTextContent("Verified");
    expect(statusRow).toHaveTextContent("SSO optional");
    expect(statusRow).not.toHaveTextContent("SsoOptional");
    expect(statusRow.querySelector("[data-verification-status='Verified']")).not.toBeNull();
    expect(statusRow.querySelector("[data-enforcement-mode='SsoOptional']")).not.toBeNull();
    expect(screen.getByTestId("auth-domains-continue-last-viewed-row")).toHaveTextContent("example.com");
    expect(screen.getByTestId("auth-domain-row-example.com")).toHaveAttribute("data-auth-domain", "example.com");
  });

  it("keeps checklist and recovery rows tied to the selected domain", async () => {
    const second = { ...sampleDomain, displayDomain: "second.example", normalizedDomain: "second.example" };
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain, second]);
    const firstReadiness = Promise.withResolvers<Awaited<ReturnType<typeof fetchTenantAuthDomainEnforcementReadiness>>>();
    const firstRecovery = Promise.withResolvers<(typeof recoveryAdmin)[]>();
    const oldItem = { key: "old", label: "First domain checklist", complete: true, required: true };
    const currentItem = { key: "current", label: "Second domain checklist", complete: false, required: true };
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockImplementation(async (domain) =>
      domain === sampleDomain.normalizedDomain
        ? firstReadiness.promise
        : { ...readyReadiness, checklist: [currentItem] },
    );
    vi.mocked(fetchTenantAuthDomainRecoveryAdmins).mockImplementation(async (domain) =>
      domain === sampleDomain.normalizedDomain ? firstRecovery.promise : [],
    );
    renderAuthDomainsPage();

    fireEvent.click(await screen.findByTestId("auth-domain-row-example.com"));
    await waitFor(() => expect(fetchTenantAuthDomainRecoveryAdmins).toHaveBeenCalledWith("example.com"));
    fireEvent.click(screen.getByTestId("auth-domain-row-second.example"));
    expect(await screen.findByText("Second domain checklist")).toBeInTheDocument();

    await act(async () => {
      firstReadiness.resolve({ ...readyReadiness, checklist: [oldItem] });
      firstRecovery.resolve([recoveryAdmin]);
    });

    expect(screen.getByText("Second domain checklist")).toBeInTheDocument();
    expect(screen.queryByText("First domain checklist")).not.toBeInTheDocument();
    expect(screen.queryByText(/breakglass@example.com/)).not.toBeInTheDocument();
  });

  it("does not call window.confirm for enable enforcement", async () => {
    const confirmSpy = vi.spyOn(window, "confirm");
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain]);
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockResolvedValue(readyReadiness);
    vi.mocked(enableTenantAuthDomainEnforcement).mockResolvedValue(undefined);

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domain-row-example.com")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("auth-domain-row-example.com"));
    fireEvent.click(screen.getByTestId("auth-domains-session-ack"));
    fireEvent.click(screen.getByTestId("auth-domains-enable-enforcement"));

    expect(
      await screen.findByRole("heading", { name: AUTH_DOMAINS_ENABLE_ENFORCEMENT_CONFIRM_TITLE }),
    ).toBeInTheDocument();
    expect(screen.getByTestId("auth-domains-tenant-scope")).toHaveTextContent("Claims Intake Demo");
    expect(confirmSpy).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Enable enforcement" }));

    await waitFor(() => {
      expect(enableTenantAuthDomainEnforcement).toHaveBeenCalledWith("example.com", true);
    });
    expect(confirmSpy).not.toHaveBeenCalled();
  });

  it("disables enable enforcement while enable is in flight", async () => {
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain]);
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockResolvedValue(readyReadiness);

    let resolveEnable: (() => void) | undefined;
    const enablePromise = new Promise<void>((resolve) => {
      resolveEnable = resolve;
    });
    vi.mocked(enableTenantAuthDomainEnforcement).mockReturnValue(enablePromise);

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domain-row-example.com")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("auth-domain-row-example.com"));
    fireEvent.click(screen.getByTestId("auth-domains-session-ack"));
    fireEvent.click(screen.getByTestId("auth-domains-enable-enforcement"));
    fireEvent.click(screen.getByRole("button", { name: "Enable enforcement" }));

    await waitFor(() => {
      expect(screen.getByTestId("auth-domains-enable-enforcement")).toBeDisabled();
    });

    expect(enableTenantAuthDomainEnforcement).toHaveBeenCalledTimes(1);

    fireEvent.click(screen.getByTestId("auth-domains-enable-enforcement"));
    expect(enableTenantAuthDomainEnforcement).toHaveBeenCalledTimes(1);

    resolveEnable?.();
    await waitFor(() => {
      expect(enableTenantAuthDomainEnforcement).toHaveBeenCalledTimes(1);
    });
  });

  it("shows in-page confirm before forced recovery-admin removal", async () => {
    const confirmSpy = vi.spyOn(window, "confirm");
    const warningMessage = "Confirm removal of this recovery administrator.";

    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([recoveryDomain]);
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockResolvedValue(readyReadiness);
    vi.mocked(fetchTenantAuthDomainRecoveryAdmins).mockResolvedValue([recoveryAdmin]);
    vi.mocked(removeTenantAuthDomainRecoveryAdmin)
      .mockResolvedValueOnce({
        removed: false,
        warningMessage,
      })
      .mockResolvedValueOnce({
        removed: true,
        warningMessage: null,
      });

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domain-row-example.com")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("auth-domain-row-example.com"));

    const removeButton = await screen.findByTestId("auth-domains-remove-recovery-breakglass@example.com");
    fireEvent.click(removeButton);

    expect(
      await screen.findByRole("heading", { name: AUTH_DOMAINS_RECOVERY_REMOVE_CONFIRM_TITLE }),
    ).toBeInTheDocument();
    await waitFor(() => {
      expect(screen.getByText(warningMessage)).toBeInTheDocument();
    });
    expect(confirmSpy).not.toHaveBeenCalled();
    expect(removeTenantAuthDomainRecoveryAdmin).toHaveBeenCalledWith("example.com", "breakglass@example.com", false);

    fireEvent.click(screen.getByRole("button", { name: "Remove breakglass@example.com" }));

    await waitFor(() => {
      expect(removeTenantAuthDomainRecoveryAdmin).toHaveBeenCalledWith("example.com", "breakglass@example.com", true);
    });
    expect(confirmSpy).not.toHaveBeenCalled();
  });

  it("requires confirmation before setting Require SSO enforcement mode", async () => {
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain]);
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockResolvedValue(readyReadiness);
    vi.mocked(setTenantAuthDomainEnforcement).mockResolvedValue({} as never);

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domain-row-example.com")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("auth-domain-row-example.com"));
    fireEvent.click(screen.getByTestId("auth-domains-enforcement-required"));

    expect(
      await screen.findByRole("heading", { name: AUTH_DOMAINS_SET_ENFORCEMENT_CONFIRM_TITLE }),
    ).toBeInTheDocument();
    expect(setTenantAuthDomainEnforcement).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Set SSO required" }));

    await waitFor(() => {
      expect(setTenantAuthDomainEnforcement).toHaveBeenCalledWith(
        "example.com",
        "SsoRequiredForVerifiedDomain",
        false,
      );
    });
    expect(screen.getByText(/Enforcement mode for example.com set to SSO required/i)).toBeInTheDocument();
  });

  it("requires confirmation before downgrading to SSO optional", async () => {
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain]);
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockResolvedValue(readyReadiness);
    vi.mocked(setTenantAuthDomainEnforcement).mockResolvedValue({} as never);

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domain-row-example.com")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("auth-domain-row-example.com"));
    fireEvent.click(screen.getByTestId("auth-domains-enforcement-optional"));

    expect(
      await screen.findByRole("heading", { name: AUTH_DOMAINS_SET_ENFORCEMENT_DOWNGRADE_CONFIRM_TITLE }),
    ).toBeInTheDocument();
    expect(screen.getByText(/sign in without SSO/i)).toBeInTheDocument();
    expect(setTenantAuthDomainEnforcement).not.toHaveBeenCalled();

    fireEvent.click(screen.getByRole("button", { name: "Allow SSO optional" }));

    await waitFor(() => {
      expect(setTenantAuthDomainEnforcement).toHaveBeenCalledWith("example.com", "SsoOptional", false);
    });
    expect(screen.getByText(/Enforcement mode for example.com set to SSO optional/i)).toBeInTheDocument();
  });

  it("renders mutation recovery contract instead of raw API errors", async () => {
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain]);
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockResolvedValue(readyReadiness);
    vi.mocked(setTenantAuthDomainEnforcement).mockRejectedValue(new Error("Internal server error detail"));

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domain-row-example.com")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("auth-domain-row-example.com"));
    fireEvent.click(screen.getByTestId("auth-domains-enforcement-required"));
    fireEvent.click(screen.getByRole("button", { name: "Set SSO required" }));

    await waitFor(() => {
      expect(screen.getByTestId("auth-domains-inline-error")).toHaveTextContent(AUTH_DOMAINS_MUTATION_ERROR_SUMMARY);
    });
    expect(screen.getByTestId("auth-domains-inline-error")).not.toHaveTextContent("Internal server error detail");
    expect(screen.getByTestId("operator-error-recovery-what-failed")).toBeInTheDocument();
    expect(screen.getByTestId("operator-error-recovery-intact")).toBeInTheDocument();
    expect(screen.getByTestId("operator-error-recovery-next-step")).toBeInTheDocument();
  });

  it("disables mutating controls and names the missing authority below admin rank", async () => {
    authorityState.callerAuthorityRank = AUTHORITY_RANK.ExecuteAuthority;
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain]);
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockResolvedValue(readyReadiness);

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domain-row-example.com")).toBeInTheDocument();
    });

    expect(screen.getByTestId("auth-domains-admin-authority-tag")).toHaveTextContent(
      AUTH_DOMAINS_ADMIN_AUTHORITY_BLOCKED_LABEL,
    );
    expect(screen.getByTestId("auth-domains-admin-authority-disabled-hint")).toHaveTextContent(
      AUTH_DOMAINS_ADMIN_AUTHORITY_READY_LABEL,
    );

    fireEvent.click(screen.getByTestId("auth-domain-row-example.com"));

    expect(screen.getByTestId("auth-domains-start-verification")).toBeDisabled();
    expect(screen.getByTestId("auth-domains-preview-routing")).toBeDisabled();
    expect(screen.getByTestId("auth-domains-enforcement-required")).toBeDisabled();
    expect(screen.getByTestId("auth-domains-enable-enforcement")).toBeDisabled();

    fireEvent.click(screen.getByTestId("auth-domains-enforcement-required"));

    expect(setTenantAuthDomainEnforcement).not.toHaveBeenCalled();
    expect(screen.queryByTestId("auth-domains-inline-error")).not.toBeInTheDocument();
  });

  it("keeps mutating controls available at admin rank", async () => {
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([sampleDomain]);
    vi.mocked(fetchTenantAuthDomainEnforcementReadiness).mockResolvedValue(readyReadiness);

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domain-row-example.com")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByTestId("auth-domain-row-example.com"));

    expect(screen.queryByTestId("auth-domains-admin-authority-disabled-hint")).not.toBeInTheDocument();
    expect(screen.getByTestId("auth-domains-start-verification")).not.toBeDisabled();
    expect(screen.getByTestId("auth-domains-enforcement-required")).not.toBeDisabled();
  });

  it("disables add domain while propose is in flight", async () => {
    vi.mocked(fetchTenantAuthDomains).mockResolvedValue([]);

    let resolvePropose: (() => void) | undefined;
    const proposePromise = new Promise<{ domain: typeof sampleDomain; dnsVerificationInstruction: string }>(
      (resolve) => {
        resolvePropose = () =>
          resolve({
            domain: sampleDomain,
            dnsVerificationInstruction: "Add TXT record",
          });
      },
    );
    vi.mocked(proposeTenantAuthDomain).mockReturnValue(proposePromise);

    renderAuthDomainsPage();

    await waitFor(() => {
      expect(screen.getByTestId("auth-domains-new-domain")).toBeInTheDocument();
    });

    fireEvent.change(screen.getByTestId("auth-domains-new-domain"), { target: { value: "example.com" } });
    fireEvent.click(screen.getByTestId("auth-domains-add"));

    await waitFor(() => {
      expect(screen.getByTestId("auth-domains-add")).toBeDisabled();
    });

    expect(proposeTenantAuthDomain).toHaveBeenCalledTimes(1);

    fireEvent.click(screen.getByTestId("auth-domains-add"));
    expect(proposeTenantAuthDomain).toHaveBeenCalledTimes(1);

    resolvePropose?.();
    await waitFor(() => {
      expect(proposeTenantAuthDomain).toHaveBeenCalledTimes(1);
    });
  });
});
