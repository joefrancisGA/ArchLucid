import { readFile } from "node:fs/promises";

import { expect, test } from "@playwright/test";

import { FIXTURE_PRE_FINALIZE_RUN_ID, FIXTURE_RUN_ID } from "./fixtures/ids";

const downloadName = "Download architecture review report (DOCX)";

function reviewDeliverablesPath(runId: string): string {
  return `/architecture/reviews/${runId}?reviewTab=evidence&runDeliverablesOpen=1#artifacts-exports`;
}

test.describe("architecture review Word export availability", () => {
  test("an unsealed review explains why exports are not available", async ({ page }) => {
    test.setTimeout(90_000);
    await page.goto(`/architecture/reviews/${FIXTURE_PRE_FINALIZE_RUN_ID}?reviewTab=activity`);

    const explanation = page.getByTestId("run-detail-pre-finalized-empty-state");
    await expect(explanation).toBeVisible({ timeout: 45_000 });
    await expect(explanation).toContainText(/has not been finalized yet/i);
    await expect(explanation).toContainText(/exports will appear here/i);

    // Open the same evidence view as the positive control, so checking absence cannot pass on the wrong tab.
    await page.goto(reviewDeliverablesPath(FIXTURE_PRE_FINALIZE_RUN_ID));
    await expect(page.getByTestId("run-detail-evidence-tab-scope")).toBeVisible({ timeout: 45_000 });
    await expect(page.getByRole("button", { name: downloadName, exact: true })).toHaveCount(0);
    await expect(page.getByRole("link", { name: downloadName, exact: true })).toHaveCount(0);
  });

  test("a sealed review lets the user download its Word report", async ({ page }) => {
    test.setTimeout(90_000);
    const downloadPath = `/api/proxy/v1/runs/${FIXTURE_RUN_ID}/export/docx`;
    const filename = "sealed-architecture-review.docx";
    // Deliberately not a Word document. This verifies the browser handoff; the live E2E checks the report contents.
    const body = "synthetic sealed review download witness";
    await page.route((url) => url.pathname === downloadPath, async (route) => {
      expect(route.request().method()).toBe("GET");
      await route.fulfill({
        contentType: "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        headers: { "content-disposition": `attachment; filename="${filename}"` },
        body,
      });
    });

    await page.goto(reviewDeliverablesPath(FIXTURE_RUN_ID));
    const downloadButton = page.locator("#artifacts-exports").getByRole("button", { name: downloadName, exact: true });
    await expect(downloadButton).toBeVisible({ timeout: 45_000 });
    await expect(downloadButton).toBeEnabled();

    const [download] = await Promise.all([page.waitForEvent("download"), downloadButton.click()]);
    expect(download.suggestedFilename()).toBe(filename);
    expect(await readFile(await download.path(), "utf8")).toBe(body);
  });
});
