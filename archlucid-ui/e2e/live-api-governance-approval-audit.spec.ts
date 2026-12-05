/**
 * One-command disposable harness: python3 scripts/ci/run_governance_approval_audit_e2e.py
 * To run against an already-running disposable loopback API/UI and SQL catalog instead:
 * Set LIVE_E2E_GOVERNANCE_APPROVAL_AUDIT=1 and LIVE_E2E_APPROVAL_FIXTURE_RUN_ID to
 * a pre-provisioned sealed review with no prior approvals and a dev-to-test transition.
 * Supply LIVE_JWT_TOKEN (submit and audit read) and LIVE_JWT_PEER_TOKEN (approve)
 * with distinct subjects and the same explicit tenant, workspace and project claims.
 * The case retains its one approval and audit event as proof in the disposable catalog.
 * Run: npx playwright test live-api-governance-approval-audit.spec.ts --workers=1
 */
import { randomUUID } from "node:crypto";
import { readFile, writeFile } from "node:fs/promises";

import { expect, test as base, type APIResponse, type Request, type Response } from "@playwright/test";

import { OPERATOR_SCOPE_COOKIE_NAME } from "@/lib/operator/operator-scope-cookie";
import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";
import { BFF_SESSION_COOKIE_NAME } from "@/lib/proxy/bff-session-cookie";
import type { GovernanceApprovalRequest } from "@/types/governance-workflow";

import {
  APPROVAL_AUDIT_EVENT,
  approvalAuditReceipts,
  normalizeApprovalAuditRunId,
  type ApprovalAuditRow,
} from "./helpers/approval-audit-receipt";
import {
  APPROVAL_FAILURE_REPORT,
  approvalFailureReport,
  approvalReviewNavigation,
  safeBrowserFailure,
} from "./helpers/approval-audit-diagnostics";
import { GOVERNANCE_APPROVAL_QUEUE_PATH } from "@/lib/governance/governance-route-paths";
import { getLiveJwtPeerTokenFromEnvSync, getLiveJwtTokenFromEnvSync } from "./helpers/jwt-token-provider";
import { isArchitectureRunStatusCommitted, resolveLiveApiBase, type RunDetailsJson } from "./helpers/live-api-client";
import {
  fetchAuthMeViaProxy,
  fetchAuthMeWithBearer,
  readClaimValue,
  writeJwtBrowserSession,
  type LiveAuthMeProxyBody,
} from "./helpers/live-private-beta-access";
import { ensureFirstSessionPurposeChooserClosed } from "./helpers/live-seat-scope-assertions";
import { assertSealedExportIdentity, type SealedExportIdentity } from "./helpers/sealed-export-receipt";
import { ensureBuyerDeliverablesSectionExpanded } from "./helpers/operator-journey";

const enabled = process.env.LIVE_E2E_GOVERNANCE_APPROVAL_AUDIT === "1";
const exportEnabled = process.env.LIVE_E2E_GOVERNANCE_SEALED_EXPORT === "1";
const exportDeniedEnabled = process.env.LIVE_E2E_GOVERNANCE_SEALED_EXPORT_DENIED === "1";
const guid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
const emptyGuid = "00000000-0000-0000-0000-000000000000";

function fixtureGuid(value: string | null | undefined, field: string): string {
  const id = normalizeApprovalAuditRunId(value);
  if (!guid.test(id) || id === emptyGuid) {
    throw new Error(`Governance approval E2E requires a valid ${field}.`);
  }
  return id;
}

function loopbackOrigin(value: string): string {
  const url = new URL(value);
  if (!["127.0.0.1", "localhost", "[::1]"].includes(url.hostname)
    || !["http:", "https:"].includes(url.protocol)
    || url.username || url.password || url.pathname !== "/" || url.search || url.hash) {
    throw new Error("Governance approval E2E requires the disposable loopback UI and SQL/API harness.");
  }
  return url.origin;
}

