import { renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { HEALTH_READY_PATH, HEALTH_VERSION_PATH } from "@/lib/health-endpoint-paths";
import { useSystemHealthPage } from "./use-system-health-page";

vi.mock("@/lib/fetch-health-live", () => ({
  fetchHealthLive: async () => ({ ok: true, body: { status: "Healthy" } }),
}));
vi.mock("@/lib/demo-ui-env", () => ({
  isBuyerPolishedOperatorShellEnv: () => false,
  isNextPublicDemoMode: () => false,
  isOperatorExperienceFullShellEnv: () => true,
}));
vi.mock("@/lib/operator/operator-static-demo", () => ({ isStaticDemoPayloadFallbackEnabled: () => false }));
vi.mock("@/lib/proxy-fetch-registration-scope", () => ({ mergeRegistrationScopeForProxy: (init: unknown) => init }));

afterEach(() => vi.unstubAllGlobals());

describe("independent system health probes", () => {
  it("keeps healthy readiness and liveness when the version request fails", async () => {
    vi.stubGlobal("fetch", vi.fn(async (url: string) => {
      if (url === HEALTH_VERSION_PATH) throw new Error("Version service unavailable");
      expect(url).toBe(HEALTH_READY_PATH);
      return Response.json({ status: "Healthy", entries: [] });
    }));
    const { result } = renderHook(() => useSystemHealthPage());
    await waitFor(() => expect(result.current.loading).toBe(false));
    expect(result.current.liveOk).toBe(true);
    expect(result.current.ready?.status).toBe("Healthy");
    expect(result.current.readyError).toBeNull();
    expect(result.current.version).toBeNull();
  });

  it("keeps healthy liveness and the version response when readiness fails", async () => {
    vi.stubGlobal("fetch", vi.fn(async (url: string) => {
      if (url === HEALTH_READY_PATH) throw new Error("Readiness service unavailable");
      expect(url).toBe(HEALTH_VERSION_PATH);
      return Response.json({ version: "fixture-version" });
    }));
    const { result } = renderHook(() => useSystemHealthPage());
    await waitFor(() => expect(result.current.loading).toBe(false));
    expect(result.current.liveOk).toBe(true);
    expect(result.current.ready).toBeNull();
    expect(result.current.readyError).toBe("Readiness service unavailable");
    expect(result.current.version).toEqual({ version: "fixture-version" });
  });
});
