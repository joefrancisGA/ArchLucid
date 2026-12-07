/**
 * Architecture product-line mock: resource hub mounts FND-115 contradiction review + engineering case when runId and snapshotId align.
 */
import { expect, test } from "@playwright/test";

import { FND115_HUB_CLOUD_RESOURCE_ID, FND115_RUN_ID } from "./fixtures/fnd115-contradiction-review";
import {
  FND115_ARCHITECTURE_SNAPSHOT_ID,
  registerFnd115ArchitectureHubRoutes,
} from "./fixtures/fnd115-architecture-infra-mock-routes";

test("Resource hub diagram tab surfaces FND-115 contradiction and engineering case @fnd115-architecture-hub", async ({
  page,
}) => {
  test.setTimeout(120_000);

  const snapshotId = FND115_ARCHITECTURE_SNAPSHOT_ID;

  await registerFnd115ArchitectureHubRoutes(page, {
    cloudResourceId: FND115_HUB_CLOUD_RESOURCE_ID,
    snapshotId,
  });

  const href =
    `/governance/infrastructure/resources/${FND115_HUB_CLOUD_RESOURCE_ID}?tab=diagram&runId=${FND115_RUN_ID}&snapshotId=${snapshotId}`;

  await page.goto(href, { waitUntil: "domcontentloaded" });

  await expect(page.getByTestId("infra-diagram-evidence-contradiction-review-0")).toBeVisible({ timeout: 90_000 });
  await expect(page.getByText("Ask an authorized reviewer to compare both scoped receipts.")).toBeVisible();

  await expect(page.getByRole("link", { name: "Open engineering case impacts" })).toBeVisible({ timeout: 30_000 });
});