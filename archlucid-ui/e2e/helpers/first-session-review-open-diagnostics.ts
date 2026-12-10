import { open, stat } from "node:fs/promises";

import type { Page } from "@playwright/test";

import {
  OPERATOR_SCOPE_COOKIE_NAME, operatorScopeHeadersFromCookiePayload, parseOperatorScopeCookieValue,
} from "@/lib/operator/operator-scope-cookie";
import { getScopeHeaders } from "@/lib/scope";

const maximumLogBytes = 256 * 1024;
const operationStates = ["Pending", "Running", "Succeeded", "Failed", "Canceled", "CancelRequested"] as const;
const guid = /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i;
const scopeNames = ["tenant", "workspace", "project"] as const;

export function describeReviewOpenScope(cookie: string | undefined, env: Partial<NodeJS.ProcessEnv>) {
  const parsed = parseOperatorScopeCookieValue(cookie);
  const headers = parsed ? operatorScopeHeadersFromCookiePayload(parsed) : getScopeHeaders();
  const matchesHarness = scopeNames.map((name) => {
    const expected = env["ARCHLUCID_PROXY_" + name.toUpperCase() + "_ID"]?.trim();
    return expected ? headers["x-" + name + "-id"]?.toLowerCase() === expected.toLowerCase() : null;
  });
  return {
    source: parsed ? "scope-cookie" : "development-default",
    matchesHarness: matchesHarness.every((value) => value !== null) ? matchesHarness.every(Boolean) : null,
  };
}

export function criticalBundleStatuses(log: string, runId: string): number[] {
  if (!guid.test(runId)) return [];
  const request = new RegExp(
    "Request finished HTTP/\\S+ GET https?://[^/\\s]+/v1/authority/reviews/" + runId
      + "/critical-page-bundle(?:\\?\\S*)? - ([1-5]\\d\\d)\\b", "gi",
  );
  return Array.from(log.matchAll(request), (match) => Number(match[1])).slice(-8);
}

async function readBundleLog(path: string, offset: number | null, runId: string) {
  if (offset === null) return { statuses: [], state: "unavailable" };
  const file = await open(path, "r");
  try {
    const { size } = await file.stat();
    if (size < offset) return { statuses: [], state: "unavailable" };
    const start = Math.max(offset, size - maximumLogBytes);
    const buffer = Buffer.alloc(size - start);
    const { bytesRead } = await file.read(buffer, 0, buffer.length, start);
    return {
      statuses: criticalBundleStatuses(buffer.subarray(0, bytesRead).toString("utf8"), runId),
      state: start > offset ? "truncated" : "read",
    };
  } finally {
    await file.close();
  }
}

export function readReviewOpenOperationState(value: unknown) {
  if (typeof value === "number" && Number.isInteger(value)) return operationStates[value] ?? null;
  return operationStates.find((state) => typeof value === "string" && state.toLowerCase() === value.toLowerCase()) ?? null;
}

/** Capture only allowlisted diagnostics from the disposable JWT/SQL harness. No payloads, IDs, or auth material. */
export async function beginFirstSessionReviewOpenDiagnostics(
  page: Page,
  appOrigin: string,
  runId: string,
  env: Partial<NodeJS.ProcessEnv> = process.env,
) {
  const path = env.LIVE_E2E_APPROVAL_API_LOG_FILE?.trim();
  if (!path || env.ARCHLUCID_PROXY_TRUST_SERVER_SCOPE_ONLY !== "true" || !guid.test(runId)) return null;

  const [scopeBeforeNavigation, offset] = await Promise.all([
    page.context().cookies(appOrigin).then((cookies) =>
      describeReviewOpenScope(cookies.find((cookie) => cookie.name === OPERATOR_SCOPE_COOKIE_NAME)?.value, env),
    ).catch(() => null),
    stat(path).then((file) => file.size).catch(() => null),
  ]);

  return async () => {
    // Read the server log before the browser probe so that its response cannot be counted as SSR traffic.
    const serverBundle = await readBundleLog(path, offset, runId).catch(() => ({ statuses: [], state: "unavailable" }));
    const get = (endpoint: string) => {
      const url = new URL(endpoint, appOrigin).toString();
      return page.request.get(url, {
        headers: { "X-ArchLucid-Product-Line": "architecture" },
        maxRedirects: 0,
        timeout: 4_000,
      });
    };

    const [operation, browserBundle] = await Promise.all([
      get("/api/proxy/v1/operations/run:" + runId).then(async (response) => {
        const body = response.ok() ? await response.json().catch(() => null) as { state?: unknown } | null : null;
        return { httpStatus: response.status(), state: readReviewOpenOperationState(body?.state) };
      }).catch(() => ({ httpStatus: null, state: null })),
      get("/api/proxy/v1/authority/reviews/" + runId + "/critical-page-bundle").then(async (response) => {
        const body = response.ok() ? await response.json().catch(() => null) as { buyerSummary?: unknown } | null : null;
        return {
          httpStatus: response.status(),
          hasBuyerSummary: response.ok() ? body?.buyerSummary != null : null,
        };
      }).catch(() => ({ httpStatus: null, hasBuyerSummary: null })),
    ]);
    return { scopeBeforeNavigation, serverBundle, operation, browserBundle };
  };
}
