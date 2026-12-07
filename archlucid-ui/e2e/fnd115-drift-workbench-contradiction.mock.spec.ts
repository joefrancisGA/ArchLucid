/**
 * SecureNow drift workbench: FND-115 contradiction after recorded evidence coverage when runId is present.
 */
import { expect, test } from "@playwright/test";

import {
  FND115_RUN_ID,
  fixtureFnd115PathInspectAttackPathReport,
  registerFnd115ContradictionMockRoutes,
} from "./fixtures/fnd115-contradiction-review";
import {
  FND115_ARCHITECTURE_SNAPSHOT_ID,
  registerFnd115ArchitectureInfraSnapshotListRoute,
} from "./fixtures/fnd115-architecture-infra-mock-routes";
import { registerSecureNowFixturePathInspectFnd115ReportRoute } from "./fixtures/securenow-fixture-path-inspect";
import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";

const snapshotId = FND115_ARCHITECTURE_SNAPSHOT_ID;
const diffId = "diff-fnd115-drift";

test("Drift workbench surfaces FND-115 contradiction when runId and snapshot align @fnd115-drift-workbench", async ({
  page,
  baseURL,
}) => {
  test.setTimeout(120_000);

  await prepareSecureNowMockOperatorPage(page, baseURL ?? "http://127.0.0.1:3000");
  await prepareSecureNowMockOperatorShellForNavigation(page);

  await registerFnd115ArchitectureInfraSnapshotListRoute(page, snapshotId);
  await registerSecureNowFixturePathInspectFnd115ReportRoute(
    page,
    fixtureFnd115PathInspectAttackPathReport(snapshotId),
  );
  await registerFnd115ContradictionMockRoutes(page);

  await page.route("**/api/proxy/v1/infra-evidence/snapshots/*/diffs**", async (route) => {
    await route.fulfill({
      json: [{
        diffId,
        snapshotAId: snapshotId,
        snapshotBId: "33333333-3333-3333-3333-333333333333",
        totalChanges: 1,
        createdUtc: "2026-01-02T00:00:00Z",
      }],
    });
  });

  await page.route("**/api/proxy/v1/infra-evidence/diffs/*/changes**", async (route) => {
    await route.fulfill({
      json: {
        items: [{
          changeId: "change-1",
          diffId,
          cloudResourceId: "11111111-1111-1111-1111-111111111111",
          azureResourceId:
            "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/store",
          changeType: "Modified",
          property: "allowBlobPublicAccess",
          oldValue: "true",
          newValue: "false",
          riskClassification: null,
          evidenceReference: "snapshot-diff",
        }],
        totalCount: 1,
        page: 1,
        pageSize: 100,
        hasMore: false,
      },
    });
  });

  await page.goto(
    `/governance/infrastructure/drift?snapshotId=${snapshotId}&diffId=${diffId}&runId=${FND115_RUN_ID}`,
    { waitUntil: "domcontentloaded" },
  );

  await waitForSecureNowMockOperatorShellReady(page);

  await page.getByRole("button", { name: "Review recorded evidence coverage" }).click({ timeout: 90_000 });

  await expect(page.getByTestId("infra-diagram-evidence-contradiction-review-0")).toBeVisible({ timeout: 90_000 });
  await expect(page.getByText("Ask an authorized reviewer to compare both scoped receipts.")).toBeVisible();

  const link = page.getByRole("link", { name: "Open engineering case impacts" });
  await expect(link).toBeVisible({ timeout: 30_000 });
  const href = await link.getAttribute("href");
  expect(href).toContain("/governance/infrastructure/engineering-coverage-impacts");
  expect(href).toContain(`runId=${FND115_RUN_ID}`);
  expect(href).toContain(`snapshotId=${snapshotId}`);
});