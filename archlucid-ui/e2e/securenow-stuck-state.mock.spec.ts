import { expect, test } from "@playwright/test";

import { CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import {
  SECURENOW_SELF_SERVICE_OPERATOR_PATH,
} from "@/lib/product-line/securenow-self-service-home-copy";

import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";
import { createSecureNowStuckCollectionWalkthrough } from "./helpers/securenow-stuck-walkthrough";

const COLLECTION_HOME_LINK_TEST_ID =
  `securenow-self-service-home-link-${SECURENOW_SELF_SERVICE_OPERATOR_PATH}#collection` as const;

test("Home stuck-state row reaches Azure connections through self-service @cw-stuck", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowStuckCollectionWalkthrough(page, testInfo);

  await prepareSecureNowMockOperatorPage(page, baseURL!);
  await prepareSecureNowMockOperatorShellForNavigation(page);

  await page.goto("/", { waitUntil: "domcontentloaded" });
  await waitForSecureNowMockOperatorShellReady(page);

  const guidesDisclosure = page.getByTestId("securenow-home-guides-disclosure");
  await expect(guidesDisclosure).toBeVisible({ timeout: 90_000 });
  await guidesDisclosure.locator("summary").click();

  const stuckSection = page.getByTestId("securenow-self-service-home-section");
  await expect(stuckSection).toBeVisible({ timeout: 90_000 });
  await stuckSection.scrollIntoViewIfNeeded();
  await walkthrough?.capture("home-stuck");

  await page.getByTestId(COLLECTION_HOME_LINK_TEST_ID).click();
  await expect(page.getByTestId("securenow-self-service-page")).toBeVisible({ timeout: 90_000 });
  await expect(page.locator("#collection")).toBeVisible();
  await walkthrough?.capture("self-service-collection");

  await page.locator("#collection").getByRole("link", { name: "Open in product", exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`${CLOUD_CONNECTIONS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await walkthrough?.capture("cloud-connections");

  await walkthrough?.finish();
});