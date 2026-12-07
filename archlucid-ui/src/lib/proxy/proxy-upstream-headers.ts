import type { NextRequest } from "next/server";

import {
  CORRELATION_ID_HEADER,
  TRACE_PARENT_HEADER,
  generateCorrelationId,
  isSafeCorrelationId,
  isValidTraceParent,
} from "@/lib/correlation";
import { readServerSideApiKey } from "@/lib/legacy-arch-env";
import {
  isPostureBaselineAdoptionRequest,
  isPostureProjection,
  POSTURE_BASELINE_PROJECTION_HEADER,
} from "@/lib/infra-evidence/securenow-posture-adoption-contract";
import { resolveBffSessionBearerFromRequest } from "@/lib/proxy/bff-session-cookie";
import { applyDevAgentExecutionModeUpstreamHeader } from "@/lib/proxy/dev-agent-execution-mode-upstream";
import { applyDevRoleOverrideUpstreamHeader } from "@/lib/proxy/dev-role-override-upstream";
import { applyProductLineUpstreamHeader } from "@/lib/proxy/product-line-upstream-header";
import { readProxyScopeFromAuthorizationHeader } from "@/lib/proxy-bearer-scope";
import { isPublicAnonymousProxyPath } from "@/lib/proxy-anonymous-marketing-paths";
import {
  isProxyClientScopeForwardingAllowed,
  resolveAnonymousPublicProxyScopeHeaders,
  resolveProxyUpstreamScopeHeaders,
} from "@/lib/proxy-scope-resolution";

export const IDEMPOTENCY_KEY_HEADER = "Idempotency-Key";
/** Matches `ArchitectureRunIdempotencyHashing.MaxIdempotencyKeyLength` on the API. */
export const MAX_IDEMPOTENCY_KEY_LENGTH = 256;
export const IDEMPOTENCY_REPLAYED_HEADER = "X-Idempotency-Replayed";

function isSecureNowFreePreviewProxyPath(path: string): boolean {
  try {
    return /^\/?v[0-9]+(?:\.[0-9]+)?\/securenow\/free\/(?:public-ip-assessment|architecture-diagram)(?:\/|$)/i.test(decodeURIComponent(path));
  } catch {
    return false;
  }
}

/**
 * Builds headers for the upstream C# API request.
 * Attaches API key, forwards browser Authorization header, and merges scope headers
 * In production-like posture, client scope headers are ignored (see `proxy-scope-resolution.ts`).
 */
export function buildProxyUpstreamHeaders(request: NextRequest, proxyPath?: string): Headers {
  const h = new Headers();
  const key = readServerSideApiKey()?.trim() ?? "";
  const authHeader = request.headers.get("authorization");
  const browserBearer = authHeader?.trim() ?? "";
  const cookieBearer = resolveBffSessionBearerFromRequest(request);
  const serverBearerToken = process.env.ARCHLUCID_PROXY_BEARER_TOKEN?.trim() ?? "";
  const skipPrivilegedUpstreamAuth =
    proxyPath !== undefined &&
    proxyPath.length > 0 &&
    isPublicAnonymousProxyPath(proxyPath);
  // Free preview grants and posture acceptance belong to the participant, never the proxy host.
  const postureAdoption = isPostureBaselineAdoptionRequest(request.method, proxyPath ?? "", request.headers);
  const participantOnly = isSecureNowFreePreviewProxyPath(proxyPath ?? "") || postureAdoption;
  const allowSharedCredential = !skipPrivilegedUpstreamAuth && !participantOnly;
  const bearerToUse = skipPrivilegedUpstreamAuth
    ? browserBearer.length > 0
      ? browserBearer
      : ""
    : cookieBearer.length > 0
      ? cookieBearer
      : browserBearer.length > 0
        ? browserBearer
        : allowSharedCredential && serverBearerToken.length > 0
          ? `Bearer ${serverBearerToken}`
          : "";
  const hasBearer = bearerToUse.length > 0;

  if (key && !hasBearer && allowSharedCredential) {
    h.set("X-Api-Key", key);
  }

  if (hasBearer) {
    h.set("Authorization", bearerToUse);
  }

  const projection = postureAdoption ? request.headers.get(POSTURE_BASELINE_PROJECTION_HEADER) : null;
  if (hasBearer && isPostureProjection(projection)) {
    h.set(POSTURE_BASELINE_PROJECTION_HEADER, projection);
  }

  const scopeResolutionHeaders = new Headers(request.headers);

  if (!skipPrivilegedUpstreamAuth && bearerToUse.length > 0) {
    scopeResolutionHeaders.set("authorization", bearerToUse);
  }

  const scopeHeaders = skipPrivilegedUpstreamAuth
    ? resolveAnonymousPublicProxyScopeHeaders(request.headers, proxyPath)
    : participantOnly && !isProxyClientScopeForwardingAllowed()
      ? readProxyScopeFromAuthorizationHeader(bearerToUse) ?? {}
      : resolveProxyUpstreamScopeHeaders(scopeResolutionHeaders, undefined, proxyPath);

  for (const [k, v] of Object.entries(scopeHeaders)) {
    h.set(k, v);
  }

  const incomingCorrelation = request.headers.get(CORRELATION_ID_HEADER);
  const correlationId =
    incomingCorrelation !== null &&
    incomingCorrelation !== undefined &&
    isSafeCorrelationId(incomingCorrelation)
      ? incomingCorrelation.trim()
      : generateCorrelationId();
  h.set(CORRELATION_ID_HEADER, correlationId);

  const incomingTraceParent = request.headers.get(TRACE_PARENT_HEADER);

  if (typeof incomingTraceParent === "string" && isValidTraceParent(incomingTraceParent)) {
    h.set(TRACE_PARENT_HEADER, incomingTraceParent.trim());
  }

  const incomingIdempotencyKey = request.headers.get(IDEMPOTENCY_KEY_HEADER)?.trim() ?? "";

  if (
    incomingIdempotencyKey.length > 0 &&
    incomingIdempotencyKey.length <= MAX_IDEMPOTENCY_KEY_LENGTH
  ) {
    h.set(IDEMPOTENCY_KEY_HEADER, incomingIdempotencyKey);
  }

  applyDevAgentExecutionModeUpstreamHeader(h, request);
  applyDevRoleOverrideUpstreamHeader(h, request);
  applyProductLineUpstreamHeader(h, request);

  return h;
}
