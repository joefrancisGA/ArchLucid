import { NextRequest } from "next/server";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { fetchHealthReadyReport, fetchHealthReadySummary } from "@/lib/fetch-health-ready";
import { HEALTH_READY_PATH } from "@/lib/health-endpoint-paths";
import { resetProxyRateLimitStateForTests } from "@/lib/proxy-rate-limit";

import { GET } from "./[...path]/route";

const unhealthy = {
  status: "Unhealthy",
  entries: [{ name: "database", status: "Unhealthy" }],
};

function serveUpstream(factory: () => Response) {
  const deliveredStatuses: number[] = [];
  vi.stubGlobal("fetch", vi.fn(async (input: string, init?: RequestInit) => {
    if (input === HEALTH_READY_PATH) {
      const request = new NextRequest(`http://localhost${input}`, { headers: init?.headers });
      const response = await GET(request, { params: Promise.resolve({ path: ["health", "ready"] }) });
      deliveredStatuses.push(response.status);
      return response;
    }

    expect(input).toBe("http://localhost:5128/health/ready");
    return factory();
  }));
  return deliveredStatuses;
}

describe("health readiness through the proxy and browser reader", () => {
  beforeEach(() => {
    resetProxyRateLimitStateForTests();
    vi.stubEnv("ARCHLUCID_API_BASE_URL", "http://localhost:5128");
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.unstubAllEnvs();
  });

  it("keeps HTTP 503 while exposing just the validated unhealthy diagnostic fields", async () => {
    const statuses = serveUpstream(() => Response.json(
      { ...unhealthy, preCommitGateEnabled: false },
      { status: 503 },
    ));

    await expect(fetchHealthReadyReport()).resolves.toEqual({ httpOk: false, summary: unhealthy });
    await expect(fetchHealthReadySummary()).resolves.toBeNull();
    expect(statuses).toEqual([503, 503]);
  });

  it("does not turn a generic gateway 503 into a readiness report", async () => {
    const statuses = serveUpstream(() => Response.json(
      { status: 503, title: "Upstream temporarily unavailable" },
      { status: 503, headers: { "Content-Type": "application/problem+json" } },
    ));

    await expect(fetchHealthReadyReport()).resolves.toBeNull();
    expect(statuses).toEqual([503]);
  });

  it.each([
    ["malformed JSON", '{"status":'],
    ["healthy status", JSON.stringify({ ...unhealthy, status: "Healthy" })],
    ["invalid entries", JSON.stringify({ ...unhealthy, entries: [{ name: "database", status: 503 }] })],
    ["missing entries", JSON.stringify({ status: "Degraded" })],
  ])("rejects HTTP 503 with %s", async (_label, body) => {
    vi.stubGlobal("fetch", vi.fn(async () => new Response(body, {
      status: 503,
      headers: { "Content-Type": "application/json" },
    })));

    await expect(fetchHealthReadyReport()).resolves.toBeNull();
  });
});
