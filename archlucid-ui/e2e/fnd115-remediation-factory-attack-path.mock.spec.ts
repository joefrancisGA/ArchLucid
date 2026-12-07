/**
 * Governance remediation factory: attack-path report hydrates FND-115 contradiction when runId + snapshot align.
 */
import { expect, test } from "@playwright/test";

import {
  FND115_RUN_ID,
  fixtureFnd115PathInspectAttackPathReport,
  registerFnd115ContradictionMockRoutes,
} from "./fixtures/fnd115-contradiction-review";
import { FND115_ARCHITECTURE_SNAPSHOT_ID } from "./fixtures/fnd115-architecture-infra-mock-routes";
import { registerSecureNowFixturePathInspectFnd115ReportRoute } from "./fixtures/securenow-fixture-path-inspect";
import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";

const snapshotId = FND115_ARCHITECTURE_SNAPSHOT_ID;

test("Remediation factory attack-path report surfaces FND-115 contradiction @fnd115-remediation-factory-attack-path", async ({
  page,
  baseURL,
}) => {
  test.setTimeout(120_000);

  await prepareSecureNowMockOperatorPage(page, baseURL ?? "http://127.0.0.1:3000");
  await prepareSecureNowMockOperatorShellForNavigation(page);

  await registerSecureNowFixturePathInspectFnd115ReportRoute(
    page,
    fixtureFnd115PathInspectAttackPathReport(snapshotId),
  );
  await registerFnd115ContradictionMockRoutes(page);

  await page.route("**/api/proxy/v1/operational-security/remediation-prioritization/ranked**", async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: [] });
  });

  await page.route("**/api/proxy/v1/operational-security/remediation-metrics**", async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({
      json: {
        openFindings: 0,
        criticalExposureCount: 0,
        remediatedThisWeek: 0,
        verificationFailureCount: 0,
        businessBlockedCount: 0,
      },
    });
  });

  await page.goto(
    `/governance/remediation-factory?toSnapshot=${snapshotId}&runId=${FND115_RUN_ID}#attack-path-report`,
    { waitUntil: "domcontentloaded" },
  );

  await waitForSecureNowMockOperatorShellReady(page);

  const section = page.getByTestId("attack-path-report-section");
  await expect(section).toBeVisible({ timeout: 90_000 });
  await expect(section.getByTestId("attack-path-report-load-failure")).toHaveCount(0);

  await expect(page.getByTestId("infra-diagram-evidence-contradiction-review-0")).toBeVisible({ timeout: 90_000 });
  await expect(page.getByText("Ask an authorized reviewer to compare both scoped receipts.")).toBeVisible();
});