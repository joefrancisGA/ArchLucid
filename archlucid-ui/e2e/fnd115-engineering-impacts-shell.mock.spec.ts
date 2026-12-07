import { expect, test } from "@playwright/test";

import { FND115_CASE_ID, FND115_RUN_ID } from "./fixtures/fnd115-contradiction-review";

test("Engineering impacts shell hides return link without snapshot pin @fnd115-engineering-impacts-shell", async ({
  page,
}) => {
  await page.goto(
    `/governance/infrastructure/engineering-coverage-impacts?caseId=${FND115_CASE_ID}&runId=${FND115_RUN_ID}`,
  );

  await expect(page.getByTestId("engineering-coverage-impacts-shell")).toBeVisible({ timeout: 60_000 });
  await expect(page.getByTestId("engineering-impacts-return-diagram-reconcile")).toHaveCount(0);
});