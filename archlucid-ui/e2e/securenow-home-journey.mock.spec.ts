import { expect, type Page, test } from "@playwright/test";

import { CLOUD_CONNECTIONS_PAGE_TITLE } from "@/lib/cloud-connections-copy";
import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import { SECURENOW_REMEDIATION_FACTORY_PATH } from "@/lib/governance/governance-route-paths";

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