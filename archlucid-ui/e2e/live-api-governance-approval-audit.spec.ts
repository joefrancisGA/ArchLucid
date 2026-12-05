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

import { expect, test, type APIResponse } from "@playwright/test";

import { PRODUCT_LINE_COOKIE } from "@/lib/product-line/product-line-storage";
import { BFF_SESSION_COOKIE_NAME } from "@/lib/proxy/bff-session-cookie";
import type { GovernanceApprovalRequest } from "@/types/governance-workflow";

import {
  APPROVAL_AUDIT_EVENT,
  approvalAuditReceipts,
  normalizeApprovalAuditRunId,
  type ApprovalAuditRow,
} from "./helpers/approval-audit-receipt";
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

const enabled = process.env.LIVE_E2E_GOVERNANCE_APPROVAL_AUDIT === "1";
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

test.use({ trace: "off" });
test.describe("live governance approval to audit", () => {
  // Never repeat an unattended mutation against the same fixture after a browser/test failure.
  test.describe.configure({ retries: 0 });
  test.skip(!enabled, "Opt in with LIVE_E2E_GOVERNANCE_APPROVAL_AUDIT=1 and a disposable sealed fixture.");

  test("a distinct browser reviewer approves a sealed review and leaves one matching audit event", {
    tag: ["@governance-approval-audit"],
  }, async ({ page, request, baseURL }) => {
    test.setTimeout(180_000);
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
    const reviewer = await test.step("Authenticate a distinct reviewer in the browser", async () => {
      await page.goto(`${app}/auth/signin`, { waitUntil: "domcontentloaded" });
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

    const manifestVersion = await test.step("Verify the pre-existing review and its sealed record", async () => {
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
      expect(seal.manifestHash?.trim()).toBeTruthy();
      const existingApprovals = await apiRead<GovernanceApprovalRequest[]>(
        `/v1/governance/runs/${runId}/approval-requests`, "fixture approval history",
      );
      expect(existingApprovals.length, "the dedicated fixture must not have prior approval requests").toBe(0);
      return version;
    });
    console.info("approval-audit: fixture=passed");

    const marker = `approval-audit-e2e-${randomUUID()}`;
    const submitted = await test.step("Submit one approval as the fixture submitter", async () => {
      const response = await redactTransport("submit approval", () => request.post(
        `${api}/v1/governance/approval-requests`, {
          headers, maxRedirects: 0, timeout: 20_000,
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

    await test.step("Approve the exact request through the reviewer UI", async () => {
      await page.goto(`${app}/governance/approval-queue?runId=${runId}`, { waitUntil: "domcontentloaded" });
      expect(new URL(page.url()).origin).toBe(app);
      await ensureFirstSessionPurposeChooserClosed(page, 20_000);
      await expect(row.getByText("Submitted", { exact: true })).toBeVisible({ timeout: 45_000 });
      await row.getByRole("button", { name: "Approve", exact: true }).click();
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

    await test.step("Verify that the durable audit record matches the review, approval and reviewer", async () => {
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
  });
});
