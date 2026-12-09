import { expect, test } from "@playwright/test";

import {
  SECURENOW_FIRST_HOUR_GUARDRAIL,
  SECURENOW_FIRST_HOUR_HEADING,
  SECURENOW_FIRST_USEFUL_ANSWER_HEADING,
} from "@/lib/product-line/securenow-first-hour-copy";
import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";

import {
  isSecureNowCoupledArchLucidMockE2e,
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";

test("SecureNow first hour shows cognitive-load guardrails @sn-first-hour-guardrails", async ({
  page,
  baseURL,
}) => {
  test.setTimeout(120_000);

  const coupledArchitectureHost = isSecureNowCoupledArchLucidMockE2e();

  await prepareSecureNowMockOperatorPage(page, baseURL!);

  if (coupledArchitectureHost) {
    await page.context().addCookies([
      { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! },
    ]);
  } else {
    await prepareSecureNowMockOperatorShellForNavigation(page);
  }

  await page.goto("/administration/securenow-first-hour", { waitUntil: "domcontentloaded" });

  if (!coupledArchitectureHost) {
    await waitForSecureNowMockOperatorShellReady(page);
  }

  await expect(page.getByTestId("securenow-first-hour-page")).toBeVisible({ timeout: 90_000 });
  await expect(page.getByTestId("securenow-first-hour-heading")).toHaveText(SECURENOW_FIRST_HOUR_HEADING);
  await expect(page.getByTestId("securenow-first-hour-claim-discipline")).toContainText(
    SECURENOW_FIRST_HOUR_GUARDRAIL.slice(0, 40),
  );
  await expect(page.getByTestId("securenow-first-useful-answer")).toBeVisible();
  await expect(page.getByRole("heading", { name: SECURENOW_FIRST_USEFUL_ANSWER_HEADING })).toBeVisible();
  await expect(page.getByText(/NOT VERIFIED/)).toBeVisible();
  await expect(page.getByText(/not a clean bill of health/i)).toBeVisible();
});