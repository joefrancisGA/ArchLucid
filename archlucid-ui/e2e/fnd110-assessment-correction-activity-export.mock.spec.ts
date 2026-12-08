import { readFile } from "node:fs/promises";

import { expect, test } from "@playwright/test";

import { FIXTURE_MANIFEST_ID } from "./fixtures/ids";
import {
  FND110_ASSESSMENT_CORRECTION_RUN_ID,
  fixtureFnd110AssessmentCorrectionManifestSummary,
  fixtureFnd110AssessmentCorrectionRunDetail,
  fixtureFnd110AssessmentCorrectionStatusView,
} from "./fixtures/fnd110-assessment-correction";
import { registerOperatorJourneyApiRoutes } from "./helpers/register-operator-api-routes";

test("FND-110 Activity tab loads assessment correction panel from export deep link @fnd110-activity-export", async ({
  page,
}) => {
  test.setTimeout(90_000);

  const statusPath = `/api/proxy/v1/operator/assessment-corrections/${FND110_ASSESSMENT_CORRECTION_RUN_ID}`;

  await registerOperatorJourneyApiRoutes(page, {
    runDetail: {
      runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
      body: fixtureFnd110AssessmentCorrectionRunDetail(),
    },
    manifestSummary: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: fixtureFnd110AssessmentCorrectionManifestSummary(),
    },
    artifactList: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: [],
    },
  });

  await page.route((url) => url.pathname.startsWith(statusPath), async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureFnd110AssessmentCorrectionStatusView() });
  });

  const downloadPromise = page.waitForEvent("download");

  await page.goto(
    `/architecture/reviews/${FND110_ASSESSMENT_CORRECTION_RUN_ID}?reviewTab=activity&assessmentCorrectionExport=1#run-detail-assessment-correction-status`,
  );

  const panel = page.getByTestId("run-detail-assessment-correction-panel");
  await expect(panel).toBeVisible({ timeout: 60_000 });
  await expect(page.getByRole("heading", { name: "Assessment correction status" })).toBeVisible();
  await expect(page.getByTestId("run-detail-assessment-correction-export-affordance")).toBeVisible();
  await expect(page.getByText(/Original sealed assessment remains authoritative/i)).toBeVisible();

  const download = await downloadPromise;
  expect(download.suggestedFilename()).toBe("assessment-correction-status.txt");
  const exportBody = await readFile(await download.path(), "utf8");
  expect(exportBody).toContain("Original sealed assessment remains authoritative");
  expect(exportBody.toLowerCase()).toContain("originalsealed");
});

test("FND-110 Evidence tab downloads assessment correction status @fnd110-evidence-correction-export @fnd110-deliverables-correction-export", async ({
  page,
}) => {
  test.setTimeout(90_000);

  const statusPath = `/api/proxy/v1/operator/assessment-corrections/${FND110_ASSESSMENT_CORRECTION_RUN_ID}`;

  await registerOperatorJourneyApiRoutes(page, {
    runDetail: {
      runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
      body: fixtureFnd110AssessmentCorrectionRunDetail(),
    },
    manifestSummary: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: fixtureFnd110AssessmentCorrectionManifestSummary(),
    },
    artifactList: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: [],
    },
  });

  await page.route((url) => url.pathname.startsWith(statusPath), async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureFnd110AssessmentCorrectionStatusView() });
  });

  await page.goto(
    `/architecture/reviews/${FND110_ASSESSMENT_CORRECTION_RUN_ID}?reviewTab=evidence`,
  );

  await expect(page.getByTestId("run-detail-assessment-correction-export-affordance")).toBeVisible({
    timeout: 60_000,
  });

  const downloadPromise = page.waitForEvent("download");
  await page.getByTestId("run-detail-assessment-correction-export-link").click();
  const download = await downloadPromise;
  expect(download.suggestedFilename()).toBe("assessment-correction-status.txt");
  const exportBody = await readFile(await download.path(), "utf8");
  expect(exportBody).toContain("Original sealed assessment remains authoritative");
});

test("FND-110 Overview tab auto-loads assessment correction panel when sealed pins validate @fnd110-overview-correction-strip", async ({
  page,
}) => {
  test.setTimeout(90_000);

  const statusPath = `/api/proxy/v1/operator/assessment-corrections/${FND110_ASSESSMENT_CORRECTION_RUN_ID}`;

  await registerOperatorJourneyApiRoutes(page, {
    runDetail: {
      runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
      body: fixtureFnd110AssessmentCorrectionRunDetail(),
    },
    manifestSummary: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: fixtureFnd110AssessmentCorrectionManifestSummary(),
    },
    artifactList: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: [],
    },
  });

  await page.route((url) => url.pathname.startsWith(statusPath), async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureFnd110AssessmentCorrectionStatusView() });
  });

  await page.goto(`/architecture/reviews/${FND110_ASSESSMENT_CORRECTION_RUN_ID}?reviewTab=overview`);

  const panel = page.getByTestId("run-detail-assessment-correction-panel");
  await expect(panel).toBeVisible({ timeout: 60_000 });
  await expect(page.getByTestId("assessment-correction-status-result")).toBeVisible({ timeout: 60_000 });
  await expect(page.getByText(/Original sealed assessment remains authoritative/i)).toBeVisible();
  await expect(page.getByTestId("run-detail-assessment-correction-export-affordance")).toBeVisible();
});

test("FND-110 Governance tab downloads assessment correction status @fnd110-governance-correction-export", async ({
  page,
}) => {
  test.setTimeout(90_000);

  const statusPath = `/api/proxy/v1/operator/assessment-corrections/${FND110_ASSESSMENT_CORRECTION_RUN_ID}`;

  await registerOperatorJourneyApiRoutes(page, {
    runDetail: {
      runId: FND110_ASSESSMENT_CORRECTION_RUN_ID,
      body: fixtureFnd110AssessmentCorrectionRunDetail(),
    },
    manifestSummary: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: fixtureFnd110AssessmentCorrectionManifestSummary(),
    },
    artifactList: {
      manifestId: FIXTURE_MANIFEST_ID,
      body: [],
    },
  });

  await page.route((url) => url.pathname.startsWith(statusPath), async (route) => {
    if (route.request().method() !== "GET") {
      await route.fallback();
      return;
    }

    await route.fulfill({ json: fixtureFnd110AssessmentCorrectionStatusView() });
  });

  const downloadPromise = page.waitForEvent("download");

  await page.goto(
    `/architecture/reviews/${FND110_ASSESSMENT_CORRECTION_RUN_ID}?reviewTab=policies`,
  );

  await expect(page.getByTestId("run-detail-assessment-correction-export-affordance")).toBeVisible({
    timeout: 60_000,
  });

  await page.getByTestId("run-detail-assessment-correction-export-link").click();
  const download = await downloadPromise;
  expect(download.suggestedFilename()).toBe("assessment-correction-status.txt");
  const exportBody = await readFile(await download.path(), "utf8");
  expect(exportBody).toContain("Original sealed assessment remains authoritative");
});