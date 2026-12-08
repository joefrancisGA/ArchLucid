import { expect, test } from "@playwright/test";

import { FND115_ARCHITECTURE_SNAPSHOT_ID } from "./fixtures/fnd115-architecture-infra-mock-routes";
import { FND115_CASE_ID, FND115_FINDING_ID, FND115_RUN_ID } from "./fixtures/fnd115-contradiction-review";

test("Engineering impacts shell hides return link without snapshot pin @fnd115-engineering-impacts-shell", async ({
  page,
}) => {
  await page.goto(
    `/governance/infrastructure/engineering-coverage-impacts?caseId=${FND115_CASE_ID}&runId=${FND115_RUN_ID}`,
  );

  await expect(page.getByTestId("engineering-coverage-impacts-shell")).toBeVisible({ timeout: 60_000 });
  await expect(page.getByTestId("engineering-impacts-return-diagram-reconcile")).toHaveCount(0);
});

test("Engineering impacts shell shows return link when snapshot pin is present @fnd115-engineering-impacts-shell", async ({
  page,
}) => {
  const snapshotId = FND115_ARCHITECTURE_SNAPSHOT_ID;

  await page.goto(
    `/governance/infrastructure/engineering-coverage-impacts?caseId=${FND115_CASE_ID}&runId=${FND115_RUN_ID}&snapshotId=${snapshotId}`,
  );

  await expect(page.getByTestId("engineering-coverage-impacts-shell")).toBeVisible({ timeout: 60_000 });
  const returnLink = page.getByTestId("engineering-impacts-return-diagram-reconcile");
  await expect(returnLink).toBeVisible();
  const href = await returnLink.getAttribute("href");
  expect(href).toContain("diagram-reconcile");
  expect(href).toContain(`runId=${FND115_RUN_ID}`);
  expect(href).toContain(`snapshotId=${snapshotId}`);
});

test("Engineering impacts shell return link preserves findingId pin @fnd115-engineering-impacts-shell", async ({
  page,
}) => {
  const snapshotId = FND115_ARCHITECTURE_SNAPSHOT_ID;

  await page.goto(
    `/governance/infrastructure/engineering-coverage-impacts?caseId=${FND115_CASE_ID}&runId=${FND115_RUN_ID}&snapshotId=${snapshotId}&findingId=${FND115_FINDING_ID}`,
  );

  await expect(page.getByTestId("engineering-coverage-impacts-shell")).toBeVisible({ timeout: 60_000 });
  const returnLink = page.getByTestId("engineering-impacts-return-diagram-reconcile");
  await expect(returnLink).toBeVisible();
  const href = await returnLink.getAttribute("href");
  expect(href).toContain(`findingId=${FND115_FINDING_ID}`);
  expect(href).toContain(`snapshotId=${snapshotId}`);
});