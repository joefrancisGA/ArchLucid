import type { NextRequest } from "next/server";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  BFF_SESSION_COOKIE_NAME,
  createBffSessionCookieValue,
} from "@/lib/proxy/bff-session-cookie";
import { PRODUCT_LINE_UPSTREAM_HEADER } from "@/lib/product-line/product-line-http-header";
import { buildProxyUpstreamHeaders } from "@/lib/proxy/proxy-upstream-headers";

function mockNextRequest(options?: {
  readonly method?: string;
  readonly authorization?: string | null;
  readonly bffSessionCookie?: string | null;
  readonly scopeHeaders?: Record<string, string>;
}): NextRequest {
  const authorization = options?.authorization ?? null;
  const bffSessionCookie = options?.bffSessionCookie ?? null;
  const headerInit: Record<string, string> = { ...(options?.scopeHeaders ?? {}) };

  if (authorization !== null) {
    headerInit.authorization = authorization;
  }

  return {
    method: options?.method ?? "GET",
    headers: new Headers(Object.keys(headerInit).length > 0 ? headerInit : undefined),
    cookies: {
      get: (name: string) => {
        if (name === BFF_SESSION_COOKIE_NAME && bffSessionCookie !== null) {
          return { value: bffSessionCookie };
        }

        return undefined;
      },
    },
  } as NextRequest;
}

describe("SecureNow posture adoption credentials and header", () => {
  const path = "v1/infra-evidence/azure-inventory/baselines";
  const header = "SecureNow-Posture-Projection";
  const digest = "A".repeat(64);

  afterEach(() => vi.unstubAllEnvs());

  it("forwards the exact projection on the baseline POST with a participant bearer", () => {
    const request = mockNextRequest({
      method: "POST", authorization: "Bearer participant-token", scopeHeaders: { [header]: digest },
    });
    const headers = buildProxyUpstreamHeaders(request, path);
    expect(headers.get(header)).toBe(digest);
    expect(headers.get("Authorization")).toBe("Bearer participant-token");
    expect(buildProxyUpstreamHeaders(request, "v1/findings").get(header)).toBeNull();
    expect(buildProxyUpstreamHeaders(mockNextRequest({ scopeHeaders: { [header]: digest } }), path).get(header)).toBeNull();
  });

  it("never supplies a shared API key or shared bearer for an explicit adoption", () => {
    vi.stubEnv("ARCHLUCID_API_KEY", "shared-test-key");
    vi.stubEnv("ARCHLUCID_PROXY_BEARER_TOKEN", "shared-test-bearer");
    const headers = buildProxyUpstreamHeaders(mockNextRequest({ method: "POST", scopeHeaders: { [header]: digest } }), path);
    expect(headers.get("Authorization")).toBeNull();
    expect(headers.get("X-Api-Key")).toBeNull();
    expect(headers.get(header)).toBeNull();
    expect(buildProxyUpstreamHeaders(mockNextRequest({ method: "POST" }), path).get("Authorization"))
      .toBe("Bearer shared-test-bearer");
  });
});

describe("buildProxyUpstreamHeaders product line (OP-03)", () => {
  const originalProductEnv = process.env.NEXT_PUBLIC_ARCHLUCID_PRODUCT;

  afterEach(() => {
    if (originalProductEnv === undefined) {
      delete process.env.NEXT_PUBLIC_ARCHLUCID_PRODUCT;
    } else {
      process.env.NEXT_PUBLIC_ARCHLUCID_PRODUCT = originalProductEnv;
    }
  });

  it("forwards security header when SecureNow build env is active", () => {
    process.env.NEXT_PUBLIC_ARCHLUCID_PRODUCT = "security";

    const headers = buildProxyUpstreamHeaders(mockNextRequest(), "v1/findings");

    expect(headers.get(PRODUCT_LINE_UPSTREAM_HEADER)).toBe("security");
  });

  it("omits product-line header for Architecture build env", () => {
    process.env.NEXT_PUBLIC_ARCHLUCID_PRODUCT = "architecture";

    const headers = buildProxyUpstreamHeaders(mockNextRequest(), "v1/findings");

    expect(headers.get(PRODUCT_LINE_UPSTREAM_HEADER)).toBeNull();
  });
});

