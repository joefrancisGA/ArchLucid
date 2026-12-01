import type { NextRequest } from "next/server";

import { normalizeOidcOAuthFormString } from "@/lib/oidc/oauth-callback-messages";

function parseConfiguredBffAllowedOrigin(candidate: string): string | null {
  try {
    const parsed = new URL(candidate);

    if (parsed.search.length > 0 || parsed.hash.length > 0) {
      return null;
    }

    const pathname = parsed.pathname;

    if (pathname !== "/" && pathname !== "") {
      return null;
    }

    return parsed.origin;
  } catch {
    return null;
  }
}

function resolveConfiguredBffOrigins(): readonly string[] {
  const configuredOrigins = process.env.ARCHLUCID_BFF_ALLOWED_ORIGINS ?? "";

  return configuredOrigins
    .split(",")
    .map((candidate) => candidate.trim())
    .filter((candidate) => candidate.length > 0)
    .flatMap((candidate) => {
      const origin = parseConfiguredBffAllowedOrigin(candidate);

      return origin === null ? [] : [origin];
    });
}

/** Blocks cross-site session establishment and teardown (login CSRF / session swap). */
export function isSameOriginBffRequest(request: NextRequest): boolean {
  const origin = request.headers.get("origin")?.trim() ?? "";

  if (origin.length > 0) {
    return origin === request.nextUrl.origin || resolveConfiguredBffOrigins().includes(origin);
  }

  const secFetchSite = request.headers.get("sec-fetch-site")?.trim().toLowerCase() ?? "";

  if (secFetchSite === "same-origin" || secFetchSite === "same-site") {
    return true;
  }

  const referer = request.headers.get("referer")?.trim() ?? "";

  if (refererHasAppOrigin(referer, request.nextUrl.origin)) {
    return true;
  }

  return false;
}

function refererHasAppOrigin(referer: string, appOrigin: string): boolean {
  try {
    // Prefix checks treat https://app.example.com.evil.test as the app.
    return new URL(referer).origin === appOrigin;
  } catch {
    return false;
  }
}

function resolvePostLogoutRedirectUri(request: NextRequest): string {
  const fixed = process.env.NEXT_PUBLIC_OIDC_POST_LOGOUT_REDIRECT_URI;

  if (fixed !== undefined) {
    const normalized = normalizeOidcOAuthFormString(fixed);

    if (normalized.length > 0) {
      return normalized;
    }
  }

  return `${request.nextUrl.origin}/`;
}

export function resolveOidcPostLogoutRedirectUri(request: NextRequest): string {
  return resolvePostLogoutRedirectUri(request);
}
