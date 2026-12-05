import { constants } from "node:fs";
import { open } from "node:fs/promises";

/** Deliberately small, safe vocabulary. A path may contain credentials even without a query. */
const routeLabels = new Map<string, string>([
  ["/api/health", "/api/health"],
  ["/api/auth/bff-session", "/api/auth/bff-session"],
  ["/api/auth/me", "/api/auth/me"],
  ["/v1/tenant/trial-status", "/v1/tenant/trial-status"],
  ["/v1/auth/bootstrap/status", "/v1/auth/bootstrap/status"],
  ["/v1/governance/approval-requests", "/v1/governance/approval-requests"],
  ["/v1/audit/search", "/v1/audit/search"],
  ["/governance/approval-queue", "/governance/approval-queue"],
]);
const approvalAction = /^\/v1\/governance\/approval-requests\/[A-Za-z0-9_-]+\/approve$/;
const httpMethod = /^(GET|POST|HEAD|OPTIONS|PUT|PATCH|DELETE)$/;
const uuid = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i;
const netError = /^net::ERR_[A-Z0-9_]{1,48}$/;
const MAX_LOG_BYTES = 8 * 1024 * 1024;

type BrowserFailure = {
  readonly observedStep: string;
  readonly method: string;
  readonly route: string;
  readonly status: number | null;
  readonly transport: string | null;
  readonly correlationId: string | null;
};

export const APPROVAL_FAILURE_REPORT = "governance-approval-failure.json";

function safeRoute(path: string): string {
  const upstream = path.replace(/^\/api\/proxy(?=\/)/, "");
  return routeLabels.get(upstream) ??
    (approvalAction.test(upstream) ? "/v1/governance/approval-requests/:id/approve" : "other same-origin route");
}

/** The assertion reports booleans so an unexpected redirect cannot print raw URL values. */
export function approvalReviewNavigation(
  current: string,
  origin: string,
  queuePath: string,
  runId: string,
  approvalId: string,
) {
  const url = new URL(current);
  return {
    queue: url.origin === origin && url.pathname === queuePath,
    run: url.searchParams.get("runId")?.toLowerCase() === runId.toLowerCase(),
    request: url.searchParams.get("approvalId") === approvalId,
    approveMode: url.searchParams.get("reviewMode") === "approve",
  };
}

export function safeBrowserFailure(
  observedStep: string,
  origin: string | null,
  urlString: string,
  method: string,
  code: number | string,
  correlationHeader?: string,
): BrowserFailure | null {
  if (origin === null || !URL.canParse(urlString)) return null;
  const url = new URL(urlString);
  if (origin !== url.origin || !httpMethod.test(method) ||
    (typeof code === "number" && (!Number.isInteger(code) || code < 400 || code > 599))) return null;
  return {
    observedStep,
    method,
    route: safeRoute(url.pathname),
    status: typeof code === "number" ? code : null,
    transport: typeof code === "string" ? (netError.test(code) ? code : "network error") : null,
    correlationId: uuid.test(correlationHeader ?? "") ? correlationHeader!.toLowerCase() : null,
  };
}

/** Reconstruct an allowlisted summary rather than copying any raw API log line. */
export function matchingApiLog(log: string, failure: BrowserFailure | null) {
  if (!failure?.correlationId || failure.status === null) return null;
  for (const match of log.matchAll(/\[([a-f\d-]{36})\] HTTP ([A-Z]+) (\/\S+) responded ([45]\d\d)\b/gi)) {
    if (match[1].toLowerCase() === failure.correlationId && match[2] === failure.method &&
      Number(match[4]) === failure.status) {
      return { correlationId: failure.correlationId, method: failure.method, route: safeRoute(match[3]),
        status: failure.status };
    }
  }
  return null;
}

export async function approvalFailureReport(step: string, failure: BrowserFailure | null, apiLogPath?: string) {
  let apiLogMatch = null;
  if (failure?.correlationId && apiLogPath) {
    try {
      const file = await open(apiLogPath, constants.O_RDONLY | constants.O_NONBLOCK);
      try {
        const stats = await file.stat();
        if (stats.isFile()) {
          const size = Math.min(stats.size, MAX_LOG_BYTES);
          const tail = Buffer.alloc(size);
          const { bytesRead } = await file.read(tail, 0, size, stats.size - size);
          apiLogMatch = matchingApiLog(tail.toString("utf8", 0, bytesRead), failure);
        }
      } finally {
        await file.close();
      }
    } catch {
      // A missing log must not hide the browser assertion failure.
    }
  }
  return { failedStep: step, firstFailedBrowserRequest: failure, matchingApiLog: apiLogMatch };
}