function buildScopeJwt(tenantId: string, workspaceId: string, projectId: string): string {
  const payload = Buffer.from(
    JSON.stringify({
      tenant_id: tenantId,
      workspace_id: workspaceId,
      project_id: projectId,
    }),
    "utf8",
  ).toString("base64url");

  return `header.${payload}.sig`;
}

describe("buildProxyUpstreamHeaders BFF session (LK-05 P1 / LK-06 P2)", () => {
  beforeEach(() => {
    process.env.ARCHLUCID_BFF_SESSION_SIGNING_SECRET = "proxy-header-test-secret";
  });

  afterEach(() => {
    delete process.env.ARCHLUCID_BFF_SESSION_SIGNING_SECRET;
    delete process.env.ARCHLUCID_PROXY_BEARER_TOKEN;
    delete process.env.ARCHLUCID_PROXY_TENANT_ID;
    delete process.env.ARCHLUCID_PROXY_WORKSPACE_ID;
    delete process.env.ARCHLUCID_PROXY_PROJECT_ID;
  });

  it("derives upstream scope from the HttpOnly BFF JWT in production when the browser omits Authorization", () => {
    const originalNodeEnv = process.env.NODE_ENV;
    process.env.NODE_ENV = "production";
    process.env.ARCHLUCID_PROXY_TENANT_ID = "11111111-1111-1111-1111-111111111111";
    process.env.ARCHLUCID_PROXY_WORKSPACE_ID = "22222222-2222-2222-2222-222222222222";
    process.env.ARCHLUCID_PROXY_PROJECT_ID = "33333333-3333-3333-3333-333333333333";

    const jwt = buildScopeJwt(
      "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
      "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
      "cccccccc-cccc-4ccc-8ccc-cccccccccccc",
    );
    const issueResult = createBffSessionCookieValue({
      accessToken: jwt,
      expiresAtMs: Date.now() + 3_600_000,
      workingMode: true,
    });

    const headers = buildProxyUpstreamHeaders(
      mockNextRequest({ bffSessionCookie: issueResult?.sessionCookieValue ?? null }),
      "v1/findings",
    );

    expect(headers.get("Authorization")).toBe(`Bearer ${jwt}`);
    expect(headers.get("x-tenant-id")).toBe("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa");

    process.env.NODE_ENV = originalNodeEnv;
  });

  it("prefers the HttpOnly BFF session cookie over browser Authorization (LK-06 P2)", () => {
    const issueResult = createBffSessionCookieValue({
      accessToken: "cookie-token",
      expiresAtMs: Date.now() + 3_600_000,
      workingMode: true,
    });

    const headers = buildProxyUpstreamHeaders(
      mockNextRequest({
        authorization: "Bearer header-token",
        bffSessionCookie: issueResult?.sessionCookieValue ?? null,
      }),
      "v1/authority/reviews/run-1",
    );

    expect(headers.get("Authorization")).toBe("Bearer cookie-token");
  });

  it("forwards upstream Bearer from the HttpOnly BFF session cookie when Authorization is absent", () => {
    const issueResult = createBffSessionCookieValue({
      accessToken: "cookie-token",
      expiresAtMs: Date.now() + 3_600_000,
      workingMode: true,
    });

    const headers = buildProxyUpstreamHeaders(
      mockNextRequest({ bffSessionCookie: issueResult?.sessionCookieValue ?? null }),
      "v1/authority/reviews/run-1",
    );

    expect(headers.get("Authorization")).toBe("Bearer cookie-token");
  });

  it("does not forward HttpOnly BFF session bearer on public anonymous diagnostics paths", () => {
    const issueResult = createBffSessionCookieValue({
      accessToken: "cookie-token",
      expiresAtMs: Date.now() + 3_600_000,
      workingMode: true,
    });

    const headers = buildProxyUpstreamHeaders(
      mockNextRequest({ bffSessionCookie: issueResult?.sessionCookieValue ?? null }),
      "v1/diagnostics/first-tenant-funnel",
    );

    expect(headers.get("Authorization")).toBeNull();
  });

  it("does not attach proxy host scope on public anonymous paths in production posture", () => {
    const originalNodeEnv = process.env.NODE_ENV;
    process.env.NODE_ENV = "production";
    process.env.ARCHLUCID_PROXY_TENANT_ID = "11111111-1111-1111-1111-111111111111";
    process.env.ARCHLUCID_PROXY_WORKSPACE_ID = "22222222-2222-2222-2222-222222222222";
    process.env.ARCHLUCID_PROXY_PROJECT_ID = "33333333-3333-3333-3333-333333333333";

    const headers = buildProxyUpstreamHeaders(mockNextRequest(), "v1/marketing/early-access");

    expect(headers.get("x-tenant-id")).toBeNull();
    expect(headers.get("x-workspace-id")).toBeNull();
    expect(headers.get("x-project-id")).toBeNull();

    process.env.NODE_ENV = originalNodeEnv;
    delete process.env.ARCHLUCID_PROXY_TENANT_ID;
    delete process.env.ARCHLUCID_PROXY_WORKSPACE_ID;
    delete process.env.ARCHLUCID_PROXY_PROJECT_ID;
  });

  it("forwards browser scope on pre-auth invitation validate in production posture", () => {
    const originalNodeEnv = process.env.NODE_ENV;
    process.env.NODE_ENV = "production";
    process.env.ARCHLUCID_PROXY_TENANT_ID = "11111111-1111-1111-1111-111111111111";
    process.env.ARCHLUCID_PROXY_WORKSPACE_ID = "22222222-2222-2222-2222-222222222222";
    process.env.ARCHLUCID_PROXY_PROJECT_ID = "33333333-3333-3333-3333-333333333333";

    const headers = buildProxyUpstreamHeaders(
      mockNextRequest({
        scopeHeaders: {
          "x-tenant-id": "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
          "x-workspace-id": "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
          "x-project-id": "cccccccc-cccc-4ccc-8ccc-cccccccccccc",
        },
      }),
      "v1/auth/invitations/validate",
    );

    expect(headers.get("x-tenant-id")).toBe("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa");
    expect(headers.get("Authorization")).toBeNull();

    process.env.NODE_ENV = originalNodeEnv;
    delete process.env.ARCHLUCID_PROXY_TENANT_ID;
    delete process.env.ARCHLUCID_PROXY_WORKSPACE_ID;
    delete process.env.ARCHLUCID_PROXY_PROJECT_ID;
  });

  it("forwards browser registration scope on public anonymous funnel telemetry in production posture", () => {
    const originalNodeEnv = process.env.NODE_ENV;
    process.env.NODE_ENV = "production";
    process.env.ARCHLUCID_PROXY_TENANT_ID = "11111111-1111-1111-1111-111111111111";
    process.env.ARCHLUCID_PROXY_WORKSPACE_ID = "22222222-2222-2222-2222-222222222222";
    process.env.ARCHLUCID_PROXY_PROJECT_ID = "33333333-3333-3333-3333-333333333333";

    const headers = buildProxyUpstreamHeaders(
      mockNextRequest({
        scopeHeaders: {
          "x-tenant-id": "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
          "x-workspace-id": "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
          "x-project-id": "cccccccc-cccc-4ccc-8ccc-cccccccccccc",
        },
      }),
      "v1/diagnostics/first-tenant-funnel",
    );

    expect(headers.get("x-tenant-id")).toBe("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa");
    expect(headers.get("Authorization")).toBeNull();

    process.env.NODE_ENV = originalNodeEnv;
    delete process.env.ARCHLUCID_PROXY_TENANT_ID;
    delete process.env.ARCHLUCID_PROXY_WORKSPACE_ID;
    delete process.env.ARCHLUCID_PROXY_PROJECT_ID;
  });

  it("still forwards browser Authorization on public anonymous paths when present", () => {
    const issueResult = createBffSessionCookieValue({
      accessToken: "cookie-token",
      expiresAtMs: Date.now() + 3_600_000,
      workingMode: true,
    });

    const headers = buildProxyUpstreamHeaders(
      mockNextRequest({
        authorization: "Bearer visitor-jwt",
        bffSessionCookie: issueResult?.sessionCookieValue ?? null,
      }),
      "v1/marketing/early-access",
    );

    expect(headers.get("Authorization")).toBe("Bearer visitor-jwt");
  });
});


