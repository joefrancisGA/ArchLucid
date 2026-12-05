import { readFile, rename, writeFile } from "node:fs/promises";
import { join } from "node:path";
import { expect, test } from "@playwright/test";

import { OPERATOR_SCOPE_COOKIE_NAME } from "@/lib/operator/operator-scope-cookie";
import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";
import { isArchitectureRequestCreateResponse } from "./helpers/architecture-request-create-response";
import { getLiveJwtTokenFromEnvSync } from "./helpers/jwt-token-provider";
import { fetchAuthMeViaProxy, readClaimValue, writeJwtBrowserSession } from "./helpers/live-private-beta-access";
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
  await page.goto("/api/health", { waitUntil: "domcontentloaded" });
  expect(new URL(page.url()).origin).toBe(app.origin);
  await page.context().addCookies([{ name: PRODUCT_LINE_COOKIE, value: "architecture", url: app.origin }]);
  try {
    await writeJwtBrowserSession(page, token);
  } catch {
    throw new Error("Worker recovery browser session could not be established.");
  }

  let reviewSubmissions = 0;
  page.on("request", (request) => {
    const url = request.url();
    if (new URL(url).origin === app.origin && isArchitectureRequestCreateResponse({ url, method: request.method() })) {
      reviewSubmissions += 1;
    }
  });
  const runId = await submitPrivateBetaSimplifiedPilotWizard(page, undefined, {
    name: "worker-recovery.mmd", contentType: "text/vnd.mermaid",
    content: 'flowchart LR\n  recoveryApi["Recovery API"]\n  recoveryDb["Recovery database"]\n  recoveryApi --> recoveryDb',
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

  // The RSC reads the selected workspace from the scope cookie. The JWT-backed
  // proxy scope alone does not change SSR's development scope defaults.
  const { claims } = await fetchAuthMeViaProxy(page);
  const scope = {
    tenantId: readClaimValue(claims, "tenant_id"),
    workspaceId: readClaimValue(claims, "workspace_id"),
    projectId: readClaimValue(claims, "project_id"),
  };
  for (const id of Object.values(scope)) expect(id).toMatch(guid);
  await page.context().addCookies([{
    name: OPERATOR_SCOPE_COOKIE_NAME, url: app.origin, value: encodeURIComponent(JSON.stringify(scope)),
  }]);
  const stored = await page.request.get(`/api/proxy/v1/runs/${runId}`, {
    headers: { "X-ArchLucid-Product-Line": "architecture" },
    maxRedirects: 0, timeout: 15_000,
  });
  expect(stored.ok(), `recovered review returned HTTP ${stored.status()}`).toBe(true);
  const { run } = await stored.json() as { run: { runId: string; graphSnapshotId: string } };
  expect(run.runId.toLowerCase()).toBe(runId.toLowerCase());
  expect(run.graphSnapshotId?.toLowerCase()).toBe(graphId.toLowerCase());

  await page.goto(`/architecture/reviews/${runId}`, { waitUntil: "domcontentloaded" });
  await expectLiveRunDetailPageReady(page, 45_000);
  await openReviewDetailWorkspaceTab(page, runId, "architecture");
  await page.reload({ waitUntil: "domcontentloaded" });
  await expectLiveRunDetailPageReady(page, 45_000);
  await openReviewDetailWorkspaceTab(page, runId, "architecture");
  const graph = page.getByTestId("graph-operator-workspace");
  await expect(graph.getByRole("button", { name: /^Recovery API\b/ })).toBeVisible({ timeout: 45_000 });
  await expect(graph.getByRole("button", { name: /^Recovery database\b/ })).toBeVisible();
  const reviewStatus = page.locator("dt").filter({ hasText: /^Review status$/ })
    .locator("xpath=following-sibling::dd[1]");
  await expect(reviewStatus).toBeVisible();
  // Simulator can finish analysis without earning a sealed Career record.
  await expect(reviewStatus).toHaveText(
    /^(Review complete|Practice complete|Sealed record blocked — not complete|Awaiting decision|Finalized|Approved)\b/,
  );
  expect(reviewSubmissions, "reloading the recovered review must not resubmit it").toBe(1);
  console.info("worker-recovery: browser-result=passed");
});
