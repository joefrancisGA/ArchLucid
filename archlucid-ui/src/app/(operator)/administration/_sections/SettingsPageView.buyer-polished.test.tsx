import { render, screen, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const navAuth = vi.hoisted(() => ({
  callerAuthorityRank: 1,
  isAuthorityLoading: false,
}));

const internalShell = vi.hoisted(() => ({
  enabled: false,
}));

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

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useOperatorNavAuthority: () => ({
    callerAuthorityRank: navAuth.callerAuthorityRank,
    isAuthorityLoading: navAuth.isAuthorityLoading,
    currentPrincipal: {
      provenance: "auth-me",
      name: "operator@test",
      roleClaimValues: [],
      primaryAppRole: null,
      maxAuthority: "ReadAuthority",
      authorityRank: navAuth.callerAuthorityRank,
      hasEnterpriseOperatorSurfaces: false,
      hasCommittedArchitectureReview: false,
      hasRecognizedArchLucidRole: true,
      permissionClaimValues: [],
    },
  }),
}));

vi.mock("@/lib/internal-operator-env", () => ({
  isArchLucidInternalOperatorShellEnv: () => internalShell.enabled,
}));

vi.mock("@/lib/finish-setup-deployment", () => ({
  isSelfHostedDeploymentEnv: () => false,
}));

vi.mock("@/lib/operator/operator-scope-storage", () => ({
  readOperatorScopeFromStorage: () => ({
    tenantId: "tenant-1",
    workspaceId: "workspace-1",
    projectId: "project-1",
    workspaceLabel: "Contoso",
    projectLabel: "Pilot",
  }),
  getEffectiveBrowserProxyScopeHeaders: () => ({}),
}));

vi.mock("next/link", () => ({
  default: ({ href, children }: { href: string; children: React.ReactNode }) => <a href={href}>{children}</a>,
}));

vi.mock("@/components/SupportBundleDownloadButton", () => ({
  SupportBundleDownloadButton: ({ showDiagnosticsLink }: { showDiagnosticsLink?: boolean }) => (
    <div data-testid="support-bundle-stub" data-diagnostics={showDiagnosticsLink ? "true" : "false"} />
  ),
}));

vi.mock("@/components/usability/PageContextualHelpButton", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/usability/PageContextualHelpButton")>();

  return {
    ...actual,
    PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
  };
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



const routerReplace = vi.hoisted(() => vi.fn());

vi.mock("next/navigation", () => ({
  usePathname: () => "/administration",
  useRouter: () => ({
    push: vi.fn(),
    replace: routerReplace,
    back: vi.fn(),
  }),
  useSearchParams: () => new URLSearchParams(),
}));

import { OPERATOR_NAV_LINK_LABELS } from "@/lib/i18n";
import { AUTHORITY_RANK } from "@/lib/nav-authority";
import { SETTINGS_HUB_CLAIM_DISCIPLINE, SETTINGS_HUB_FOLLOW_UPS_TITLE, SETTINGS_HUB_SOURCES } from "@/lib/settings-hub-evidence-copy";
import { filterOrientationSourcesForJobContext } from "@/lib/evidence-orientation/job-context-orientation-sources-filter";
import { filterWhereToGoNextFollowUpLinks } from "@/lib/evidence-orientation/where-to-go-next-follow-up-links";
import { formatHelpFollowUpLinkAccessibleName } from "@/lib/help/help-follow-up-link-label";

import { SettingsPageView } from "./SettingsPageView";
import {
  SETTINGS_MASTER_FIRST_VIEWPORT_ID,
  SETTINGS_MASTER_PRIMARY_CONTENT_ID,
  SETTINGS_MASTER_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  SETTINGS_MASTER_PAGE_DESCRIPTION_BUYER,
  SETTINGS_MASTER_PAGE_DESCRIPTION_OPERATOR,
  SETTINGS_MASTER_SKIP_LINK_LABEL,
  SETTINGS_MASTER_SKIP_TARGET_ID,
} from "./settings-master-page-copy";

describe("SettingsPageView buyer-polished shell (SET)", () => {
  beforeEach(() => {
    routerReplace.mockClear();
    navAuth.callerAuthorityRank = AUTHORITY_RANK.ReadAuthority;
    navAuth.isAuthorityLoading = false;
    internalShell.enabled = false;
  });

  it("renders skip link, header outside first viewport, catalog before orientation, and hides contextual help", () => {
    render(<SettingsPageView />);

    expect(screen.getByRole("link", { name: SETTINGS_MASTER_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${SETTINGS_MASTER_SKIP_TARGET_ID}`,
    );
    expect(screen.getByTestId("settings-master-primary-content")).toBeInTheDocument();
    expect(screen.getByText(SETTINGS_MASTER_PAGE_DESCRIPTION_BUYER)).toBeInTheDocument();
    expect(screen.queryByText(SETTINGS_MASTER_PAGE_DESCRIPTION_OPERATOR)).not.toBeInTheDocument();
    expect(screen.queryByTestId("page-contextual-help-button")).not.toBeInTheDocument();
    expect(screen.queryByTestId("settings-master-orientation-top")).toBeNull();
    expect(screen.getByTestId("settings-hub-sources")).toBeInTheDocument();
    expect(screen.getByTestId(SETTINGS_MASTER_HEADER_CLAIM_DISCIPLINE_TEST_ID)).toHaveTextContent(
      SETTINGS_HUB_CLAIM_DISCIPLINE,
    );
    expect(screen.queryByTestId("settings-hub-claim-discipline")).toBeNull();
    expect(screen.getByRole("heading", { level: 2, name: SETTINGS_HUB_FOLLOW_UPS_TITLE })).toBeInTheDocument();

    const primaryContent = screen.getByTestId("settings-master-primary-content");
    expect(primaryContent).toHaveAttribute("id", SETTINGS_MASTER_PRIMARY_CONTENT_ID);
    const overviewHeader = screen.getByTestId("settings-master-overview-header");
    const firstViewport = screen.getByTestId(SETTINGS_MASTER_FIRST_VIEWPORT_ID);
    const searchField = screen.getByPlaceholderText("Search settings…");
    const orientationBottom = screen.getByTestId("settings-master-orientation-bottom");
    const sourcesSection = screen.getByTestId("settings-hub-sources");

    expect(primaryContent).toContainElement(overviewHeader);
    expect(primaryContent).toContainElement(firstViewport);
    expect(primaryContent).toContainElement(orientationBottom);
    expect(firstViewport).toContainElement(searchField);
    expect(overviewHeader.compareDocumentPosition(firstViewport) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(orientationBottom).toContainElement(sourcesSection);

    const expectedSources = filterOrientationSourcesForJobContext(
      filterWhereToGoNextFollowUpLinks(SETTINGS_HUB_SOURCES),
      "/administration",
    );

    for (const source of expectedSources) {
      const accessibleName = formatHelpFollowUpLinkAccessibleName(source.href, source.label);
      expect(within(sourcesSection).getByRole("link", { name: accessibleName })).toHaveAttribute("href", source.href);
    }

    expect(firstViewport.compareDocumentPosition(orientationBottom) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(
      screen.getByRole("heading", { level: 1, name: OPERATOR_NAV_LINK_LABELS.settings }),
    ).toBeInTheDocument();
  });
});
