import { NextRequest } from "next/server";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { BFF_SESSION_COOKIE_NAME, createBffSessionCookieValue } from "@/lib/proxy/bff-session-cookie";
import { BFF_CSRF_HEADER } from "@/lib/proxy/bff-session-constants";
import { handleRateLimitedForward } from "@/lib/proxy/proxy-forward";

const PATH = "v1/infra-evidence/azure-inventory/baselines";
const HEADER = "SecureNow-Posture-Projection";
const PROJECTION = "C".repeat(64);
const BODY = { snapshotId: "eec9963b-bd97-41e7-b4f6-01e19b5184ef", baselineKind: 2 };
const BASELINE_ID = "cc2977a4-9e15-4ab5-9625-fe5d032e7485";

function forward(headers: Record<string, string>) {
  return handleRateLimitedForward(new NextRequest(`http://localhost:3000/api/proxy/${PATH}`, {
    method: "POST",
    headers: { "content-type": "application/json", [HEADER]: PROJECTION, ...headers },
    body: JSON.stringify(BODY),
  }), { params: Promise.resolve({ path: PATH.split("/") }) }, "POST");
}

describe("mounted BFF request for posture baseline adoption", () => {
  beforeEach(() => {
    vi.stubEnv("ARCHLUCID_API_BASE_URL", "http://127.0.0.1:5000");
    vi.stubEnv("ARCHLUCID_PROXY_BEARER_TOKEN", "shared-test-bearer");
    vi.stubEnv("ARCHLUCID_API_KEY", "shared-test-key");
    vi.stubEnv("ARCHLUCID_BFF_SESSION_SIGNING_SECRET", undefined);
  });

  afterEach(() => {
    vi.unstubAllEnvs();
    vi.unstubAllGlobals();
  });

  it("forwards a signed-in participant, the projection and the actor-free payload together", async () => {
    const fetchUpstream = vi.fn<typeof fetch>(async () => Response.json({ succeeded: true, baselineId: BASELINE_ID }));
    vi.stubGlobal("fetch", fetchUpstream);

    const result = await forward({ Authorization: "Bearer operator-token" });

    expect(result.status).toBe(200);
    expect(await result.json()).toEqual({ succeeded: true, baselineId: BASELINE_ID });
    expect(fetchUpstream).toHaveBeenCalledTimes(1);
    const [url, init] = fetchUpstream.mock.calls[0] ?? [];
    expect(url).toMatch(/\/v1\/infra-evidence\/azure-inventory\/baselines$/);
    const sent = new Headers(init?.headers);
    expect(sent.get(HEADER)).toBe(PROJECTION);
    expect(sent.get("Authorization")).toBe("Bearer operator-token");
    expect(sent.get("X-Api-Key")).toBeNull();
    expect(JSON.parse(new TextDecoder().decode(init?.body as Uint8Array))).toEqual(BODY);
  });

  it.each([
    { name: "no participant", headers: {}, status: 401 },
    { name: "malformed projection", headers: { Authorization: "Bearer operator-token", [HEADER]: "" }, status: 400 },
    { name: "ambiguous projection", headers: { Authorization: "Bearer operator-token", [HEADER]: `${PROJECTION}, ${PROJECTION}` }, status: 400 },
  ])("rejects $name before making an upstream request", async ({ headers, status }) => {
    const fetchUpstream = vi.fn<typeof fetch>();
    vi.stubGlobal("fetch", fetchUpstream);

    expect((await forward(headers as Record<string, string>)).status).toBe(status);
    expect(fetchUpstream).not.toHaveBeenCalled();
  });

  it("keeps the existing CSRF check for a cookie-authenticated adoption", async () => {
    vi.stubEnv("ARCHLUCID_BFF_SESSION_SIGNING_SECRET", "bff-posture-test-secret");
    const issued = createBffSessionCookieValue({
      accessToken: "cookie-participant-token", expiresAtMs: Date.now() + 60_000, workingMode: true,
    });
    if (!issued) throw new Error("Expected the test session to be created.");
    const fetchUpstream = vi.fn<typeof fetch>();
    vi.stubGlobal("fetch", fetchUpstream);

    const response = await forward({
      Cookie: `${BFF_SESSION_COOKIE_NAME}=${issued.sessionCookieValue}`,
      Origin: "http://localhost:3000",
    });

    expect(response.status).toBe(403);
    expect(fetchUpstream).not.toHaveBeenCalled();

    fetchUpstream.mockResolvedValue(Response.json({ succeeded: true, baselineId: BASELINE_ID }));
    const allowed = await forward({
      Cookie: `${BFF_SESSION_COOKIE_NAME}=${issued.sessionCookieValue}`,
      Origin: "http://localhost:3000",
      [BFF_CSRF_HEADER]: issued.csrfToken,
    });
    expect(allowed.status).toBe(200);
    expect(fetchUpstream).toHaveBeenCalledTimes(1);
    expect(new Headers(fetchUpstream.mock.calls[0]?.[1]?.headers).get("Authorization"))
      .toBe("Bearer cookie-participant-token");
  });
});
