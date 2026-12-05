import { readFile, rename, writeFile } from "node:fs/promises";
import { join } from "node:path";
import { expect, test, type Page, type Request } from "@playwright/test";

import { OPERATOR_SCOPE_COOKIE_NAME } from "@/lib/operator/operator-scope-cookie";
import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";
import { isArchitectureRequestCreateResponse } from "./helpers/architecture-request-create-response";
import { getLiveJwtTokenFromEnvSync } from "./helpers/jwt-token-provider";
import { fetchAuthMeViaProxy, readClaimValue, writeJwtBrowserSession } from "./helpers/live-private-beta-access";
import { expectLiveRunDetailPageReady } from "./helpers/operator-journey";
import { submitPrivateBetaSimplifiedPilotWizard } from "./helpers/private-beta-simplified-pilot-wizard";

const exchange = process.env.LIVE_E2E_REVIEW_RETRY_EXCHANGE;
const guid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
const sameId = (left: string | undefined, right: string): boolean =>
  left?.replaceAll("-", "").toLowerCase() === right.replaceAll("-", "").toLowerCase();
type Scenario = "recover" | "cancel" | "publish" | "restart";

async function signalSupervisor(name: string, runId: string) {
  const temporary = join(exchange!, `${name}.tmp`);
  await writeFile(temporary, runId, { flag: "wx" });
  await rename(temporary, join(exchange!, name));
}

async function waitForReceipt(name: string, runId: string) {
  let receipt: { runId?: string; manifestId?: string } | undefined;
  await expect.poll(async () => {
    try {
      receipt = JSON.parse(await readFile(join(exchange!, `${name}.json`), "utf8")) as typeof receipt;
      return sameId(receipt?.runId, runId);
    } catch (error) {
      if ((error as NodeJS.ErrnoException).code === "ENOENT") return false;
      throw error;
    }
  }, { timeout: 200_000, message: `disposable SQL should verify the ${name} state of this review` }).toBe(true);
  return receipt!;
}

test.use({ trace: "off" });
const scenarios = [
  ["recover", "the review's Re-run control recovers the original review and leaves one seal", "@authority-review-retry"],
  ["cancel", "Cancel wins before publication and stays canceled after the Worker is released", "@authority-review-retry-cancel"],
  ["publish", "publication wins a concurrent Cancel without losing the original seal", "@authority-review-retry-publish-wins"],
  ["restart", "the accepted retry survives both API and Worker restarts", "@authority-review-retry-restart"],
] as const;

for (const [scenario, title, tag] of scenarios) {
  test(title, { tag }, async ({ page, baseURL }) => {
    test.skip(!exchange, "Run through the disposable SQL fixture supervisor.");
    test.setTimeout(480_000);
    await runReviewRetry(page, baseURL, scenario);
  });
}

