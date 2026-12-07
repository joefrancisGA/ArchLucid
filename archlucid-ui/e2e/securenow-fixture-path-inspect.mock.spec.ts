import { expect, test } from "@playwright/test";

import {
  SECURENOW_SAMPLE_FIXTURE_CUT_POINT,
  SECURENOW_SAMPLE_FIXTURE_HOPS,
} from "@/lib/marketing/securenow-sample-copy";
import { SECURENOW_PATH_INSPECT_PANEL_TITLE } from "@/lib/product-line/securenow-path-inspect-copy";
import { SECURENOW_SYNTHETIC_FIXTURE_DISCIPLINE } from "@/lib/product-line/securenow-synthetic-fixture-discipline";

import {
  registerSecureNowFixturePathInspectRoutes,
  SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID,
} from "./fixtures/securenow-fixture-path-inspect";
import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  secureNowRemediationFactoryPathInspectHref,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";

test("SecureNow fixture-path-01 Path inspect shows synthetic discipline @sn-fixture-path-inspect", async ({
  page,
  baseURL,
}) => {
  test.setTimeout(120_000);

  await prepareSecureNowMockOperatorPage(page, baseURL!);
  await prepareSecureNowMockOperatorShellForNavigation(page);
  await registerSecureNowFixturePathInspectRoutes(page);

  await page.goto(secureNowRemediationFactoryPathInspectHref(SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID), {
    waitUntil: "domcontentloaded",
  });
  await waitForSecureNowMockOperatorShellReady(page);

  const panel = page.getByTestId("security-evidence-path-inspect-panel");
  await expect(panel).toBeVisible({ timeout: 60_000 });
  await expect(page.getByTestId("security-evidence-path-fixture-discipline")).toHaveText(
    SECURENOW_SYNTHETIC_FIXTURE_DISCIPLINE,
  );
  await expect(page.getByRole("heading", { name: SECURENOW_PATH_INSPECT_PANEL_TITLE })).toBeVisible();

  for (const hop of SECURENOW_SAMPLE_FIXTURE_HOPS) {
    await expect(panel).toContainText(hop.label);
  }

  await expect(panel).toContainText(SECURENOW_SAMPLE_FIXTURE_CUT_POINT);
});