function identity(me: LiveAuthMeProxyBody) {
  const claim = (type: string) => readClaimValue(me.claims, type);
  const subject = claim("sub");
  const name = me.name?.trim() || claim("name");
  if (!subject || !name) {
    throw new Error("The synthetic governance JWT must resolve to an authenticated subject and display name.");
  }
  const oid = claim("oid") ?? claim("http://schemas.microsoft.com/identity/claims/objectidentifier");
  const tid = claim("tid");
  const actorId = oid ? `jwt:${tid ? `${tid}:` : ""}${oid}` : name;
  return {
    subject, name, actorId,
    scope: {
      tenantId: fixtureGuid(claim("tenant_id"), "tenant claim"),
      workspaceId: fixtureGuid(claim("workspace_id"), "workspace claim"),
      projectId: fixtureGuid(claim("project_id"), "project claim"),
    },
  };
}

async function redactTransport<T>(stage: string, action: () => Promise<T>): Promise<T> {
  try {
    return await action();
  } catch {
    // Playwright transport errors may contain Authorization or session headers.
    throw new Error(`Governance approval E2E ${stage}: request failed.`);
  }
}

async function readJson<T>(response: APIResponse, stage: string): Promise<T> {
  expect(response.ok(), `${stage} returned HTTP ${response.status()}`).toBe(true);
  return redactTransport(stage, () => response.json() as Promise<T>);
}

type ApprovalDiagnostics = { step: <T>(title: string, run: () => Promise<T>) => Promise<T> };

const test = base.extend<{ approvalDiagnostics: ApprovalDiagnostics }>({
  approvalDiagnostics: async ({ page, baseURL }, use, testInfo) => {
    let origin: string | null = null;
    try { origin = loopbackOrigin(baseURL ?? ""); } catch { /* The test validates its own setup. */ }
    let step = "Validate the disposable fixture and identities";
    let firstFailure: ReturnType<typeof safeBrowserFailure> = null;
    const responseListener = (response: Response) => {
      if (firstFailure !== null) return;
      firstFailure = safeBrowserFailure(step, origin, response.url(), response.request().method(),
        response.status(), response.headers()["x-correlation-id"]);
    };
    const transportListener = (request: Request) => {
      if (firstFailure !== null) return;
      firstFailure = safeBrowserFailure(step, origin, request.url(), request.method(),
        request.failure()?.errorText ?? "network error");
    };
    page.on("response", responseListener);
    page.on("requestfailed", transportListener);
    try {
      await use({
        async step(title, run) {
          const parent = step;
          step = title;
          const result = await base.step(title, run);
          step = parent;
          return result;
        },
      });
    } finally {
      page.off("response", responseListener);
      page.off("requestfailed", transportListener);
      if (testInfo.status !== testInfo.expectedStatus && testInfo.status !== "skipped") {
        try {
          const report = await approvalFailureReport(step, firstFailure, process.env.LIVE_E2E_APPROVAL_API_LOG_FILE);
          const path = testInfo.outputPath(APPROVAL_FAILURE_REPORT);
          await writeFile(path, JSON.stringify(report, null, 2) + "\n", { mode: 0o600 });
          await testInfo.attach("Approval browser failure", { path, contentType: "application/json" });
        } catch {
          console.warn("Approval browser failure report could not be written.");
        }
      }
    }
  },
});

