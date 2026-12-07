/**
 * Diagram reconcile workbench (SecureNow): FND-115 contradiction when runId + snapshot align.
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

test("Diagram reconcile workbench surfaces FND-115 contradiction when runId and snapshot align @fnd115-diagram-reconcile", async ({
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

  await page.route(`**/api/proxy/v1/architecture/runs/${FND115_RUN_ID}/diagrams/**`, async (route) => {
    const url = route.request().url();

    if (url.includes("/reconciliation")) {
      await route.fulfill({
        json: {
          snapshotId,
          runId: FND115_RUN_ID,
          rows: [],
          generatedUtc: "2026-01-01T00:00:00Z",
        },
      });
      return;
    }

    if (url.includes("/model")) {
      await route.fulfill({
        json: { nodes: [{ id: "n1", label: "api", removed: false }], edges: [] },
      });
      return;
    }

    if (url.includes("/documentation-decisions")) {
      await route.fulfill({ json: [] });
      return;
    }

    await route.fulfill({ json: {} });
  });

  await page.goto(
    `/governance/infrastructure/diagram-reconcile?runId=${FND115_RUN_ID}&snapshotId=${snapshotId}`,
    { waitUntil: "domcontentloaded" },
  );

  await waitForSecureNowMockOperatorShellReady(page);

  await expect(page.getByTestId("infra-diagram-evidence-contradiction-review-0")).toBeVisible({ timeout: 90_000 });
  await expect(page.getByText("Ask an authorized reviewer to compare both scoped receipts.")).toBeVisible();
  const link = page.getByRole("link", { name: "Open engineering case impacts" });
  await expect(link).toBeVisible({ timeout: 30_000 });
  const impactsHref = await link.getAttribute("href");
  expect(impactsHref).toContain("/governance/infrastructure/engineering-coverage-impacts");
  expect(impactsHref).toContain(`runId=${FND115_RUN_ID}`);
  expect(impactsHref).toContain(`snapshotId=${snapshotId}`);
});