/**
 * Architecture create-home: pre-finalize run mounts create-home chrome and forwards graph snapshot to contradiction surfaces.
 */
import { expect, test } from "@playwright/test";

import {
  FND115_CREATE_HOME_GRAPH_SNAPSHOT_ID,
  FND115_CREATE_HOME_RUN_ID,
  FND115_FINDING_ID,
  fixtureFnd115ContradictionCreateHomeRunDetail,
  registerFnd115CreateHomeEngineeringRoutes,
} from "./fixtures/fnd115-contradiction-review";
import { waitForLiveOperatorPageHydration } from "./helpers/live-page-readiness";
import { registerOperatorJourneyApiRoutes } from "./helpers/register-operator-api-routes";
import { suppressOnboardingForMockE2e } from "./helpers/securenow-mock-e2e-harness";

test("Create-home review forwards graph snapshot into engineering impacts href @fnd115-architecture-create-home", async ({
  page,
}) => {
  test.setTimeout(120_000);

  const snapshotId = FND115_CREATE_HOME_GRAPH_SNAPSHOT_ID;
  const engineeringCaseEndpoint =
    `/api/proxy/v1/runs/${FND115_CREATE_HOME_RUN_ID}/findings/${FND115_FINDING_ID}/evidence-contradiction/engineering-case-link`;

  await suppressOnboardingForMockE2e(page);

  await registerOperatorJourneyApiRoutes(page, {
    runDetail: {
      runId: FND115_CREATE_HOME_RUN_ID,
      body: fixtureFnd115ContradictionCreateHomeRunDetail(),
    },
  });
  await registerFnd115CreateHomeEngineeringRoutes(page);

  const caseRequest = page.waitForRequest((request) => {
    if (request.method() !== "GET") {
      return false;
    }

    const url = new URL(request.url());

    return url.pathname === engineeringCaseEndpoint;
  });

  await page.goto(
    `/architecture/reviews/${FND115_CREATE_HOME_RUN_ID}?fromGeneration=1&intent=create-architecture`,
    { waitUntil: "domcontentloaded" },
  );

  await waitForLiveOperatorPageHydration(page, { timeoutMs: 90_000 });
  await expect(page.getByTestId("run-detail-create-home-findings")).toBeVisible({ timeout: 90_000 });
  await caseRequest;

  const link = page.getByRole("link", { name: "Open engineering case impacts" });
  await expect(link).toBeVisible({ timeout: 60_000 });
  const href = await link.getAttribute("href");
  expect(href).toContain("/governance/infrastructure/engineering-coverage-impacts");
  expect(href).toContain(`runId=${FND115_CREATE_HOME_RUN_ID}`);
  expect(href).toContain(`snapshotId=${snapshotId}`);
  expect(href).toContain(`findingId=${FND115_FINDING_ID}`);

  const [popup] = await Promise.all([page.waitForEvent("popup"), link.click()]);
  await expect(popup.getByTestId("engineering-coverage-impacts-shell")).toBeVisible({ timeout: 60_000 });
  await expect(popup).toHaveURL(new RegExp(`findingId=${FND115_FINDING_ID}`));
  await expect(popup).toHaveURL(new RegExp(`snapshotId=${snapshotId}`));
});