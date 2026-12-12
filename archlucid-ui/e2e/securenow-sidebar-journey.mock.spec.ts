import { expect, test } from "@playwright/test";

import {
  INTEGRATIONS_JIRA_PATH,
  INTEGRATIONS_SERVICENOW_PATH,
  INTEGRATIONS_TEAMS_PATH,
} from "@/lib/integrations-nav-paths";
import { SECURENOW_NAV_LABELS } from "@/lib/product-line/securenow-nav-labels";

import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";
import { SECURENOW_INTEGRATION_NAV_GROUP_ID } from "@/lib/product-line/securenow-nav-reshape";

import {
  createSecureNowSidebarJourneyWalkthrough,
  expandSecureNowIntegrationsSidebarGroup,
  prepareMockAdminPrincipalForSidebarJourneys,
} from "./helpers/securenow-sidebar-journey-walkthrough";

/**
 * Sidebar integration hops (separate file so they run after Home collect/remediate specs in the same worker).
 * Does not prove live OAuth, webhooks, or outbound ticket creation.
 */

test("Sidebar Integrations reaches Jira @cw-sidebar-jira", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowSidebarJourneyWalkthrough(page, testInfo, "sidebar-jira");
  const navLabel = SECURENOW_NAV_LABELS[INTEGRATIONS_JIRA_PATH];

  await prepareSecureNowMockOperatorPage(page, baseURL!);
  await prepareSecureNowMockOperatorShellForNavigation(page);
  await prepareMockAdminPrincipalForSidebarJourneys(page);
  await page.goto("/", { waitUntil: "domcontentloaded" });
  await waitForSecureNowMockOperatorShellReady(page);

  await expandSecureNowIntegrationsSidebarGroup(page);
  await walkthrough?.capture("sidebar-group");

  const integrationsGroup = page.getByTestId(`sidebar-group-${SECURENOW_INTEGRATION_NAV_GROUP_ID}`);
  await integrationsGroup.getByRole("link", { name: navLabel, exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`${INTEGRATIONS_JIRA_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("jira-connection-status")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Sidebar Integrations reaches ServiceNow @cw-sidebar-servicenow", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowSidebarJourneyWalkthrough(page, testInfo, "sidebar-servicenow");
  const navLabel = SECURENOW_NAV_LABELS[INTEGRATIONS_SERVICENOW_PATH];

  await prepareSecureNowMockOperatorPage(page, baseURL!);
  await prepareSecureNowMockOperatorShellForNavigation(page);
  await prepareMockAdminPrincipalForSidebarJourneys(page);
  await page.goto("/", { waitUntil: "domcontentloaded" });
  await waitForSecureNowMockOperatorShellReady(page);

  await expandSecureNowIntegrationsSidebarGroup(page);
  await walkthrough?.capture("sidebar-group");

  const integrationsGroup = page.getByTestId(`sidebar-group-${SECURENOW_INTEGRATION_NAV_GROUP_ID}`);
  await integrationsGroup.getByRole("link", { name: navLabel, exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`${INTEGRATIONS_SERVICENOW_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("integrations-servicenow-page")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Sidebar Integrations reaches Teams @cw-sidebar-teams", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowSidebarJourneyWalkthrough(page, testInfo, "sidebar-teams");
  const navLabel = SECURENOW_NAV_LABELS[INTEGRATIONS_TEAMS_PATH];

  await prepareSecureNowMockOperatorPage(page, baseURL!);
  await prepareSecureNowMockOperatorShellForNavigation(page);
  await prepareMockAdminPrincipalForSidebarJourneys(page);
  await page.goto("/", { waitUntil: "domcontentloaded" });
  await waitForSecureNowMockOperatorShellReady(page);

  await expandSecureNowIntegrationsSidebarGroup(page);
  await walkthrough?.capture("sidebar-group");

  const integrationsGroup = page.getByTestId(`sidebar-group-${SECURENOW_INTEGRATION_NAV_GROUP_ID}`);
  await integrationsGroup.getByRole("link", { name: navLabel, exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`${INTEGRATIONS_TEAMS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("integrations-teams-page")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});