import { expect, test } from "@playwright/test";

import {
  SECURENOW_SAMPLE_FIXTURE_CUT_POINT,
  SECURENOW_SAMPLE_FIXTURE_HOPS,
} from "@/lib/marketing/securenow-sample-copy";
import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";
import { SECURENOW_PATH_INSPECT_PANEL_TITLE } from "@/lib/product-line/securenow-path-inspect-copy";
import { SECURENOW_SYNTHETIC_FIXTURE_DISCIPLINE } from "@/lib/product-line/securenow-synthetic-fixture-discipline";

import {
  registerSecureNowFixturePathInspectRoutes,
  SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID,
} from "./fixtures/securenow-fixture-path-inspect";

test("SecureNow fixture-path-01 Path inspect shows synthetic discipline @sn-fixture-path-inspect", async ({
  page,
  baseURL,
}) => {
  test.setTimeout(120_000);

  await page.context().addCookies([
    { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! },
  ]);
  await page.addInitScript(() => {
    localStorage.setItem("hasSeenOnboarding", "true");
    localStorage.setItem("archlucid-onboarding-tour-completed", "1");
  });

  await registerSecureNowFixturePathInspectRoutes(page);

  await page.goto(
    `/security/remediation-factory?pathId=${encodeURIComponent(SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID)}`,
    { waitUntil: "domcontentloaded" },
  );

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