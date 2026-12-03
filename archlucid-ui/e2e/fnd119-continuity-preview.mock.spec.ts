import { readFile } from "node:fs/promises";
import { expect, test, type Locator, type Page } from "@playwright/test";

import {
  FND119_BASELINE_DIAGRAM_LABEL,
  FND119_DIFFERENT_TO,
  FND119_FROM,
  FND119_MATCHING_TO,
  FND119_MODELED_OUTCOME,
  FND119_SCENARIO_LABEL,
  FND119_TARGET,
  fnd119AssessmentFixture,
} from "./fixtures/fnd119-continuity-preview";
import { FIXTURE_RUN_ID } from "./fixtures/ids";

const snapshotId = "22222222-2222-2222-2222-222222222222";

async function downloadCoverage(page: Page, panel: Locator) {
  const event = page.waitForEvent("download");
  await panel.getByRole("button", { name: "Download coverage report" }).click();
  const file = await event;
  expect(file.suggestedFilename()).toBe("operational-dependency-coverage.md");
  return readFile(await file.path(), "utf8");
}

test.describe("FND-119 continuity preview workbenches", () => {
  for (const workbench of [
    {
      title: "Architecture review",
      href: `/architecture/reviews/${FIXTURE_RUN_ID}`,
      endpoint: `/v1/runs/${FIXTURE_RUN_ID}/operational-dependency-coverage`,
      pin: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      source: "ArchitectureGraph",
      action: "IdentityGrant",
    },
    {
      title: "SecureNow drift",
      href: `/governance/infrastructure/drift?snapshotId=${snapshotId}`,
      endpoint: `/v1/infra-evidence/snapshots/${snapshotId}/operational-dependency-coverage`,
      pin: snapshotId,
      source: "AzureInventory",
      action: "SharedNetworkDependency",
    },
  ] as const) {
    test(`${workbench.title} keeps the continuity diagram and actual download bound to the assessment window`, async ({ page }) => {
      test.setTimeout(120_000);
      const matched = fnd119AssessmentFixture(workbench, FND119_MATCHING_TO);
      const baseline = fnd119AssessmentFixture(workbench, FND119_DIFFERENT_TO);
      const assessedWindows: string[] = [];

      if (workbench.source === "AzureInventory") {
        await page.route((url) => url.pathname.endsWith("/api/proxy/v1/infra-evidence/snapshots"), (route) => route.fulfill({
          json: {
            items: [{ snapshotId, subscriptionName: "FND119", capturedUtc: "2026-11-25T00:00:00Z", resourceCount: 2 }],
            totalCount: 1, page: 1, pageSize: 50, hasMore: false,
          },
        }));
      }

      await page.route((url) => url.pathname.endsWith(workbench.endpoint), async (route) => {
        expect(route.request().method()).toBe("GET");
        const query = new URL(route.request().url()).searchParams;
        if (!query.has("serviceId")) {
          await route.fulfill({ json: { targets: [FND119_TARGET], targetsTruncated: false } });
          return;
        }
        expect([...query.keys()].sort()).toEqual(["environment", "fromUtc", "serviceId", "toUtc"]);
        expect(query.get("serviceId")).toBe(FND119_TARGET.id);
        expect(query.get("environment")).toBe("staging");
        expect(query.get("fromUtc")).toBe(FND119_FROM);
        const to = query.get("toUtc") ?? "";
        expect([FND119_MATCHING_TO, FND119_DIFFERENT_TO]).toContain(to);
        assessedWindows.push(to);
        await route.fulfill({ json: to === FND119_MATCHING_TO ? matched : baseline });
      });

      await page.goto(workbench.href);
      const panel = page.getByRole("region", { name: "Operational dependency coverage" });
      await panel.getByRole("button", { name: "Load dependency coverage" }).click({ timeout: 60_000 });
      await panel.getByLabel("Service or component").selectOption(FND119_TARGET.id);
      await panel.getByLabel("Environment").fill("staging");
      await panel.getByLabel("From date (UTC)").fill("2026-11-24");
      await panel.getByLabel("Through date (UTC)").fill("2026-11-27");
      await panel.getByRole("button", { name: "Assess coverage" }).click();
      await expect(panel.getByText("Unknown", { exact: true })).toBeVisible();
      await panel.getByRole("button", { name: "Show dependency diagram" }).click();
      await expect(panel.getByText(FND119_BASELINE_DIAGRAM_LABEL, { exact: true })).toBeVisible();
      await expect(panel.getByText(FND119_SCENARIO_LABEL, { exact: true })).toBeVisible();
      await expect(panel.getByText(FND119_MODELED_OUTCOME, { exact: true })).toBeVisible();
      expect(await downloadCoverage(page, panel)).toBe(matched.assessment.reportMarkdown);

      // The original evidence only covered the first window. A wider selection has a baseline-only response.
      await panel.getByLabel("Through date (UTC)").fill("2026-11-28");
      await panel.getByRole("button", { name: "Assess coverage" }).click();
      await expect(panel.getByText("Unknown", { exact: true })).toBeVisible();
      await panel.getByRole("button", { name: "Show dependency diagram" }).click();
      await expect(panel.getByText(FND119_BASELINE_DIAGRAM_LABEL, { exact: true })).toBeVisible();
      await expect(panel.getByText(FND119_SCENARIO_LABEL, { exact: true })).toHaveCount(0);
      await expect(panel.getByText(FND119_MODELED_OUTCOME, { exact: true })).toHaveCount(0);
      expect(await downloadCoverage(page, panel)).toBe(baseline.assessment.reportMarkdown);
      expect(assessedWindows).toEqual([FND119_MATCHING_TO, FND119_DIFFERENT_TO]);
    });
  }
});
