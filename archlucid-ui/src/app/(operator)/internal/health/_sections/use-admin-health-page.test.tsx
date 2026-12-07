import { act, renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import {
  ADMIN_HEALTH_CONFIG_LINT_PATH,
  ADMIN_HEALTH_CONFIGURATION_HEALTH_PATH,
  ADMIN_HEALTH_DIAGNOSTICS_PATH,
  ADMIN_HEALTH_OPERATOR_RATES_PATH,
  ADMIN_HEALTH_READY_PATH,
  ADMIN_HEALTH_VERSION_PATH,
} from "./admin-health-constants";
import { useAdminHealthPage } from "./use-admin-health-page";

const healthyProbes: Record<string, unknown> = {
  [ADMIN_HEALTH_READY_PATH]: { status: "Healthy", entries: [] },
  [ADMIN_HEALTH_VERSION_PATH]: { commitSha: "abc123" },
  [ADMIN_HEALTH_DIAGNOSTICS_PATH]: { entries: [] },
  [ADMIN_HEALTH_OPERATOR_RATES_PATH]: { firstSessionCompletedTotal: 3 },
  [ADMIN_HEALTH_CONFIG_LINT_PATH]: { hostingEnvironmentName: "Staging" },
  [ADMIN_HEALTH_CONFIGURATION_HEALTH_PATH]: { checks: [{ name: "settings", status: "Healthy" }] },
};

function installFetch() {
  const fetchProbe = vi.fn(async (path: string) => Response.json(healthyProbes[path]));
  vi.stubGlobal("fetch", fetchProbe);
  return fetchProbe;
}

afterEach(() => vi.unstubAllGlobals());

describe("useAdminHealthPage probe failure isolation", () => {
  it("keeps a gateway 503 unavailable and does not suppress successful probes", async () => {
    const fetchProbe = installFetch();
    fetchProbe.mockImplementation(async (path) => {
      if (path === ADMIN_HEALTH_READY_PATH) {
        return Response.json({ status: 503, title: "Gateway unavailable" }, { status: 503 });
      }
      return Response.json(healthyProbes[path]);
    });
    const { result } = renderHook(() => useAdminHealthPage({ demo: false }));
    await waitFor(() => expect(result.current.loading).toBe(false));

    expect(result.current.ready).toBeNull();
    expect(result.current.readyError).toBe("Readiness check failed (HTTP 503).");
    expect(result.current.configurationHealth?.checks?.[0]?.name).toBe("settings");
  });

  it("keeps malformed readiness JSON isolated from other probes", async () => {
    const fetchProbe = installFetch();
    fetchProbe.mockImplementation(async (path) => path === ADMIN_HEALTH_READY_PATH
      ? new Response("{", { status: 503, headers: { "Content-Type": "application/json" } })
      : Response.json(healthyProbes[path]));
    const { result } = renderHook(() => useAdminHealthPage({ demo: false }));
    await waitFor(() => expect(result.current.loading).toBe(false));
    expect(result.current.ready).toBeNull();
    expect(result.current.readyError).toBe("Readiness check failed (HTTP 503).");
    expect(result.current.configurationHealth?.checks?.[0]?.name).toBe("settings");
  });

  it("recognizes a 503 readiness report only on the readiness probe", async () => {
    const fetchProbe = installFetch();
    const report = { status: "Unhealthy", entries: [{ name: "database", status: "Unhealthy" }] };
    fetchProbe.mockImplementation(async (path) => {
      if (path === ADMIN_HEALTH_READY_PATH || path === ADMIN_HEALTH_DIAGNOSTICS_PATH) {
        return Response.json(report, { status: 503 });
      }
      return Response.json(healthyProbes[path]);
    });
    const { result } = renderHook(() => useAdminHealthPage({ demo: false }));
    await waitFor(() => expect(result.current.loading).toBe(false));

    expect(result.current.ready).toEqual(report);
    expect(result.current.readyError).toBeNull();
    expect(result.current.circuitNote).toBe("Full health report unavailable (HTTP 503).");
  });

  it("preserves readiness and later probes if diagnostics cannot be reached", async () => {
    const fetchProbe = installFetch();
    fetchProbe.mockImplementation(async (path) => {
      if (path === ADMIN_HEALTH_DIAGNOSTICS_PATH) {
        throw new TypeError("Failed to fetch");
      }
      return Response.json(healthyProbes[path]);
    });
    const { result } = renderHook(() => useAdminHealthPage({ demo: false }));
    await waitFor(() => expect(result.current.loading).toBe(false));

    expect(result.current.ready?.status).toBe("Healthy");
    expect(result.current.readyError).toBeNull();
    expect(result.current.circuitNote).toBe("Full health report unavailable (request failed).");
    expect(result.current.rates?.firstSessionCompletedTotal).toBe(3);
    expect(result.current.configurationHealth?.checks?.[0]?.name).toBe("settings");
  });

  it("clears stale section data and still refreshes other probes after an unreadable response", async () => {
    const fetchProbe = installFetch();
    const { result } = renderHook(() => useAdminHealthPage({ demo: false }));
    await waitFor(() => expect(result.current.configLint?.hostingEnvironmentName).toBe("Staging"));

    fetchProbe.mockImplementation(async (path) => {
      if (path === ADMIN_HEALTH_CONFIG_LINT_PATH) {
        return new Response("invalid JSON", { status: 200 });
      }
      if (path === ADMIN_HEALTH_CONFIGURATION_HEALTH_PATH) {
        return Response.json({ checks: [{ name: "new settings", status: "Healthy" }] });
      }
      return Response.json(healthyProbes[path]);
    });
    await act(() => result.current.refresh());

    expect(result.current.configLint).toBeNull();
    expect(result.current.configLintNote).toBe("Config lint unavailable (unreadable response).");
    expect(result.current.readyError).toBeNull();
    expect(result.current.configurationHealth?.checks?.[0]?.name).toBe("new settings");
  });
});
