import assert from "node:assert/strict";
import { mkdtemp, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import path from "node:path";
import test from "node:test";

import {
  approvalFailureReport,
  approvalReviewNavigation,
  matchingApiLog,
  safeBrowserFailure,
} from "./approval-audit-diagnostics.ts";

const origin = "http://127.0.0.1:3000";
const queue = "/governance/approval-queue";
const id = "999157ec-d9a1-401d-94b6-f74f80fa6b16";
const otherId = "199157ec-d9a1-401d-94b6-f74f80fa6b17";
const step = "Open the exact approval and retain its review URL";

test("requires the selected approval, run, route and exact review mode", () => {
  const query = "runId=run-a&approvalId=approval-a&reviewMode=approve";
  const read = (url) => approvalReviewNavigation(url, origin, queue, "run-a", "approval-a");
  assert.deepEqual(read(`${origin}${queue}?${query}`), { queue: true, run: true, request: true, approveMode: true });
  assert.deepEqual(read(`${origin}${queue}?runId=run-a`), { queue: true, run: true, request: false, approveMode: false });
  assert.deepEqual(read(`${origin}${queue}?runId=run-b&approvalId=approval-b&reviewMode=reject`), {
    queue: true, run: false, request: false, approveMode: false,
  });
  assert.equal(read(`http://127.0.0.1:3001${queue}?${query}`).queue, false);
});

test("redacts queries, dynamic route segments, non-UUID correlation values and transport text", () => {
  const url = `${origin}/api/proxy/v1/governance/approval-requests/token-can-be-in-path/approve?token=private-query`;
  const failure = safeBrowserFailure(step, origin, url, "POST", 403, id.toUpperCase());
  assert.deepEqual(failure, {
    observedStep: step, method: "POST", route: "/v1/governance/approval-requests/:id/approve",
    status: 403, transport: null, correlationId: id,
  });
  const unknown = safeBrowserFailure(step, origin, `${origin}/secret-in-path?cookie=private-query`,
    "GET", "request for ?access_token=private-query failed", "Bearer private-header");
  assert.deepEqual(unknown, {
    observedStep: step, method: "GET", route: "other same-origin route",
    status: null, transport: "network error", correlationId: null,
  });
  assert.equal(safeBrowserFailure(step, origin, url, "GET", "net::ERR_ABORTED").transport, "net::ERR_ABORTED");
});

test("omits cross-origin traffic, malformed URLs and successful responses", () => {
  assert.equal(safeBrowserFailure(step, origin, "https://example.com/secret", "GET", 500), null);
  assert.equal(safeBrowserFailure(step, origin, "unparseable", "GET", 500), null);
  assert.equal(safeBrowserFailure(step, origin, origin + queue, "GET", 200), null);
});

test("matches only a related API request summary by UUID, method and status", () => {
  const failure = safeBrowserFailure(step, origin, `${origin}/api/proxy/v1/tenant/trial-status`, "GET", 401, id);
  const line = `[.] [INF] [${id}] HTTP GET /v1/tenant/trial-status responded 401 in 10.0 ms Authorization=Bearer private`;
  const unrelated = `[.] [INF] [${otherId}] HTTP GET /v1/tenant/trial-status responded 401 in 2.0 ms`;
  const wrongMethod = `[.] [INF] [${id}] HTTP POST /v1/tenant/trial-status responded 401 in 3.0 ms`;
  const wrongStatus = `[.] [INF] [${id}] HTTP GET /v1/tenant/trial-status responded 200 in 3.0 ms`;
  assert.equal(matchingApiLog([unrelated, wrongMethod, wrongStatus].join("\n"), failure), null);
  assert.deepEqual(matchingApiLog([unrelated, wrongMethod, wrongStatus, line].join("\n"), failure), {
    correlationId: id, method: "GET", route: "/v1/tenant/trial-status", status: 401,
  });
});

test("keeps a failed step and optional log match without publishing raw log contents", async () => {
  const dir = await mkdtemp(path.join(tmpdir(), "approval-log-"));
  try {
    const file = path.join(dir, "api.log");
    await writeFile(file, `[INF] [${id}] HTTP GET /private-path?bearer=private-token responded 403 Authorization=Bearer private`);
    const failure = safeBrowserFailure("Authenticate a distinct reviewer in the browser", origin,
      origin + "/private-path?bearer=private-token", "GET", 403, id);
    const report = await approvalFailureReport(step, failure, file);
    assert.equal(report.failedStep, step);
    assert.notEqual(report.firstFailedBrowserRequest.observedStep, report.failedStep);
    assert.equal(report.matchingApiLog.route, "other same-origin route");
    assert.doesNotMatch(JSON.stringify(report), /private|Bearer|Authorization/);
    assert.deepEqual(await approvalFailureReport(step, failure, path.join(dir, "missing.log")), {
      failedStep: step, firstFailedBrowserRequest: failure, matchingApiLog: null,
    });
  } finally {
    await rm(dir, { recursive: true, force: true });
  }
});
