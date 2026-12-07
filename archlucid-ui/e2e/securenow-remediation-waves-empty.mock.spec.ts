import { expect, test } from "@playwright/test";

import { SECURENOW_REMEDIATION_WAVES_EMPTY_LABEL } from "@/lib/product-line/securenow-remediation-waves-empty-copy";
import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";

const factorySummaryPath = "/api/proxy/v1/infra-evidence/remediation-factory/summary";

test("SecureNow empty remediation waves names next action @sn-cog-05-waves-empty", async ({
  page,
  baseURL,
}) => {
  await page.context().addCookies([
    { name: PRODUCT_LINE_COOKIE, value: "security", url: baseURL! },
  ]);
  await page.addInitScript(() => {
    localStorage.setItem("hasSeenOnboarding", "true");
    localStorage.setItem("archlucid-onboarding-tour-completed", "1");
  });

  await page.route(`**${factorySummaryPath}`, async (route) => {
    await route.fulfill({
      json: {
        factoryMetrics: {
          openFindings: 0,
          criticalExposureCount: 0,
          remediatedThisWeek: 0,
          verificationFailureCount: 0,
          businessBlockedCount: 0,
        },
        openInstancesByStatus: {},
        waves: [],
      },
    });
  });

  await page.goto("/governance/infrastructure/remediation", { waitUntil: "domcontentloaded" });
  await expect(page.getByText(SECURENOW_REMEDIATION_WAVES_EMPTY_LABEL)).toBeVisible({
    timeout: 60_000,
  });
});