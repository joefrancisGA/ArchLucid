import { readFile } from "node:fs/promises";

import { expect, test } from "@playwright/test";

import { FIXTURE_MANIFEST_ID } from "./fixtures/ids";
import {
  FND110_ASSESSMENT_CORRECTION_RUN_ID,
  FND110_DESCRIPTOR_SHA256,
  fixtureFnd110AssessmentCorrectionStatusView,
} from "./fixtures/fnd110-assessment-correction";
import { registerOperatorJourneyApiRoutes } from "./helpers/register-operator-api-routes";

test("Sealed manifest detail auto-loads OriginalSealed assessment correction panel @fnd110-sealed-manifest", async ({
  page,
}) => {
  test.setTimeout(90_000);

  const statusPath = `/api/proxy/v1/operator/assessment-corrections/${FND110_ASSESSMENT_CORRECTION_RUN_ID}`;

  await registerOperatorJourneyApiRoutes(page, {
    manifestSummary: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: {
        manifestId: FIXTURE_MANIFEST_ID,
        runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
        manifestHash: FND110_DESCRIPTOR_SHA256,
        createdUtc: "2026-01-01T00:00:00Z",
        ruleSetId: "pack",
        ruleSetVersion: "1",
        decisionCount: 1,
        warningCount: 0,
        unresolvedIssueCount: 0,
        status: "Committed",
      },
    },
    artifactList: { manifestId: FIXTURE_MANIFEST_ID, body: [] },
  });

  await page.route((url) => url.pathname.startsWith(statusPath), async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureFnd110AssessmentCorrectionStatusView() });
  });

  await page.goto(`/governance/sealed-records/${FIXTURE_MANIFEST_ID}`);

  await expect(page.getByTestId("assessment-correction-status-result")).toBeVisible({ timeout: 60_000 });
  await expect(page.getByText(/Original sealed assessment remains authoritative/i)).toBeVisible();

  const downloadPromise = page.waitForEvent("download");
  await page.getByTestId("assessment-correction-status-download").click();
  const download = await downloadPromise;
  expect(download.suggestedFilename()).toBe("assessment-correction-status.txt");
  const exportBody = await readFile(await download.path(), "utf8");
  expect(exportBody).toContain("Original sealed assessment remains authoritative");
  expect(exportBody.toLowerCase()).toContain("originalsealed");
});

test("Sealed records list and manifest detail share assessment correction run pin @fnd110-sealed-manifest-list-detail", async ({
  page,
}) => {
  test.setTimeout(90_000);

  const statusPath = `/api/proxy/v1/operator/assessment-corrections/${FND110_ASSESSMENT_CORRECTION_RUN_ID}`;
  const summaryBody = {
    manifestId: FIXTURE_MANIFEST_ID,
    runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
    manifestHash: FND110_DESCRIPTOR_SHA256,
    createdUtc: "2026-01-01T00:00:00Z",
    ruleSetId: "pack",
    ruleSetVersion: "1",
    decisionCount: 1,
    warningCount: 0,
    unresolvedIssueCount: 0,
    status: "Committed",
  };

  await page.route("**/api/proxy/v1/authority/signed-review-records**", async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    const url = route.request().url();
    if (url.includes(`/summary`)) {
      await route.fulfill({ json: summaryBody });
      return;
    }

    await route.fulfill({
      json: {
        items: [{
          manifestId: FIXTURE_MANIFEST_ID,
          runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
          manifestHash: FND110_DESCRIPTOR_SHA256,
          createdUtc: summaryBody.createdUtc,
          ruleSetId: summaryBody.ruleSetId,
          ruleSetVersion: summaryBody.ruleSetVersion,
          decisionCount: summaryBody.decisionCount,
          warningCount: summaryBody.warningCount,
          unresolvedIssueCount: summaryBody.unresolvedIssueCount,
          status: summaryBody.status,
        }],
        totalCount: 1,
        page: 1,
        pageSize: 25,
        hasMore: false,
      },
    });
  });

  await page.route((url) => url.pathname.startsWith(statusPath), async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureFnd110AssessmentCorrectionStatusView() });
  });

  await page.goto("/governance/sealed-records");
  await expect(page.getByTestId("signed-records-list-table")).toBeVisible({ timeout: 60_000 });
  await page.getByTestId(`signed-record-open-${FND110_ASSESSMENT_CORRECTION_RUN_ID}`).click();

  await expect(page).toHaveURL(new RegExp(`/governance/sealed-records/${FIXTURE_MANIFEST_ID}`));
  await expect(page.getByTestId("assessment-correction-status-result")).toBeVisible({ timeout: 60_000 });
  await expect(page.getByText(FND110_ASSESSMENT_CORRECTION_RUN_ID)).toBeVisible();

  const downloadPromise = page.waitForEvent("download");
  await page.getByTestId("assessment-correction-status-download").click();
  const download = await downloadPromise;
  expect(download.suggestedFilename()).toBe("assessment-correction-status.txt");
  const exportBody = await readFile(await download.path(), "utf8");
  expect(exportBody).toContain("Original sealed assessment remains authoritative");
  expect(exportBody.toLowerCase()).toContain("originalsealed");
});