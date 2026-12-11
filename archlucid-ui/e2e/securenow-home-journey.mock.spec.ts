import { expect, type Page, test } from "@playwright/test";

import { CLOUD_CONNECTIONS_PAGE_TITLE } from "@/lib/cloud-connections-copy";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { SECURENOW_FINDINGS_PATH, SECURENOW_REMEDIATION_FACTORY_PATH } from "@/lib/governance/governance-route-paths";
import {
  SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH,
  SECURENOW_INFRASTRUCTURE_RESOURCES_PATH,
  SECURENOW_REMEDIATION_INSTANCES_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";
import { ADMINISTRATION_CONNECTION_STATUS_PATH } from "@/lib/integrations-nav-paths";

import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";
import { createSecureNowHomeJourneyWalkthrough } from "./helpers/securenow-home-journey-walkthrough";

async function openSecureNowGroupedHome(page: Page, baseURL: string): Promise<void> {
  await prepareSecureNowMockOperatorPage(page, baseURL);
  await prepareSecureNowMockOperatorShellForNavigation(page);
  await page.goto("/", { waitUntil: "domcontentloaded" });
  await waitForSecureNowMockOperatorShellReady(page);
  await expect(page.getByTestId("securenow-grouped-home-sections")).toBeVisible({ timeout: 90_000 });
}

test("Home data sources row reaches Azure connections @cw-collect", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-azure");

  await openSecureNowGroupedHome(page, baseURL!);

  const dataSourcesSection = page.getByTestId("securenow-data-sources-home-section");
  await dataSourcesSection.scrollIntoViewIfNeeded();
  await expect(dataSourcesSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const cloudConnectionsLink = page.getByTestId(
    `securenow-data-sources-home-link-${CLOUD_CONNECTIONS_PATH}`,
  );
  await expect(cloudConnectionsLink).toBeVisible();
  await cloudConnectionsLink.click();

  await expect(page).toHaveURL(new RegExp(`${CLOUD_CONNECTIONS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByRole("heading", { name: CLOUD_CONNECTIONS_PAGE_TITLE, level: 1 })).toBeVisible({
    timeout: 90_000,
  });
  await expect(page.getByRole("heading", { name: "Connection options", level: 2 })).toBeVisible({
    timeout: 90_000,
  });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home remediation row reaches Priorities & waves @cw-remediate-home", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "remediate-factory");

  await openSecureNowGroupedHome(page, baseURL!);

  const remediationSection = page.getByTestId("securenow-remediation-home-section");
  await remediationSection.scrollIntoViewIfNeeded();
  await expect(remediationSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const factoryLink = page.getByTestId(
    `securenow-remediation-home-link-${SECURENOW_REMEDIATION_FACTORY_PATH}`,
  );
  await expect(factoryLink).toBeVisible();
  await factoryLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_REMEDIATION_FACTORY_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("remediation-factory-page")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home workspace status primary CTA reaches collection setup @cw-collect-workspace", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-workspace-cta");

  await openSecureNowGroupedHome(page, baseURL!);

  const workspaceStatus = page.getByTestId("securenow-home-workspace-status");
  await workspaceStatus.scrollIntoViewIfNeeded();
  await expect(workspaceStatus).toBeVisible({ timeout: 90_000 });

  const primaryCta = page.getByTestId("securenow-home-workspace-status-primary");
  await expect(primaryCta).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("workspace-status");

  await primaryCta.click();
  await expect(page).toHaveURL(new RegExp(`${CLOUD_CONNECTIONS_PATH.replaceAll("/", "\\/")}(?:[?#]|$)`));
  await expect(page.getByRole("heading", { name: CLOUD_CONNECTIONS_PAGE_TITLE, level: 1 })).toBeVisible({
    timeout: 90_000,
  });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Environment row reaches Resources explorer @cw-collect-resources", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-resources");

  await openSecureNowGroupedHome(page, baseURL!);

  const environmentSection = page.getByTestId("securenow-infrastructure-home-section");
  await environmentSection.scrollIntoViewIfNeeded();
  await expect(environmentSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const resourcesLink = page.getByTestId(
    `securenow-infrastructure-home-link-${SECURENOW_INFRASTRUCTURE_RESOURCES_PATH}`,
  );
  await expect(resourcesLink).toBeVisible();
  await resourcesLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_RESOURCES_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-resource-explorer-workbench")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Environment row reaches Diagrams workbench @cw-collect-diagrams", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-diagrams");

  await openSecureNowGroupedHome(page, baseURL!);

  const environmentSection = page.getByTestId("securenow-infrastructure-home-section");
  await environmentSection.scrollIntoViewIfNeeded();
  await expect(environmentSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const diagramsLink = page.getByTestId(
    `securenow-infrastructure-home-link-${SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH}`,
  );
  await expect(diagramsLink).toBeVisible();
  await diagramsLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_INFRASTRUCTURE_DIAGRAMS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-diagrams-workbench")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home Findings row reaches All findings queue @cw-remediate-findings", async ({ page, baseURL }, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "remediate-findings");

  await openSecureNowGroupedHome(page, baseURL!);

  const findingsSection = page.getByTestId("securenow-findings-home-section");
  await findingsSection.scrollIntoViewIfNeeded();
  await expect(findingsSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const findingsLink = page.getByTestId(`securenow-findings-home-link-${SECURENOW_FINDINGS_PATH}`);
  await expect(findingsLink).toBeVisible();
  await findingsLink.click();

  await expect(page).toHaveURL(new RegExp(`${SECURENOW_FINDINGS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await expect(page.getByTestId("governance-findings-queue-body")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home data sources row reaches Connection status @cw-collect-connection-status", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "collect-connection-status");

  await openSecureNowGroupedHome(page, baseURL!);

  const dataSourcesSection = page.getByTestId("securenow-data-sources-home-section");
  await dataSourcesSection.scrollIntoViewIfNeeded();
  await expect(dataSourcesSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const statusLink = page.getByTestId(
    `securenow-data-sources-home-link-${ADMINISTRATION_CONNECTION_STATUS_PATH}`,
  );
  await expect(statusLink).toBeVisible();
  await statusLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${ADMINISTRATION_CONNECTION_STATUS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("connection-status-primary-content")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

test("Home remediation row reaches Remediation tracker @cw-remediate-instances", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowHomeJourneyWalkthrough(page, testInfo, "remediate-instances");

  await openSecureNowGroupedHome(page, baseURL!);

  const remediationSection = page.getByTestId("securenow-remediation-home-section");
  await remediationSection.scrollIntoViewIfNeeded();
  await expect(remediationSection).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("home-section");

  const instancesLink = page.getByTestId(
    `securenow-remediation-home-link-${SECURENOW_REMEDIATION_INSTANCES_PATH}`,
  );
  await expect(instancesLink).toBeVisible();
  await instancesLink.click();

  await expect(page).toHaveURL(
    new RegExp(`${SECURENOW_REMEDIATION_INSTANCES_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
  );
  await expect(page.getByTestId("infra-remediation-board")).toBeVisible({ timeout: 90_000 });
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});