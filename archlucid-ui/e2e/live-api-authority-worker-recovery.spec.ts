import { readFile, rename, writeFile } from "node:fs/promises";
import { join } from "node:path";
import { expect, test } from "@playwright/test";

import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";
import { getLiveJwtTokenFromEnvSync } from "./helpers/jwt-token-provider";
import { writeJwtBrowserSession } from "./helpers/live-private-beta-access";
import { expectLiveRunDetailPageReady, openReviewDetailWorkspaceTab } from "./helpers/operator-journey";
import { submitPrivateBetaSimplifiedPilotWizard } from "./helpers/private-beta-simplified-pilot-wizard";

const exchange = process.env.LIVE_E2E_WORKER_RECOVERY_EXCHANGE;
const guid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;

test.use({ trace: "off" });
test("a browser-submitted review keeps its queued work and one graph after the Worker is killed", {
  tag: "@authority-worker-recovery",
}, async ({ page, baseURL }) => {
  test.skip(!exchange, "Run through the disposable process supervisor.");
  test.setTimeout(420_000);
  const channel = exchange!;
  const app = new URL(baseURL ?? "");
  if (app.protocol !== "http:" || app.hostname !== "127.0.0.1" || !app.port) {
    throw new Error("Worker recovery requires the disposable loopback application.");
  }

  const token = getLiveJwtTokenFromEnvSync();
  if (!token) throw new Error("Worker recovery requires a scoped fixture JWT.");
  await page.goto("/auth/signin", { waitUntil: "domcontentloaded" });
  expect(new URL(page.url()).origin).toBe(app.origin);
  await page.context().addCookies([{ name: PRODUCT_LINE_COOKIE, value: "architecture", url: app.origin }]);
  try {
    await writeJwtBrowserSession(page, token);
  } catch {
    throw new Error("Worker recovery browser session could not be established.");
  }

  const runId = await submitPrivateBetaSimplifiedPilotWizard(page, undefined, {
    name: "worker-recovery.mmd", contentType: "text/vnd.mermaid",
    content: 'flowchart LR\n  recoveryApi["Recovery API"] --> recoveryDb["Recovery database"]',
  });
  expect(runId).toMatch(guid);
  console.info("worker-recovery: browser-admission=passed");
  await writeFile(join(channel, "review-id.tmp"), runId, { flag: "wx" });
  await rename(join(channel, "review-id.tmp"), join(channel, "review-id"));

  let graphId = "";
  await expect.poll(async () => {
    try {
      const receipt = JSON.parse(await readFile(join(channel, "replacement.json"), "utf8")) as {
        runId: string; graphId: string;
      };
      if (receipt.runId.toLowerCase() !== runId.toLowerCase()) return false;
      graphId = receipt.graphId;
      return guid.test(graphId);
    } catch (error) {
      if ((error as NodeJS.ErrnoException).code === "ENOENT") return false;
      throw error;
    }
  }, { timeout: 190_000, message: "the replacement Worker must publish the SQL receipt for the same review" }).toBe(true);
  console.info("worker-recovery: durable-replacement=passed");

  await page.goto(`/architecture/reviews/${runId}`, { waitUntil: "domcontentloaded" });
  await expectLiveRunDetailPageReady(page, 45_000);
  await openReviewDetailWorkspaceTab(page, runId, "architecture");
  const stored = await page.request.get(`/api/proxy/v1/architecture/review/${runId}`, {
    headers: { "X-ArchLucid-Product-Line": "architecture" },
    maxRedirects: 0, timeout: 15_000,
  });
  expect(stored.ok(), `recovered review returned HTTP ${stored.status()}`).toBe(true);
  const { run } = await stored.json() as { run: { runId: string; graphSnapshotId: string } };
  expect(run.runId.toLowerCase()).toBe(runId.toLowerCase());
  expect(run.graphSnapshotId?.toLowerCase()).toBe(graphId.toLowerCase());
  console.info("worker-recovery: browser-result=passed");
});
