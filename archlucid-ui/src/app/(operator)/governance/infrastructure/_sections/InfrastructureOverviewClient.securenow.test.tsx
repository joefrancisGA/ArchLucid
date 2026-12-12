import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, within } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

const shell = vi.hoisted(() => ({ buyerPolished: false }));

vi.mock("next/navigation", () => ({
  usePathname: () => "/",
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "security" }),
}));

vi.mock("@/hooks/use-operator-scope-query-key", () => {
  // Match the real hook's stable identity across renders of the same scope.
  const scope = { tenantId: "tenant-1", workspaceId: "ws-1", projectId: "prj-1" };
  return { useOperatorScopeQueryKey: () => scope };
});

vi.mock("@/lib/infra-evidence/infra-evidence-drift-api", () => ({
  fetchInfraEvidenceSnapshots: vi.fn(async () => ({
    items: [],
    totalCount: 0,
    page: 1,
    pageSize: 20,
    hasMore: false,
  })),
}));

vi.mock("@/lib/infra-evidence/infra-evidence-remediation-api", () => ({
  fetchRemediationInstances: vi.fn(async () => []),
  fetchRemediationFactorySummary: vi.fn(async () => ({
    factoryMetrics: { criticalExposureCount: 0 },
    openInstancesByStatus: { ChangeImplemented: 0, VerificationFailed: 0 },
  })),
}));

vi.mock("@/hooks/use-assigned-to-me-findings-count-query", () => ({
  useAssignedToMeFindingsCountQuery: () => ({
    isPending: false,
    isError: false,
    data: 0,
  }),
}));

vi.mock("@/lib/security-evidence-path-api", () => ({
  fetchSecurityEvidencePathAttackPathReport: vi.fn(async () => null),
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: (): boolean => shell.buyerPolished,
  useProductionDeskChrome: (): boolean => true,
}));

vi.mock("@/components/usability/PageContextualHelpButton", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/usability/PageContextualHelpButton")>();

  return {
    ...actual,
    PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
  };
});

vi.mock("@/components/product-line/SecureNowHomeWorkspaceStatus", () => ({
  SecureNowHomeWorkspaceStatus: () => <section data-testid="securenow-home-workspace-status" />,
}));

import {
  SECURENOW_FINDINGS_PATH,
  SECURENOW_POLICY_PACKS_PATH,
} from "@/lib/governance/governance-route-paths";
import { SECURENOW_EDITION_ENV_NAME } from "@/lib/product-line/resolve-securenow-edition-id";
import { INFRASTRUCTURE_WORKBENCH_ROWS } from "@/lib/governance/governance-infrastructure-copy";
import { OPERATOR_NAV_LINK_LABELS } from "@/lib/i18n";
import { SECURENOW_COMPLIANCE_HOME_SECTION_HEADING } from "@/lib/product-line/securenow-compliance-home-copy";
import {
  SECURENOW_INFRASTRUCTURE_HOME_ROWS,
  SECURENOW_INFRASTRUCTURE_HOME_SECTION_HEADING,
} from "@/lib/product-line/securenow-infrastructure-home-copy";
import {
  SECURENOW_SPONSOR_HOME_ROWS,
  SECURENOW_SPONSOR_HOME_SECTION_HEADING,
} from "@/lib/product-line/securenow-sponsor-home-copy";
import {
  SECURENOW_FIRST_HOUR_HOME_ROWS,
  SECURENOW_FIRST_HOUR_OPERATOR_PATH,
} from "@/lib/product-line/securenow-first-hour-home-copy";
import { SECURENOW_SELF_SERVICE_OPERATOR_PATH } from "@/lib/product-line/securenow-self-service-home-copy";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import { InfrastructureOverviewClient } from "./InfrastructureOverviewClient";

function renderSecureNowOverview(secureNowHome = true, withExecutionMode = false): void {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });
  if (withExecutionMode) {
    queryClient.setQueryData(operatorQueryKeys.healthReadySummary, {
      httpOk: true,
      summary: { status: "Healthy", agentExecutionMode: "Real", entries: [] },
    });
  }

  render(
    <QueryClientProvider client={queryClient}>
      <InfrastructureOverviewClient secureNowHome={secureNowHome} />
    </QueryClientProvider>,
  );
}

