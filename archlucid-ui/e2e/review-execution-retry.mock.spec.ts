import { expect, test } from "@playwright/test";

import { newRetryFixtureRunId, RETRY_REVIEW_NAME } from "./fixtures/review-retry";

test("a failed review re-runs on the same review and recovers", async ({ page }) => {
  test.setTimeout(90_000);
  const runId = newRetryFixtureRunId();
  const reviewPath = `/architecture/reviews/${runId}`;
  const executePath = `/api/proxy/v1/architecture/review/${runId}/execute/async`;
  const operationPath = `/v1/operations/run:${runId}`;
  const architectureWrites: string[] = [];
  page.on("request", (request) => {
    const path = new URL(request.url()).pathname;
    if (request.method() === "POST" && path.startsWith("/api/proxy/v1/architecture/")) {
      architectureWrites.push(path);
    }
  });

  await page.goto(reviewPath);
  const retry = page.getByTestId("review-package-re-run-review");
  await expect(retry).toBeVisible({ timeout: 45_000 });
  await expect(page.getByTestId("review-package-failure-recovery")).toBeVisible();
  await expect(architectureWrites).toEqual([]);

  await retry.click();
  const confirm = page.getByRole("alertdialog", { name: "Re-run this review?" });
  await expect(confirm).toBeVisible();
  expect(architectureWrites).toEqual([]);

  const [accepted, succeeded] = await Promise.all([
    page.waitForResponse((response) =>
      new URL(response.url()).pathname === executePath && response.request().method() === "POST"),
    page.waitForResponse(async (response) => {
      const path = decodeURIComponent(new URL(response.url()).pathname);
      if (path !== `/api/proxy${operationPath}` || !response.ok()) {
        return false;
      }
      const body = await response.json() as { state?: string; resultRef?: { runId?: string } };
      return body.state === "Succeeded" && body.resultRef?.runId === runId;
    }, { timeout: 45_000 }),
    confirm.getByRole("button", { name: "Re-run review (attempt 1)" }).click(),
    expect(page.getByTestId("re-run-review-outcome")).toHaveAttribute("aria-busy", "true"),
  ]);
  expect(accepted.status()).toBe(202);
  expect(decodeURIComponent(accepted.headers()["location"] ?? "")).toContain(operationPath);
  expect(succeeded.ok()).toBe(true);

  // Re-open the same review without relying on the confirmation dialog or an acceptance toast.
  await page.reload();
  await expect(page.getByRole("heading", { level: 1, name: RETRY_REVIEW_NAME })).toBeVisible({ timeout: 30_000 });
  await expect(page.getByTestId("review-package-failure-recovery")).toHaveCount(0);
  await expect(retry).toHaveCount(0);
  expect(new URL(page.url()).pathname).toBe(reviewPath);
  expect(architectureWrites).toEqual([executePath]);
});
