/**
 * FND-115: engineering case impacts link from diagram-reconcile workbench (runId / findingId parity on API pin).
 */
import { expect, test } from "@playwright/test";

import {
  FND115_FINDING_ID,
  FND115_IMPACTS_PATH,
  FND115_RUN_ID,
  registerFnd115ContradictionMockRoutes,
} from "./fixtures/fnd115-contradiction-review";
import {
  FND115_ARCHITECTURE_SNAPSHOT_ID,
  registerFnd115ArchitectureInfraSnapshotListRoute,
} from "./fixtures/fnd115-architecture-infra-mock-routes";
import { registerSecureNowFixturePathInspectFnd115ReportRoute } from "./fixtures/securenow-fixture-path-inspect";
import {
  fixtureFnd115PathInspectAttackPathReport,
} from "./fixtures/fnd115-contradiction-review";
import {
  prepareSecureNowMockOperatorPage,
  prepareSecureNowMockOperatorShellForNavigation,
  waitForSecureNowMockOperatorShellReady,
} from "./helpers/securenow-mock-e2e-harness";

const snapshotId = FND115_ARCHITECTURE_SNAPSHOT_ID;
const engineeringCaseEndpoint =
  `/api/proxy/v1/runs/${FND115_RUN_ID}/findings/${FND115_FINDING_ID}/evidence-contradiction/engineering-case-link`;

test("Engineering case impacts opens authorized proxy with run/finding pin @fnd115-engineering-case-deep-link", async ({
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
        json: { snapshotId, runId: FND115_RUN_ID, rows: [], generatedUtc: "2026-01-01T00:00:00Z" },
      });
      return;
    }

    if (url.includes("/model")) {
      await route.fulfill({ json: { nodes: [{ id: "n1", label: "api", removed: false }], edges: [] } });
      return;
    }

    await route.fulfill({ json: {} });
  });

  await page.route((url) => url.pathname === "/api/proxy/api/auth/me", (route) =>
    route.fulfill({
      json: {
        name: "FND-115 admin",
        claims: [{ type: "roles", value: "Admin" }],
        hasCommittedArchitectureReview: true,
      },
    }),
  );

  const caseRequest = page.waitForResponse((response) => {
    const url = new URL(response.url());

    return url.pathname === engineeringCaseEndpoint;
  });

  await page.goto(
    `/governance/infrastructure/diagram-reconcile?runId=${FND115_RUN_ID}&snapshotId=${snapshotId}&findingId=${FND115_FINDING_ID}`,
    { waitUntil: "domcontentloaded" },
  );

  await waitForSecureNowMockOperatorShellReady(page);
  await caseRequest;

  const link = page.getByRole("link", { name: "Open engineering case impacts" });
  await expect(link).toBeVisible({ timeout: 30_000 });
  const href = await link.getAttribute("href");
  expect(href).toContain("/governance/infrastructure/engineering-coverage-impacts");
  expect(href).toContain(`runId=${FND115_RUN_ID}`);
  expect(href).toContain(`snapshotId=${snapshotId}`);
  expect(href).toContain(`findingId=${FND115_FINDING_ID}`);

  const [popup] = await Promise.all([page.waitForEvent("popup"), link.click()]);
  await expect(popup.getByTestId("engineering-coverage-impacts-shell")).toBeVisible({ timeout: 60_000 });
  await expect(popup).toHaveURL(new RegExp(`snapshotId=${snapshotId}`));
  await expect(popup).toHaveURL(new RegExp(`findingId=${FND115_FINDING_ID}`));
  await popup.getByTestId("engineering-impacts-return-diagram-reconcile").click();
  await expect(popup).toHaveURL(new RegExp(`diagram-reconcile.*runId=${FND115_RUN_ID}`));
});