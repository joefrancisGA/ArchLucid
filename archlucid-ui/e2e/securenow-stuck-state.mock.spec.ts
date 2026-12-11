import { expect, type Page, test } from "@playwright/test";

import {
  SECURENOW_REMEDIATION_FACTORY_PATH,
} from "@/lib/governance/governance-route-paths";
import { ADMINISTRATION_CONNECTION_STATUS_PATH, CLOUD_CONNECTIONS_PATH } from "@/lib/integrations-nav-paths";
import {
  SECURENOW_SELF_SERVICE_OPERATOR_PATH,
} from "@/lib/product-line/securenow-self-service-home-copy";

import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";
import {
  createSecureNowStuckWalkthrough,
  type SecureNowStuckWalkthroughScenario,
} from "./helpers/securenow-stuck-walkthrough";

function stuckHomeLinkTestId(anchor: "collection" | "connector" | "ranking" | "email"): string {
  return `securenow-self-service-home-link-${SECURENOW_SELF_SERVICE_OPERATOR_PATH}#${anchor}`;
}

async function openHomeStuckSection(page: Page): Promise<void> {
  await page.goto("/", { waitUntil: "domcontentloaded" });
  await waitForSecureNowMockOperatorShellReady(page);

  const guidesDisclosure = page.getByTestId("securenow-home-guides-disclosure");
  await expect(guidesDisclosure).toBeVisible({ timeout: 90_000 });
  await guidesDisclosure.locator("summary").click();

  const stuckSection = page.getByTestId("securenow-self-service-home-section");
  await expect(stuckSection).toBeVisible({ timeout: 90_000 });
  await stuckSection.scrollIntoViewIfNeeded();
}

async function prepareStuckMockPage(page: Page, baseURL: string): Promise<void> {
  await prepareSecureNowMockOperatorPage(page, baseURL);
  await prepareSecureNowMockOperatorShellForNavigation(page);
}

test("Home stuck-state row reaches Azure connections through self-service @cw-stuck", async ({
  page,
  baseURL,
}, testInfo) => {
  test.setTimeout(120_000);

  const walkthrough = await createSecureNowStuckWalkthrough(page, testInfo, "collection");

  await prepareStuckMockPage(page, baseURL!);
  await openHomeStuckSection(page);
  await walkthrough?.capture("home-stuck");

  await page.getByTestId(stuckHomeLinkTestId("collection")).click();
  await expect(page.getByTestId("securenow-self-service-page")).toBeVisible({ timeout: 90_000 });
  await expect(page.locator("#collection")).toBeVisible();
  await walkthrough?.capture("self-service-step");

  await page.locator("#collection").getByRole("link", { name: "Open in product", exact: true }).click();
  await expect(page).toHaveURL(new RegExp(`${CLOUD_CONNECTIONS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`));
  await walkthrough?.capture("destination");

  await walkthrough?.finish();
});

const STUCK_ROW_SCENARIOS: ReadonlyArray<{
  readonly scenario: Exclude<SecureNowStuckWalkthroughScenario, "collection">;
  readonly anchor: "connector" | "ranking" | "email";
}> = [
  { scenario: "connector", anchor: "connector" },
  { scenario: "ranking", anchor: "ranking" },
  { scenario: "email", anchor: "email" },
];

for (const { scenario, anchor } of STUCK_ROW_SCENARIOS) {
  test(`Home stuck-state row reaches ${anchor} destination through self-service @cw-stuck`, async ({
    page,
    baseURL,
  }, testInfo) => {
    test.setTimeout(120_000);

    const walkthrough = await createSecureNowStuckWalkthrough(page, testInfo, scenario);

    await prepareStuckMockPage(page, baseURL!);
    await openHomeStuckSection(page);
    await walkthrough?.capture("home-stuck");

    await page.getByTestId(stuckHomeLinkTestId(anchor)).click();
    await expect(page.getByTestId("securenow-self-service-page")).toBeVisible({ timeout: 90_000 });
    await expect(page.locator(`#${anchor}`)).toBeVisible();
    await walkthrough?.capture("self-service-step");

    if (anchor === "connector") {
      await page.locator("#connector").getByRole("link", { name: "Open in product", exact: true }).click();
      await expect(page).toHaveURL(
        new RegExp(`${ADMINISTRATION_CONNECTION_STATUS_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
      );
      await walkthrough?.capture("destination");
    }

    if (anchor === "ranking") {
      await page.locator("#ranking").getByRole("link", { name: "Open Priorities & waves", exact: true }).click();
      await expect(page).toHaveURL(
        new RegExp(`${SECURENOW_REMEDIATION_FACTORY_PATH.replaceAll("/", "\\/")}(?:\\?|$)`),
      );
      await walkthrough?.capture("destination");
    }

    if (anchor === "email") {
      const mailto = page.locator("#email").getByRole("link", { name: "Email support", exact: true });
      await expect(mailto).toHaveAttribute("href", "mailto:support@archlucid.net?subject=SecureNow");
      await walkthrough?.capture("destination");
    }

    await walkthrough?.finish();
  });
}