test.use({ trace: "off" });
test.describe("live governance approval to audit", () => {
  // Never repeat an unattended mutation against the same fixture after a browser/test failure.
  test.describe.configure({ retries: 0 });
  registerApprovalJourney(false);
  registerApprovalJourney(true);
  test("a sealed review below the Career floor cannot download a ZIP or record a successful export", {
    tag: "@governance-sealed-export-denied",
  }, async ({ page, request, baseURL, approvalDiagnostics: { step } }) => {
    test.skip(!exportDeniedEnabled, "Select the disposable export-denied journey.");
    test.setTimeout(180_000);
    const api = loopbackOrigin(resolveLiveApiBase());
    const app = loopbackOrigin(baseURL ?? "");
    const runId = fixtureGuid(process.env.LIVE_E2E_APPROVAL_FIXTURE_RUN_ID, "sealed fixture run ID");
    const token = getLiveJwtTokenFromEnvSync();
    if (!token) throw new Error("Supply the scoped synthetic export fixture JWT.");

    const headers = { Authorization: `Bearer ${token}`, Accept: "application/json" };
    const apiRead = async <T,>(path: string, stage: string, params?: Record<string, string>): Promise<T> =>
      readJson<T>(await redactTransport(stage, () => request.get(`${api}${path}`, {
        headers, params, maxRedirects: 0, timeout: 15_000,
      })), stage);
    const readExportAudit = async () => {
      const { items, hasMore } = await apiRead<{ items: unknown[]; hasMore?: boolean }>(
        "/v1/audit/search", "successful export audit search", { runId, eventType: "RunExported", take: "100" },
      );
      expect(hasMore ?? false).toBe(false);
      return items;
    };

    await step("Verify a sealed review with no successful export", async () => {
      const summary = await apiRead<{ run?: { goldenManifestId?: string } }>(
        `/v1/authority/reviews/${runId}/buyer-summary`, "fixture publication",
      );
      const manifestId = fixtureGuid(summary.run?.goldenManifestId, "published manifest ID");
      const seal = await apiRead<SealedExportIdentity>(
        `/v1/authority/signed-review-records/${manifestId}/summary`, "sealed fixture",
      );
      expect(fixtureGuid(seal.runId, "sealed review ID")).toBe(runId);
      expect(fixtureGuid(seal.manifestId, "sealed manifest ID")).toBe(manifestId);
      expect(seal.manifestHash).toBeTruthy();
      expect(await readExportAudit()).toEqual([]);
    });
    console.info("sealed-export-denied: fixture=passed");

    let downloads = 0;
    page.on("download", () => { downloads += 1; });
    await step("Verify the browser disables the ZIP and the same export route denies the sealed review", async () => {
      await page.goto(`${app}/api/health`, { waitUntil: "domcontentloaded" });
      await page.context().addCookies([{ name: PRODUCT_LINE_COOKIE, value: "architecture", url: app }]);
      await redactTransport("export session", () => writeJwtBrowserSession(page, token));
      const actor = identity(await redactTransport("export identity", () => fetchAuthMeViaProxy(page)));
      await page.context().addCookies([{
        name: OPERATOR_SCOPE_COOKIE_NAME, url: app, value: encodeURIComponent(JSON.stringify(actor.scope)),
      }]);
      await page.goto(`${app}/architecture/reviews/${runId}`, { waitUntil: "domcontentloaded" });
      await ensureBuyerDeliverablesSectionExpanded(page, runId);
      const zip = page.getByRole("button", { name: "Download review export (ZIP)", exact: true });
      await expect(zip).toBeVisible();
      await expect(zip).toBeDisabled();
      // Confirm the server independently using the authenticated browser's same-origin proxy.
      const response = await redactTransport("review ZIP", () => page.request.get(
        `${app}/api/proxy/v1/artifacts/runs/${runId}/export`, {
          headers: { "X-ArchLucid-Product-Line": "architecture" }, maxRedirects: 0, timeout: 30_000,
        },
      ));
      expect(response.status()).toBe(409);
      expect(response.headers()["content-type"]).toMatch(/^application\/problem\+json\b/i);
      expect(response.headers()["content-disposition"]).toBeUndefined();
      const problem = await response.json() as { type?: string; blockReasonCode?: string; detail?: string };
      expect(problem.type).toMatch(/#career-artifact-blocked$/);
      expect(problem.blockReasonCode).toBe("measurement_floor_incomplete");
      expect(problem.detail).toMatch(/below the \d+-engine measurement floor for career export/i);
      const reason = page.getByTestId("run-detail-review-export-blocked-reason");
      await expect(reason).toBeVisible();
      await expect(reason).toHaveText(`This review is sealed. ${problem.detail}`);
      await expect(page.getByTestId("run-detail-review-export-zip-finalize-not-load-failure")).toHaveCount(0);
    });
    console.info("sealed-export-denied: browser-denial=passed");

    await step("Verify no download and no durable successful export event", async () => {
      expect(await readExportAudit()).toEqual([]);
      expect(downloads).toBe(0);
    });
    console.info("sealed-export-denied: no-export-audit=passed");
  });
});

function registerApprovalJourney(withExport: boolean): void {
  const title = withExport
    ? "the downloaded review ZIP matches the approved seal and export audit"
    : "a distinct browser reviewer approves a sealed review and leaves one matching audit event";
  test(title, {
    tag: [withExport ? "@governance-sealed-export" : "@governance-approval-audit"],
  }, async ({ page, request, baseURL, approvalDiagnostics: { step } }) => {
    test.skip(withExport ? !exportEnabled : !enabled, "Select the corresponding disposable governance journey.");
    test.setTimeout(withExport ? 240_000 : 180_000);
    const api = loopbackOrigin(resolveLiveApiBase());
    const app = loopbackOrigin(baseURL ?? "");
    const runId = fixtureGuid(process.env.LIVE_E2E_APPROVAL_FIXTURE_RUN_ID, "sealed fixture run ID");
    const submitterToken = getLiveJwtTokenFromEnvSync();
    const reviewerToken = getLiveJwtPeerTokenFromEnvSync();
    if (!submitterToken || !reviewerToken || submitterToken === reviewerToken) {
      throw new Error("Supply distinct synthetic submitter and peer reviewer JWTs.");
    }

    const submitter = identity(await redactTransport("submitter identity", () =>
      fetchAuthMeWithBearer(request, submitterToken)));
    const reviewer = await step("Authenticate a distinct reviewer in the browser", async () => {
      await page.goto(`${app}/api/health`, { waitUntil: "domcontentloaded" });
      expect(new URL(page.url()).origin).toBe(app);
      await page.context().addCookies([{ name: PRODUCT_LINE_COOKIE, value: "architecture", url: app }]);
      await redactTransport("reviewer session", () => writeJwtBrowserSession(page, reviewerToken));
      const cookies = await page.context().cookies(app);
      expect(cookies.some((cookie) => cookie.name === BFF_SESSION_COOKIE_NAME && cookie.httpOnly)).toBe(true);
      const actor = identity(await redactTransport("reviewer identity", () => fetchAuthMeViaProxy(page)));
      expect(actor.subject).not.toBe(submitter.subject);
      expect(actor.actorId.toLowerCase()).not.toBe(submitter.actorId.toLowerCase());
      expect(actor.scope).toEqual(submitter.scope);
      return actor;
    });

    const headers = { Authorization: `Bearer ${submitterToken}`, Accept: "application/json" };
    const apiRead = async <T,>(path: string, stage: string, params?: Record<string, string>): Promise<T> =>
      readJson<T>(await redactTransport(stage, () => request.get(`${api}${path}`, {
        headers, params, maxRedirects: 0, timeout: 15_000,
      })), stage);

    const { manifestVersion, sealIdentity } = await step("Verify the pre-existing review and its sealed record", async () => {
      const { run } = await apiRead<RunDetailsJson>(`/v1/architecture/review/${runId}`, "fixture review");
      expect(fixtureGuid(run?.runId, "returned review ID")).toBe(runId);
      expect(isArchitectureRunStatusCommitted(run?.status), "the fixture must already be committed").toBe(true);
      const version = run?.currentManifestVersion?.trim() ?? "";
      expect(version).not.toBe("");
      const summary = await apiRead<{ run?: { goldenManifestId?: string } }>(
        `/v1/authority/reviews/${runId}/buyer-summary`, "fixture publication",
      );
      const manifestId = fixtureGuid(summary.run?.goldenManifestId, "published manifest ID");
      const seal = await apiRead<{ runId?: string; manifestId?: string; manifestHash?: string }>(
        `/v1/authority/signed-review-records/${manifestId}/summary`, "sealed manifest",
      );
      expect(fixtureGuid(seal.runId, "sealed review ID")).toBe(runId);
      expect(fixtureGuid(seal.manifestId, "sealed manifest ID")).toBe(manifestId);
      const manifestHash = seal.manifestHash?.trim() ?? "";
      expect(manifestHash).toBeTruthy();
      const existingApprovals = await apiRead<GovernanceApprovalRequest[]>(
        `/v1/governance/runs/${runId}/approval-requests`, "fixture approval history",
      );
      expect(existingApprovals.length, "the dedicated fixture must not have prior approval requests").toBe(0);
      return { manifestVersion: version, sealIdentity: { runId, manifestId, manifestHash } };
    });
    console.info("approval-audit: fixture=passed");

    const marker = `approval-audit-e2e-${randomUUID()}`;
    const submitted = await step("Submit one approval as the fixture submitter", async () => {
      const response = await redactTransport("submit approval", () => request.post(
        `${api}/v1/governance/approval-requests`, {
          headers: { ...headers, "Idempotency-Key": marker }, maxRedirects: 0, timeout: 20_000,
          data: { runId, manifestVersion, sourceEnvironment: "dev", targetEnvironment: "test", requestComment: marker },
        },
      ));
      const approval = await readJson<GovernanceApprovalRequest>(response, "submit approval");
      expect(approval).toMatchObject({ status: "Submitted", manifestVersion, requestedByActorKey: submitter.actorId });
      expect(fixtureGuid(approval.runId, "submitted review ID")).toBe(runId);
      return approval;
    });
    const approvalId = submitted.approvalRequestId ?? "";
    expect(approvalId).toMatch(/^[A-Za-z0-9_-]+$/);
    const row = page.locator(`[data-testid="governance-approval-request-row"][data-approval-request-id="${approvalId}"]`);

    await step("Approve the exact request through the reviewer UI", async () => {
      await page.goto(`${app}/governance/approval-queue?runId=${runId}`, { waitUntil: "domcontentloaded" });
      expect(new URL(page.url()).origin).toBe(app);
      await ensureFirstSessionPurposeChooserClosed(page, 20_000);
      await expect(row.getByText("Submitted", { exact: true })).toBeVisible({ timeout: 45_000 });
      await step("Open the exact approval and retain its review URL", async () => {
        await row.getByRole("button", { name: "Approve", exact: true }).click();
        await expect.poll(
          () => approvalReviewNavigation(page.url(), app, GOVERNANCE_APPROVAL_QUEUE_PATH, runId, approvalId),
          { timeout: 5_000, message: "Approve must retain the queue, review, selected request and approve mode" },
        ).toEqual({ queue: true, run: true, request: true, approveMode: true });
      });
      await row.getByLabel("Reviewed by", { exact: true }).fill(reviewer.name);
      await row.getByLabel("Review comment (optional)", { exact: true }).fill(marker);
      const approvalPath = `/api/proxy/v1/governance/approval-requests/${encodeURIComponent(approvalId)}/approve`;
      const [response] = await Promise.all([
        page.waitForResponse((candidate) => {
          const url = new URL(candidate.url());
          return url.origin === app && url.pathname === approvalPath && candidate.request().method() === "POST";
        }, { timeout: 30_000 }),
        row.getByRole("button", { name: "Submit", exact: true }).click(),
      ]);
      expect(response.ok(), `browser approval returned HTTP ${response.status()}`).toBe(true);
      const approved = await redactTransport("browser decision", () => response.json() as Promise<GovernanceApprovalRequest>);
      expect(approved).toMatchObject({
        approvalRequestId: approvalId, manifestVersion, status: "Approved",
        reviewedBy: reviewer.name, reviewedByActorKey: reviewer.actorId, reviewComment: marker,
      });
      expect(fixtureGuid(approved.runId, "approved review ID")).toBe(runId);
      await expect(row.getByText("Approved", { exact: true })).toBeVisible({ timeout: 30_000 });
      await page.reload({ waitUntil: "domcontentloaded" });
      await expect(row.getByText("Approved", { exact: true })).toBeVisible({ timeout: 30_000 });
    });
    console.info("approval-audit: browser-approval=passed");

    await step("Verify that the durable audit record matches the review, approval and reviewer", async () => {
      await expect.poll(async () => {
        const events = await apiRead<{ items: ApprovalAuditRow[]; hasMore?: boolean }>(
          "/v1/audit/search", "audit search",
          { runId, eventType: APPROVAL_AUDIT_EVENT, includeDataJson: "true", take: "100" },
        );
        expect(events.hasMore ?? false, "use a clean, dedicated fixture so the approval audit slice is complete").toBe(false);
        return approvalAuditReceipts(events.items, approvalId);
      }, { timeout: 30_000 }).toEqual([{
        runId, payloadRunId: runId, manifestVersion,
        actorId: reviewer.actorId, actorName: reviewer.name, payloadActorId: reviewer.actorId,
        reviewComment: marker, hasCorrelation: true,
      }]);
    });
    console.info("approval-audit: durable-audit=passed");

    if (withExport) {
      await step("Compare downloaded ZIP and export audit with the approved seal", async () => {
        const controlRunId = fixtureGuid(process.env.LIVE_E2E_EXPORT_CONTROL_RUN_ID, "control review ID");
        const controlToken = process.env.LIVE_E2E_EXPORT_CONTROL_TOKEN;
        expect(controlRunId).not.toBe(runId);
        if (!controlToken) throw new Error("Supply the scoped token for the second disposable review.");
        const controlHeaders = { Authorization: `Bearer ${controlToken}`, Accept: "application/json" };
        const controlRead = async <T,>(path: string): Promise<T> =>
          readJson<T>(await redactTransport("control seal", () => request.get(`${api}${path}`, {
            headers: controlHeaders, maxRedirects: 0, timeout: 15_000,
          })), "control seal");
        const controlSummary = await controlRead<{ run?: { goldenManifestId?: string } }>(
          `/v1/authority/reviews/${controlRunId}/buyer-summary`,
        );
        const controlManifestId = fixtureGuid(controlSummary.run?.goldenManifestId, "published control manifest ID");
        const control = await controlRead<SealedExportIdentity>(
          `/v1/authority/signed-review-records/${controlManifestId}/summary`,
        );
        expect(fixtureGuid(control.runId, "sealed control review ID")).toBe(controlRunId);
        expect(fixtureGuid(control.manifestId, "sealed control manifest ID")).toBe(controlManifestId);
        expect(controlManifestId).not.toBe(sealIdentity.manifestId);
        expect(control.manifestHash.toLowerCase()).not.toBe(sealIdentity.manifestHash.toLowerCase());

        await page.context().addCookies([{
          name: OPERATOR_SCOPE_COOKIE_NAME, url: app, value: encodeURIComponent(JSON.stringify(reviewer.scope)),
        }]);
        await page.goto(`${app}/architecture/reviews/${runId}`, { waitUntil: "domcontentloaded" });
        await ensureBuyerDeliverablesSectionExpanded(page, runId);
        const button = page.getByRole("button", { name: "Download review export (ZIP)", exact: true });
        await expect(button).toBeEnabled({ timeout: 40_000 });
        const exportPath = `/api/proxy/v1/artifacts/runs/${runId}/export`;
        const [download] = await Promise.all([
          page.waitForEvent("download", { timeout: 45_000 }),
          page.waitForResponse((response) => {
            const url = new URL(response.url());
            return url.origin === app && url.pathname === exportPath && response.request().method() === "GET";
          }, { timeout: 45_000 }).then((response) => {
            expect(response.ok(), `review ZIP response returned HTTP ${response.status()}`).toBe(true);
          }),
          button.click(),
        ]);
        expect(download.suggestedFilename()).toMatch(/\.zip$/i);
        const payload = await readFile(await download.path());
        assertSealedExportIdentity(payload, sealIdentity);
        expect(() => assertSealedExportIdentity(payload, control)).toThrow("different sealed review");

        await expect.poll(async () => {
          const { items, hasMore } = await apiRead<{
            items: { runId?: string; manifestId?: string }[];
            hasMore?: boolean;
          }>("/v1/audit/search", "export audit search", { runId, eventType: "RunExported", take: "100" });
          expect(hasMore ?? false, "the fresh fixture's export audit slice must be complete").toBe(false);
          return items.map((item) => [item.runId?.toLowerCase(), item.manifestId?.toLowerCase()]);
        }, { timeout: 30_000 }).toEqual([[runId, sealIdentity.manifestId]]);
      });
      console.info("approval-audit: sealed-export=passed");
    }
  });
}
