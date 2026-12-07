import { expect, test } from "@playwright/test";

import {
  SECURENOW_SAMPLE_FIXTURE_CUT_POINT,
  SECURENOW_SAMPLE_FIXTURE_HOPS,
} from "@/lib/marketing/securenow-sample-copy";
import { SECURENOW_PATH_INSPECT_PANEL_TITLE } from "@/lib/product-line/securenow-path-inspect-copy";
import { SECURENOW_SYNTHETIC_FIXTURE_DISCIPLINE } from "@/lib/product-line/securenow-synthetic-fixture-discipline";

import {
  FND115_RUN_ID,
  fixtureFnd115PathInspectAttackPathReport,
  registerFnd115ContradictionMockRoutes,
} from "./fixtures/fnd115-contradiction-review";
import {
  registerSecureNowFixturePathInspectFnd115ReportRoute,
  registerSecureNowFixturePathInspectRoutes,
  SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID,
  SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID,
} from "./fixtures/securenow-fixture-path-inspect";
import { FND115_FINDING_ID } from "./fixtures/fnd115-contradiction-review";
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
  await expect(page.getByTestId("infra-diagram-evidence-contradiction-review-0")).toHaveCount(0);
});

test("SecureNow Path inspect with runId deep link surfaces contradiction review and engineering case @sn-fixture-path-inspect", async ({
  page,
  baseURL,
}) => {
  test.setTimeout(120_000);

  await prepareSecureNowMockOperatorPage(page, baseURL!);
  await prepareSecureNowMockOperatorShellForNavigation(page);
  await registerSecureNowFixturePathInspectRoutes(page);
  await registerSecureNowFixturePathInspectFnd115ReportRoute(page, fixtureFnd115PathInspectAttackPathReport());
  await registerFnd115ContradictionMockRoutes(page);

  await page.goto(
    secureNowRemediationFactoryPathInspectHref(SECURENOW_FIXTURE_PATH_INSPECT_PATH_ID, { runId: FND115_RUN_ID }),
    { waitUntil: "domcontentloaded" },
  );
  await waitForSecureNowMockOperatorShellReady(page);

  const panel = page.getByTestId("security-evidence-path-inspect-panel");
  await expect(panel).toBeVisible({ timeout: 60_000 });

  await expect(page.getByTestId("infra-diagram-evidence-contradiction-review-0")).toBeVisible({ timeout: 60_000 });
  await expect(page.getByText("Ask an authorized reviewer to compare both scoped receipts.")).toBeVisible();
  const engineeringImpactsLink = page.getByRole("link", { name: "Open engineering case impacts" });
  await expect(engineeringImpactsLink).toBeVisible();
  const engineeringHref = await engineeringImpactsLink.getAttribute("href");
  expect(engineeringHref).toContain(`runId=${FND115_RUN_ID}`);
  expect(engineeringHref).toContain(`snapshotId=${SECURENOW_FIXTURE_PATH_INSPECT_SNAPSHOT_ID}`);
  expect(engineeringHref).toContain(`findingId=${FND115_FINDING_ID}`);

  const resourceEvidenceLink = panel.getByTestId("security-evidence-path-hop-resource-evidence");
  await expect(resourceEvidenceLink).toBeVisible();
  await expect(resourceEvidenceLink).toHaveAttribute("href", new RegExp(`runId=${FND115_RUN_ID}`));
});