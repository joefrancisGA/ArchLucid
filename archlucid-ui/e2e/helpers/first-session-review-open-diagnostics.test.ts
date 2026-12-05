import { appendFile, mkdtemp, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";

import type { Page } from "@playwright/test";
import { describe, expect, it, vi } from "vitest";

import { OPERATOR_SCOPE_COOKIE_NAME, serializeOperatorScopeCookiePayload } from "@/lib/operator/operator-scope-cookie";

import {
  beginFirstSessionReviewOpenDiagnostics, criticalBundleStatuses, describeReviewOpenScope, readReviewOpenOperationState,
} from "./first-session-review-open-diagnostics";

const runId = "a4b26797-9f32-4d5d-a556-8258da38275d";
const anotherRun = "da71d230-b552-4333-893f-79b242f5e16a";
const origin = "http://127.0.0.1:3000";
const scope = { tenantId: "test-tenant", workspaceId: "test-workspace", projectId: "test-project" };
const env = {
  ARCHLUCID_PROXY_TRUST_SERVER_SCOPE_ONLY: "true",
  ARCHLUCID_PROXY_TENANT_ID: scope.tenantId,
  ARCHLUCID_PROXY_WORKSPACE_ID: scope.workspaceId,
  ARCHLUCID_PROXY_PROJECT_ID: scope.projectId,
};
const logLine = (id: string, status: number, resource = "critical-page-bundle") =>
  "Request finished HTTP/1.1 GET http://127.0.0.1:5128/v1/authority/reviews/" + id + "/" + resource
    + " - " + status + " null application/json 2ms\n";

describe("first signed-in review-open diagnostics", () => {
  it("matches exact review bundle statuses, ignoring events and other reviews", () => {
    expect(criticalBundleStatuses(logLine(runId, 403) + logLine(anotherRun, 404)
      + logLine(runId, 404, "events") + logLine(runId, 200), runId)).toEqual([403, 200]);
    expect(criticalBundleStatuses(logLine(runId, 403), ".*")).toEqual([]);
  });

  it("reports the pre-navigation scope source and equality without including scope IDs", () => {
    expect(describeReviewOpenScope(undefined, env)).toEqual({ source: "development-default", matchesHarness: false });
    expect(describeReviewOpenScope(serializeOperatorScopeCookiePayload(scope), env)).toEqual({
      source: "scope-cookie", matchesHarness: true,
    });
    expect(describeReviewOpenScope(undefined, {})).toEqual({ source: "development-default", matchesHarness: null });
  });

  it("only admits defined operation states into the receipt", () => {
    expect(readReviewOpenOperationState(1)).toBe("Running");
    expect(readReviewOpenOperationState("succeeded")).toBe("Succeeded");
    expect(readReviewOpenOperationState("a raw API error")).toBeNull();
    expect(readReviewOpenOperationState(42)).toBeNull();
  });

  it("does nothing outside the opt-in targeted harness", async () => {
    const context = vi.fn();
    const page = { context } as unknown as Page;
    await expect(beginFirstSessionReviewOpenDiagnostics(page, origin, runId, {})).resolves.toBeNull();
    expect(context).not.toHaveBeenCalled();
  });

  it("collects only current-navigation server statuses before making browser probes", async () => {
    const directory = await mkdtemp(join(tmpdir(), "review-open-diagnostic-"));
    const path = join(directory, "api.log");
    try {
      await writeFile(path, logLine(runId, 404));
      const get = vi.fn(async (endpoint: string) => {
        const state = endpoint.includes("/operations/") ? { state: "Running", secret: "do-not-print" }
          : { buyerSummary: { content: "do-not-print" } };
        if (!endpoint.includes("/operations/")) await appendFile(path, logLine(runId, 200));
        return { ok: () => true, status: () => 200, json: async () => state };
      });
      const cookies = vi.fn(async () => [{
        name: OPERATOR_SCOPE_COOKIE_NAME, value: serializeOperatorScopeCookiePayload(scope),
      }]);
      const page = { context: () => ({ cookies }), request: { get } } as unknown as Page;
      const collect = await beginFirstSessionReviewOpenDiagnostics(page, origin, runId, {
        ...env, LIVE_E2E_APPROVAL_API_LOG_FILE: path,
      });
      expect(collect).not.toBeNull();
      await appendFile(path, logLine(runId, 403));
      expect(await collect!()).toEqual({
        scopeBeforeNavigation: { source: "scope-cookie", matchesHarness: true },
        serverBundle: { statuses: [403], state: "read" },
        operation: { httpStatus: 200, state: "Running" },
        browserBundle: { httpStatus: 200, hasBuyerSummary: true },
      });
      expect(get).toHaveBeenCalledTimes(2);
    } finally {
      await rm(directory, { recursive: true, force: true });
    }
  });
});