describe("SecureNow free participant credentials", () => {
  beforeEach(() => {
    vi.stubEnv("NODE_ENV", "production");
    vi.stubEnv("ARCHLUCID_PROXY_ALLOW_CLIENT_SCOPE_HEADERS", "false");
    vi.stubEnv("ARCHLUCID_PROXY_BEARER_TOKEN", "host-token");
    vi.stubEnv("ARCHLUCID_API_KEY", "host-api-key");
    vi.stubEnv("ARCHLUCID_BFF_SESSION_SIGNING_SECRET", "free-preview-test-secret");
    vi.stubEnv("ARCHLUCID_PROXY_TENANT_ID", "host-tenant");
    vi.stubEnv("ARCHLUCID_PROXY_WORKSPACE_ID", "host-workspace");
    vi.stubEnv("ARCHLUCID_PROXY_PROJECT_ID", "host-project");
  });
  afterEach(() => vi.unstubAllEnvs());

  it.each(["public-ip-assessment", "architecture-diagram"])(
    "does not supply host credentials or scope for %s", (resource) => {
      const headers = buildProxyUpstreamHeaders(mockNextRequest(), `v1/securenow/free/${resource}/snapshot`);
      expect(headers.has("authorization")).toBe(false);
      expect(headers.has("x-api-key")).toBe(false);
      expect(headers.has("x-tenant-id")).toBe(false);
      expect(headers.has("x-workspace-id")).toBe(false);
      expect(headers.has("x-project-id")).toBe(false);
      vi.stubEnv("ARCHLUCID_PROXY_BEARER_TOKEN", "");
      expect(buildProxyUpstreamHeaders(mockNextRequest(), `v1/securenow/free/${resource}/snapshot`).has("x-api-key")).toBe(false);
    },
  );

  it.each(["public-ip-assessment", "architecture-diagram"])(
    "uses participant browser credentials and JWT scope for %s", (resource) => {
      const jwt = buildScopeJwt("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa", "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb", "cccccccc-cccc-4ccc-8ccc-cccccccccccc");
      const headers = buildProxyUpstreamHeaders(mockNextRequest({ authorization: `Bearer ${jwt}` }), `v1/securenow/free/${resource}/snapshot`);
      expect(headers.get("authorization")).toBe(`Bearer ${jwt}`);
      expect(headers.get("x-tenant-id")).toBe("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa");
      expect(headers.get("x-workspace-id")).toBe("bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb");
      expect(headers.get("x-project-id")).toBe("cccccccc-cccc-4ccc-8ccc-cccccccccccc");
      expect(headers.has("x-api-key")).toBe(false);
    },
  );

  it("prefers the participant HttpOnly session and does not supply host scope for unscoped tokens", () => {
    const session = createBffSessionCookieValue({ accessToken: "cookie-token", expiresAtMs: Date.now() + 3_600_000, workingMode: true });
    expect(session).not.toBeNull();
    const headers = buildProxyUpstreamHeaders(mockNextRequest({
      authorization: "Bearer browser-token", bffSessionCookie: session!.sessionCookieValue,
    }), "v1/securenow/free/architecture-diagram/snapshot");
    expect(headers.get("authorization")).toBe("Bearer cookie-token");
    expect(headers.has("x-api-key")).toBe(false);
    expect(headers.has("x-tenant-id")).toBe(false);
  });

  it.each([
    "v1/%73ecurenow/free/%61rchitecture-diagram/snapshot",
    "/V1/SECURENOW/FREE/PUBLIC-IP-ASSESSMENT/snapshot",
  ])("does not add host credentials for equivalent route spelling %s", (path) => {
    const headers = buildProxyUpstreamHeaders(mockNextRequest(), path);
    expect(headers.has("authorization")).toBe(false);
    expect(headers.has("x-api-key")).toBe(false);
    expect(headers.has("x-tenant-id")).toBe(false);
  });

  it("preserves host credential fallback for existing authenticated routes", () => {
    expect(buildProxyUpstreamHeaders(mockNextRequest(), "v1/findings").get("authorization")).toBe("Bearer host-token");
    vi.stubEnv("ARCHLUCID_PROXY_BEARER_TOKEN", "");
    expect(buildProxyUpstreamHeaders(mockNextRequest(), "v1/findings").get("x-api-key")).toBe("host-api-key");
  });
});