async function runReviewRetry(page: Page, baseURL: string | undefined, scenario: Scenario) {
  const app = new URL(baseURL ?? "");
  if (app.protocol !== "http:" || app.hostname !== "127.0.0.1" || !app.port) {
    throw new Error("Review retry requires the disposable loopback application.");
  }
  const token = getLiveJwtTokenFromEnvSync();
  if (!token) throw new Error("Review retry requires a scoped fixture JWT.");
  await page.goto("/api/health", { waitUntil: "domcontentloaded" });
  expect(new URL(page.url()).origin).toBe(app.origin);
  await page.context().addCookies([{ name: PRODUCT_LINE_COOKIE, value: "architecture", url: app.origin }]);
  await writeJwtBrowserSession(page, token).catch(() => {
    throw new Error("The review retry browser session could not be established.");
  });
  const { claims } = await fetchAuthMeViaProxy(page).catch(() => {
    throw new Error("The review retry browser's scope could not be verified.");
  });
  const scope = {
    tenantId: readClaimValue(claims, "tenant_id"),
    workspaceId: readClaimValue(claims, "workspace_id"),
    projectId: readClaimValue(claims, "project_id"),
  };
  for (const id of Object.values(scope)) expect(id).toMatch(guid);
  await page.context().addCookies([{
    name: OPERATOR_SCOPE_COOKIE_NAME, url: app.origin, value: encodeURIComponent(JSON.stringify(scope)),
  }]);

  let reviewSubmissions = 0;
  let executeRequests = 0;
  const execute = (url: URL) =>
    url.origin === app.origin && /^\/api\/proxy\/v1\/architecture\/review\/[^/]+\/execute\/async$/.test(url.pathname);
  page.on("request", (request) => {
    const url = new URL(request.url());
    if (request.method() !== "POST" || url.origin !== app.origin) return;
    if (isArchitectureRequestCreateResponse({ url: request.url(), method: request.method() })) reviewSubmissions++;
    if (execute(url)) executeRequests++;
  });
  const runId = await submitPrivateBetaSimplifiedPilotWizard(page, undefined, {
    name: "review-retry.mmd", contentType: "text/vnd.mermaid",
    content: 'flowchart LR\n  retryApi["Retry API"]\n  retryStore["Retry database"]\n  retryApi --> retryStore',
  });
  expect(runId).toMatch(guid);
  console.info("review-retry: browser-admission=passed");
  await signalSupervisor("review-id", runId);
  await waitForReceipt("failed", runId);

  await page.goto(`/architecture/reviews/${runId}`, { waitUntil: "domcontentloaded" });
  await expectLiveRunDetailPageReady(page, 40_000);
  await expect(page.getByTestId("review-package-failure-recovery")).toBeVisible({ timeout: 30_000 });
  const control = page.getByTestId("review-package-re-run-review").filter({ visible: true }).first();
  await expect(control).toBeEnabled();
  await control.click();
  const confirm = page.getByTestId("re-run-review-confirm-button");
  const [accepted] = await Promise.all([
    page.waitForResponse((response) => {
      const url = new URL(response.url());
      return execute(url) && sameId(url.pathname.split("/")[6], runId) && response.request().method() === "POST";
    }, { timeout: 30_000 }),
    confirm.click(),
  ]);
  expect(accepted.status()).toBe(202);
  expect(decodeURIComponent(accepted.headers().location ?? "")).toMatch(/\/operations\/run:/);
  expect(sameId(decodeURIComponent(accepted.headers().location ?? "").split("run:").at(-1), runId)).toBe(true);
  console.info("review-retry: browser-retry=passed");

  if (scenario === "restart") {
    await signalSupervisor("retry-accepted", runId);
    await waitForReceipt("restarted", runId);
    console.info("review-retry: api-worker-restart=passed");
  }

  const operationId = `run:${runId}`;
  const operationPath = `/api/proxy/v1/operations/${encodeURIComponent(operationId)}`;
  const readState = async () => {
    const response = await page.request.get(operationPath, {
      headers: { "X-ArchLucid-Product-Line": "architecture" }, maxRedirects: 0, timeout: 10_000,
    });
    if (!response.ok()) return `http-${response.status()}`;
    const body = await response.json() as { state?: string };
    return body.state?.toLowerCase();
  };

  if (scenario === "cancel" || scenario === "publish") {
    const operationTrigger = page.getByTestId("shell-in-flight-operations-trigger");
    await test.step("Open the in-flight review controls", async () => {
      await operationTrigger.click({ timeout: 8_000 });
    });
    console.info("review-retry: shell-opened");
    // The review route can render compact GUIDs while review creation and Location use dashed GUIDs.
    const compactOperationId = `run:${runId.replaceAll("-", "")}`;
    const row = page.getByTestId("shell-in-flight-operation-row").and(page.locator(
      `[data-operation-id="${operationId}" i], [data-operation-id="${compactOperationId}" i]`,
    ));
    await test.step("Open the exact review's Cancel confirmation", async () => {
      await row.getByTestId("shell-in-flight-operation-cancel").click({ timeout: 8_000 });
    });
    const stop = page.getByRole("alertdialog", { name: "Stop this in-flight operation?" })
      .getByRole("button", { name: "Stop operation", exact: true });
    await expect(stop).toBeEnabled({ timeout: 8_000 });
    console.info("review-retry: cancel-confirmation-visible");
    await waitForReceipt("at-publication", runId);
    console.info("review-retry: publication-hold-observed");
    const matchesCancel = (request: Request) => {
      const url = new URL(request.url());
      const match = decodeURIComponent(url.pathname).match(/^\/api\/proxy\/v1\/operations\/run:([^/]+)\/cancel$/i);
      return url.origin === app.origin && request.method() === "POST" && sameId(match?.[1], runId);
    };
    const [request, canceled] = await Promise.all([
      page.waitForRequest(matchesCancel, { timeout: 10_000 }).then(async (outgoing) => {
        await signalSupervisor("cancel-sent", runId);
        console.info("review-retry: cancel-request=passed");
        return outgoing;
      }),
      page.waitForResponse((response) => matchesCancel(response.request()), { timeout: 45_000 }),
      stop.click({ timeout: 8_000 }),
    ]);
    expect(canceled.request()).toBe(request);
    console.info("review-retry: cancel-response-http=" + canceled.status());

    if (scenario === "cancel") {
      expect(canceled.status()).toBe(200);
      expect((await canceled.json() as { state?: string }).state?.toLowerCase()).toBe("canceled");
      console.info("review-retry: browser-cancel=passed");
      await waitForReceipt("canceled", runId);
      await page.reload({ waitUntil: "domcontentloaded" });
      await expectLiveRunDetailPageReady(page, 40_000);
      await expect.poll(readState, { timeout: 20_000 }).toBe("canceled");
      await expect(page.getByText(/^Review canceled[.] Your submitted intake/).filter({ visible: true }).first()).toBeVisible();
      expect(reviewSubmissions, "One review should have been submitted").toBe(1);
      expect(executeRequests, "Cancel must not submit another retry").toBe(1);
      console.info("review-retry: durable-cancellation=passed");
      return;
    }

    expect(canceled.status()).toBe(409);
    expect((await canceled.json() as { detail?: string }).detail).toMatch(/already terminal/i);
    await expect(page.getByText("Review finished before it could be canceled", { exact: true })).toBeVisible();
    await expect(page.getByRole("button", { name: "Open review", exact: true })).toBeVisible();
    console.info("review-retry: cancel-conflict=passed");
  }

  const { manifestId } = await waitForReceipt("recovered", runId);
  expect(manifestId).toMatch(guid);
  const sealed = await page.request.get(`/api/proxy/v1/authority/signed-review-records/${manifestId}/summary`, {
    headers: { "X-ArchLucid-Product-Line": "architecture" }, maxRedirects: 0, timeout: 15_000,
  });
  expect(sealed.status()).toBe(200);
  const identity = await sealed.json() as { runId: string; manifestId: string; manifestHash: string };
  expect(sameId(identity.runId, runId)).toBe(true);
  expect(sameId(identity.manifestId, manifestId!)).toBe(true);
  expect(identity.manifestHash).toBeTruthy();
  await page.reload({ waitUntil: "domcontentloaded" });
  await expectLiveRunDetailPageReady(page, 40_000);
  await expect(page.getByTestId("review-package-failure-recovery")).toHaveCount(0);
  if (scenario === "publish" || scenario === "restart") {
    await expect.poll(readState, { timeout: 20_000 }).toBe("succeeded");
  }
  expect(reviewSubmissions, "retry must not submit a new review").toBe(1);
  expect(executeRequests, "one click must request exactly one execution").toBe(1);
  console.info("review-retry: durable-recovery=passed");
}