describe("InfrastructureOverviewClient SecureNow grouped home sections", () => {
  afterEach(() => {
    shell.buyerPolished = false;
    vi.unstubAllEnvs();
  });

  it.each([{ surface: "Home", home: true }, { surface: "the hub", home: false }])(
    "keeps exactly one visible execution-mode panel and one readiness panel on $surface",
    ({ home }) => {
      shell.buyerPolished = true;
      renderSecureNowOverview(home, true);

      expect(screen.getAllByTestId("infrastructure-overview-cutting-edge-substrate")).toHaveLength(1);
      expect(screen.getAllByRole("region", { name: "SecureNow cutting-edge AI substrate" })).toHaveLength(1);
      expect(screen.getAllByRole("region", { name: "SecureNow agent readiness substrate" })).toHaveLength(1);
      const startHere = screen.queryByTestId("governance-infrastructure-start-here-panel");
      if (home) {
        expect(startHere).not.toBeInTheDocument();
        const groupedSections = screen.getByTestId("securenow-grouped-home-sections");

        expect(groupedSections.firstElementChild).toBe(screen.getByTestId("securenow-home-workspace-status"));
        expect(groupedSections.children[1]).toHaveAttribute("data-testid", "securenow-home-work-summary");
        expect(screen.getByTestId("securenow-home-guides-disclosure")).not.toContainElement(
          screen.getByTestId("infrastructure-overview-cutting-edge-substrate"),
        );
      } else {
        expect(startHere).toBeInTheDocument();
        expect(screen.getByTestId("governance-infrastructure-start-here-link")).toHaveAttribute(
          "href", "/governance/infrastructure/resources",
        );
      }
    },
  );

  it("renders Home sections in SecureNow sidebar order", () => {
    renderSecureNowOverview();

    expect(screen.getByTestId("governance-infrastructure-overview-page-title")).toHaveTextContent(
      OPERATOR_NAV_LINK_LABELS.home,
    );

    const groupedSections = screen.getByTestId("securenow-grouped-home-sections");
    const sectionTestIds = Array.from(groupedSections.children).map(
      (element) => (element as HTMLElement).dataset.testid,
    );

    expect(sectionTestIds).toEqual([
      "securenow-home-workspace-status",
      "securenow-azure-compatibility-day2-checklist",
      "securenow-home-ai-status",
      "securenow-findings-home-section",
      "securenow-infrastructure-home-section",
      "securenow-remediation-home-section",
      "securenow-compliance-home-section",
      "securenow-data-sources-home-section",
      "securenow-home-guides-disclosure",
    ]);

    const guides = screen.getByTestId("securenow-home-guides-disclosure");

    expect(guides).not.toHaveAttribute("open");
    // First-hour Home wraps its destination section. Read the closed disclosure from the DOM
    // so the order contract does not depend on whether the closed details content is visible.
    const guideTestIds = Array.from(guides.querySelectorAll<HTMLElement>(":scope > div > *")).map((element) => {
      const directTestId = element.dataset.testid;

      return (
        directTestId ??
        element.querySelector<HTMLElement>('[data-testid="securenow-first-hour-home-section"]')?.dataset.testid
      );
    });

    expect(guideTestIds).toEqual([
      "securenow-beta-sku-contents-section",
      "securenow-accelerator-home-wave-b-host",
      "securenow-pilot-spine-home-section",
      "securenow-readout-pack-home-section",
      "securenow-first-hour-home-section",
      "securenow-self-service-home-section",
      "securenow-scenario-home-section",
      "securenow-reviewer-home-marketability-buyer-path",
      "securenow-reviewer-home-section",
      "securenow-sponsor-home-section",
      "securenow-home-return-guide",
    ]);
    fireEvent.click(within(guides).getByText("Pilot & evidence", { selector: "summary" }));
    expect(guides).toHaveAttribute("open");
    expect(
      within(screen.getByTestId("securenow-accelerator-home-wave-b-host"))
        .getByTestId("securenow-accelerator-home-section"),
    ).toBeInTheDocument();
    expect(screen.getByTestId("securenow-compliance-home-section")).toBeInTheDocument();
    expect(screen.getByTestId("securenow-infrastructure-home-section")).toBeInTheDocument();
    expect(screen.getByTestId("securenow-findings-home-section")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Findings" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Remediation" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: "Data sources" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: SECURENOW_COMPLIANCE_HOME_SECTION_HEADING })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: SECURENOW_INFRASTRUCTURE_HOME_SECTION_HEADING })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: SECURENOW_SPONSOR_HOME_SECTION_HEADING })).toBeInTheDocument();
    expect(screen.getByTestId(`securenow-compliance-home-link-${SECURENOW_POLICY_PACKS_PATH}`)).toHaveAttribute(
      "href",
      SECURENOW_POLICY_PACKS_PATH,
    );
    expect(
      screen.getByTestId("securenow-compliance-home-link-/administration/securenow-compliance-notes"),
    ).toHaveAttribute("href", "/administration/securenow-compliance-notes");
    expect(screen.getByTestId("securenow-infrastructure-home-link-/infrastructure/resources")).toHaveAttribute(
      "href",
      "/infrastructure/resources",
    );
    expect(screen.getByTestId(`securenow-findings-home-link-${SECURENOW_FINDINGS_PATH}`)).toHaveAttribute(
      "href",
      SECURENOW_FINDINGS_PATH,
    );
    expect(screen.queryByTestId("securenow-findings-home-link-/security/assigned-to-me")).not.toBeInTheDocument();
    expect(screen.getByTestId("securenow-data-sources-home-link-/integrations/cloud-connections")).toBeInTheDocument();
    expect(
      screen.getByTestId(`securenow-sponsor-home-link-${SECURENOW_SPONSOR_HOME_ROWS[0]?.href}`),
    ).toHaveAttribute("href", SECURENOW_SPONSOR_HOME_ROWS[0]?.href);
    expect(within(guides).getByRole("link", { name: "When to come back (operator guide)" })).toHaveAttribute(
      "href", "/administration/securenow-return-reasons",
    );
    expect(
      screen.getByTestId(`securenow-first-hour-home-link-${SECURENOW_FIRST_HOUR_OPERATOR_PATH}`),
    ).toHaveAttribute("href", SECURENOW_FIRST_HOUR_OPERATOR_PATH);
    expect(
      screen.getByTestId(`securenow-first-hour-home-link-${SECURENOW_FIRST_HOUR_HOME_ROWS[0]?.href}`),
    ).toHaveAttribute("href", SECURENOW_FIRST_HOUR_HOME_ROWS[0]?.href);
    expect(
      screen.getByTestId(`securenow-first-hour-home-link-${SECURENOW_FIRST_HOUR_HOME_ROWS[1]?.href}`),
    ).toHaveAttribute("href", SECURENOW_FIRST_HOUR_HOME_ROWS[1]?.href);
    expect(
      within(screen.getByTestId("securenow-first-hour-home-section")).getByRole("link", { name: "First useful answer" }),
    ).toHaveAttribute("href", "/administration/securenow-first-hour#first-useful-answer");
    expect(
      screen.getByTestId(`securenow-self-service-home-link-${SECURENOW_SELF_SERVICE_OPERATOR_PATH}#collection`),
    ).toHaveAttribute("href", `${SECURENOW_SELF_SERVICE_OPERATOR_PATH}#collection`);
    expect(screen.queryByTestId("securenow-security-home-link-/integrations/jira")).not.toBeInTheDocument();
    expect(screen.queryByTestId("securenow-security-home-link-/integrations/servicenow")).not.toBeInTheDocument();
    expect(screen.queryByTestId("securenow-security-home-link-/integrations/teams")).not.toBeInTheDocument();
    expect(screen.queryByText(/\bAWS\b/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/\bGCP\b/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/Google Cloud/i)).not.toBeInTheDocument();
  });

  it("uses the short SecureNow lead and does not claim seven destinations", () => {
    vi.stubEnv(SECURENOW_EDITION_ENV_NAME, "generic");

    renderSecureNowOverview();

    const primaryContent = screen.getByTestId("governance-infrastructure-overview-primary-content");

    expect(primaryContent).not.toHaveTextContent(/Findings, environment, remediation, compliance, and data sources are grouped below/i);
    expect(primaryContent).not.toHaveTextContent(/All seven destinations/i);
    expect(screen.getByText(/Review security findings, explore your Azure environment, and verify remediation/i)).toBeInTheDocument();
    expect(
      screen.queryByText(/Advice and inventory evidence on this page are not an official compliance report/i),
    ).not.toBeInTheDocument();
    expect(screen.queryByTestId("governance-infrastructure-overview-claim-discipline")).not.toBeInTheDocument();
    expect(primaryContent).not.toHaveTextContent(/Azure inventory evidence workbenches for snapshots/i);
    expect(INFRASTRUCTURE_WORKBENCH_ROWS).toHaveLength(7);
    expect(INFRASTRUCTURE_WORKBENCH_ROWS[0]?.href).toBe("/governance/infrastructure/resources");
    expect(SECURENOW_INFRASTRUCTURE_HOME_ROWS.map((row) => row.href)).toEqual([
      "/infrastructure/resources",
      "/infrastructure/diagrams",
      "/infrastructure/diagram-reconcile",
      "/infrastructure/snapshots-drift",
      "/infrastructure/ask",
      "/infrastructure/terraform",
    ]);

    const infrastructureSection = screen.getByTestId("securenow-infrastructure-home-section");
    const renderedHrefs = Array.from(
      infrastructureSection.querySelectorAll<HTMLAnchorElement>("[data-testid^='securenow-infrastructure-home-link-']"),
    ).map((link) => link.getAttribute("href"));

    expect(renderedHrefs).toEqual(SECURENOW_INFRASTRUCTURE_HOME_ROWS.map((row) => row.href));
    expect(renderedHrefs.at(-1)).toBe("/infrastructure/terraform");
  });

  it("omits SecureNow home claim discipline on the uhg edition", () => {
    vi.stubEnv(SECURENOW_EDITION_ENV_NAME, "uhg");

    renderSecureNowOverview();

    expect(
      screen.queryByText(/Advice and inventory evidence on this page are not an official compliance report/i),
    ).not.toBeInTheDocument();
    expect(screen.queryByTestId("governance-infrastructure-overview-claim-discipline")).not.toBeInTheDocument();
  });
});
