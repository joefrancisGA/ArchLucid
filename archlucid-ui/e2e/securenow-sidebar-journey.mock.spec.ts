import { expect, test, type Page, type TestInfo } from "@playwright/test";

import { CLOUD_CONNECTIONS_PAGE_TITLE } from "@/lib/cloud-connections-copy";
import {
  CLOUD_CONNECTIONS_PATH,
  INTEGRATIONS_JIRA_PATH,
  INTEGRATIONS_SERVICENOW_PATH,
  INTEGRATIONS_TEAMS_PATH,
} from "@/lib/integrations-nav-paths";
import { SECURENOW_AUDIT_EVIDENCE_PATH } from "@/lib/audit-evidence-lineage-route";
import {
  SECURENOW_POLICY_PACKS_PATH,
  SECURENOW_REMEDIATION_FACTORY_PATH,
  SECURENOW_REMEDIATION_PATTERNS_PATH,
  SECURENOW_STANDARDS_AND_RULES_PATH,
} from "@/lib/governance/governance-route-paths";
import {
  SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  SECURENOW_INFRASTRUCTURE_RESOURCES_PATH,
  SECURENOW_REMEDIATION_INSTANCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { SECURENOW_NAV_LABELS } from "@/lib/product-line/securenow-nav-labels";

import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";
import {
  clickSecureNowSidebarGroupNavLink,
  expandSecureNowSidebarGroup,
} from "./helpers/securenow-sidebar-nav";
import {
  createSecureNowSidebarJourneyWalkthrough,
  prepareMockAdminPrincipalForSidebarJourneys,
  SECURENOW_SIDEBAR_NAV_GROUP_BY_SCENARIO,
  type SecureNowSidebarJourneyWalkthroughScenario,
} from "./helpers/securenow-sidebar-journey-walkthrough";

/**
 * Sidebar hops (separate file so they run after Home collect/remediate specs in the same worker).
 * Does not prove live OAuth, webhooks, or outbound ticket creation.
 */

async function runSecureNowSidebarJourney(
  page: Page,
  baseURL: string,
  testInfo: TestInfo,
  scenario: SecureNowSidebarJourneyWalkthroughScenario,
  options: {
    destinationPath: string;
    navLabel: string;
    assertDestination: () => Promise<void>;
    requiresAdminPrincipal?: boolean;
  },
): Promise<void> {
  const walkthrough = await createSecureNowSidebarJourneyWalkthrough(page, testInfo, scenario);
  const groupId = SECURENOW_SIDEBAR_NAV_GROUP_BY_SCENARIO[scenario];

  await prepareSecureNowMockOperatorPage(page, baseURL);
  await prepareSecureNowMockOperatorShellForNavigation(page);

  if (options.requiresAdminPrincipal === true) {
    await prepareMockAdminPrincipalForSidebarJourneys(page);
  }

  await page.goto("/", { waitUntil: "domcontentloaded" });
  await waitForSecureNowMockOperatorShellReady(page);

  await expandSecureNowSidebarGroup(page, groupId);
  await walkthrough?.capture("sidebar-group");

  await clickSecureNowSidebarGroupNavLink(page, groupId, options.navLabel);
  await expect(page).toHaveURL(
    new RegExp(`${options.destinationPath.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await options.assertDestination();
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
}

test("Sidebar Environment reaches Resources @cw-sidebar-environment-resources", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-environment-resources", {
    destinationPath: SECURENOW_INFRASTRUCTURE_RESOURCES_PATH,
    navLabel: SECURENOW_NAV_LABELS[SECURENOW_INFRASTRUCTURE_RESOURCES_PATH],
    assertDestination: async () => {
      await expect(page.getByTestId("infra-resource-explorer-workbench")).toBeVisible({
        timeout: 90_000,
      });
    },
  });
});

test("Sidebar Environment reaches Diagrams @cw-sidebar-environment-diagrams", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-environment-diagrams", {
    destinationPath: SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
    navLabel: SECURENOW_NAV_LABELS[SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH],
    assertDestination: async () => {
      await expect(page.getByTestId("infra-diagrams-workbench")).toBeVisible({ timeout: 90_000 });
    },
  });
});

test("Sidebar Data sources reaches Azure connections @cw-sidebar-data-cloud", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-cloud-connections", {
    destinationPath: CLOUD_CONNECTIONS_PATH,
    navLabel: SECURENOW_NAV_LABELS[CLOUD_CONNECTIONS_PATH],
    requiresAdminPrincipal: true,
    assertDestination: async () => {
      await expect(page.getByRole("heading", { name: CLOUD_CONNECTIONS_PAGE_TITLE, level: 1 })).toBeVisible({
        timeout: 90_000,
      });
      await expect(page.getByRole("heading", { name: "Connection options", level: 2 })).toBeVisible({
        timeout: 90_000,
      });
    },
  });
});

test("Sidebar Integrations reaches Jira @cw-sidebar-jira", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-jira", {
    destinationPath: INTEGRATIONS_JIRA_PATH,
    navLabel: SECURENOW_NAV_LABELS[INTEGRATIONS_JIRA_PATH],
    requiresAdminPrincipal: true,
    assertDestination: async () => {
      await expect(page.getByTestId("jira-connection-status")).toBeVisible({ timeout: 90_000 });
    },
  });
});

test("Sidebar Integrations reaches ServiceNow @cw-sidebar-servicenow", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-servicenow", {
    destinationPath: INTEGRATIONS_SERVICENOW_PATH,
    navLabel: SECURENOW_NAV_LABELS[INTEGRATIONS_SERVICENOW_PATH],
    requiresAdminPrincipal: true,
    assertDestination: async () => {
      await expect(page.getByTestId("integrations-servicenow-page")).toBeVisible({ timeout: 90_000 });
    },
  });
});

test("Sidebar Integrations reaches Teams @cw-sidebar-teams", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-teams", {
    destinationPath: INTEGRATIONS_TEAMS_PATH,
    navLabel: SECURENOW_NAV_LABELS[INTEGRATIONS_TEAMS_PATH],
    requiresAdminPrincipal: true,
    assertDestination: async () => {
      await expect(page.getByTestId("integrations-teams-page")).toBeVisible({ timeout: 90_000 });
    },
  });
});

test("Sidebar Remediation reaches Priorities & waves @cw-sidebar-remediate-factory", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-remediation-factory", {
    destinationPath: SECURENOW_REMEDIATION_FACTORY_PATH,
    navLabel: SECURENOW_NAV_LABELS[SECURENOW_REMEDIATION_FACTORY_PATH],
    assertDestination: async () => {
      await expect(page.getByTestId("remediation-factory-page")).toBeVisible({ timeout: 90_000 });
    },
  });
});

test("Sidebar Remediation reaches Remediation tracker @cw-sidebar-remediate-instances", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-remediation-instances", {
    destinationPath: SECURENOW_REMEDIATION_INSTANCES_PATH,
    navLabel: SECURENOW_NAV_LABELS[SECURENOW_REMEDIATION_INSTANCES_PATH],
    assertDestination: async () => {
      await expect(page.getByTestId("infra-remediation-board")).toBeVisible({ timeout: 90_000 });
    },
  });
});

test("Sidebar Remediation reaches Remediation patterns @cw-sidebar-remediate-patterns", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-remediation-patterns", {
    destinationPath: SECURENOW_REMEDIATION_PATTERNS_PATH,
    navLabel: SECURENOW_NAV_LABELS[SECURENOW_REMEDIATION_PATTERNS_PATH],
    assertDestination: async () => {
      await expect(page.getByTestId("remediation-patterns-page")).toBeVisible({ timeout: 90_000 });
    },
  });
});

test("Sidebar Compliance reaches Policy packs @cw-sidebar-compliance-policy", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-compliance-policy", {
    destinationPath: SECURENOW_POLICY_PACKS_PATH,
    navLabel: SECURENOW_NAV_LABELS[SECURENOW_POLICY_PACKS_PATH],
    assertDestination: async () => {
      await expect(page.getByTestId("policy-packs-surface-tabs")).toBeVisible({ timeout: 90_000 });
    },
  });
});

test("Sidebar Compliance reaches Standards and rules @cw-sidebar-compliance-standards", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-compliance-standards", {
    destinationPath: SECURENOW_STANDARDS_AND_RULES_PATH,
    navLabel: SECURENOW_NAV_LABELS[SECURENOW_STANDARDS_AND_RULES_PATH],
    assertDestination: async () => {
      await expect(page.getByTestId("governance-standards-rules-primary-content")).toBeVisible({
        timeout: 90_000,
      });
    },
  });
});

test("Sidebar Compliance reaches Audit evidence @cw-sidebar-compliance-audit", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  await runSecureNowSidebarJourney(page, baseURL!, testInfo, "sidebar-compliance-audit", {
    destinationPath: SECURENOW_AUDIT_EVIDENCE_PATH,
    navLabel: SECURENOW_NAV_LABELS[SECURENOW_AUDIT_EVIDENCE_PATH],
    assertDestination: async () => {
      await expect(page.getByTestId("audit-evidence-primary-content")).toBeVisible({ timeout: 90_000 });
    },
  });
});