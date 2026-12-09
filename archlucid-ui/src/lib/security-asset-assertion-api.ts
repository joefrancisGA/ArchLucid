import { proxyJsonGet, proxyJsonPost } from "@/lib/proxy-json-client";
import type {
  SecurityAssetAssertionCreateRequest,
  SecurityAssetAssertionRenewRequest,
  SecurityAssetAssertionRow,
  SecurityAssetAssertionStatus,
} from "@/lib/security-asset-assertion-types";

const BASE_PATH = "/api/proxy/v1/operational-security/asset-assertions";

function parseStatus(value: unknown): SecurityAssetAssertionStatus | undefined {
  if (value === "Active" || value === "Expired" || value === "Revoked") {
    return value;
  }

  return undefined;
}

function mapRow(raw: Record<string, unknown>): SecurityAssetAssertionRow {
  const required = (value: unknown): string => typeof value === "string" ? value.trim() : "";
  const optional = (value: unknown): string | null => {
    const mapped = required(value);

    return mapped.length > 0 ? mapped : null;
  };

  return {
    assertionId: required(raw.assertionId),
    cloudResourceId: required(raw.cloudResourceId),
    rationale: required(raw.rationale),
    evidenceReference: optional(raw.evidenceReference),
    expirationUtc: required(raw.expirationUtc),
    status: parseStatus(raw.status),
    createdUtc: required(raw.createdUtc),
    updatedUtc: required(raw.updatedUtc),
  };
}

export async function listSecurityAssetAssertions(): Promise<SecurityAssetAssertionRow[]> {
  const raw = await proxyJsonGet<unknown>(BASE_PATH);

  if (!Array.isArray(raw)) {
    return [];
  }

  return raw
    .filter((row): row is Record<string, unknown> => row !== null && typeof row === "object" && !Array.isArray(row))
    .map((row) => mapRow(row))
    .filter((row) => row.assertionId.length > 0 && row.cloudResourceId.length > 0);
}

export async function createSecurityAssetAssertion(
  request: SecurityAssetAssertionCreateRequest,
): Promise<string> {
  const raw = await proxyJsonPost<Record<string, unknown>>(BASE_PATH, request);
  const assertionId = typeof raw.assertionId === "string" ? raw.assertionId.trim() : "";

  if (assertionId.length === 0) {
    throw new Error("Assertion id was not returned.");
  }

  return assertionId;
}

export async function renewSecurityAssetAssertion(
  assertionId: string,
  request: SecurityAssetAssertionRenewRequest,
): Promise<void> {
  await proxyJsonPost(`${BASE_PATH}/${encodeURIComponent(assertionId.trim())}/renew`, request);
}

export async function revokeSecurityAssetAssertion(assertionId: string, revokedByActorKey: string): Promise<void> {
  await proxyJsonPost(`${BASE_PATH}/${encodeURIComponent(assertionId.trim())}/revoke`, {
    revokedByActorKey: revokedByActorKey.trim(),
  });
}