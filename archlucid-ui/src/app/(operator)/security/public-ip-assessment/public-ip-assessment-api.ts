import { z } from "zod";

import { ensureOidcBearerReady, resolveRequest, throwApiRequestError } from "@/lib/api-client";
import { applyCorrelationHeaders, serverFetchInit } from "@/lib/api/http-proxy";
import { captureTraceContextFromResponse } from "@/lib/correlation";
import { PRODUCT_LINE_UPSTREAM_HEADER } from "@/lib/product-line/product-line-http-header";
import { isCanonicalUuidToken } from "@/lib/route-dynamic-param";

export const PUBLIC_IP_ASSESSMENT_PAGE_SIZE = 50;

const EMPTY_GUID = "00000000-0000-0000-0000-000000000000";
const snapshotIdSchema = z.guid().refine((value) => value !== EMPTY_GUID);

export function parsePublicIpAssessmentSnapshotId(value: string): string | null {
  const normalized = value.trim().toLowerCase();

  return isCanonicalUuidToken(normalized) && normalized !== EMPTY_GUID ? normalized : null;
}

// The opt-in route is excluded from OpenAPI. Mirror its C# DTO at this adapter
// and restrict this preview to the documented inventory-only reachability state.
const evidenceSchema = z.object({
  resourceRowId: z.guid(),
  kind: z.string(),
  provenance: z.string(),
});

const itemSchema = z.object({
  publicIpResourceId: z.string().min(1),
  ipAddress: z.union([z.ipv4(), z.ipv6()]).nullable(),
  attachmentStatus: z.string(),
  attachedResourceId: z.string().min(1).nullable(),
  intendedReachability: z.string(),
  evidence: z.array(evidenceSchema),
});

const responseSchema = z.object({
  snapshotId: snapshotIdSchema,
  capturedUtc: z.string().nullable(),
  captureStatus: z.string(),
  hasCaptureGaps: z.boolean(),
  observedReachability: z.literal("notAssessed"),
  page: z.int().min(1).max(2_147_483_647),
  pageSize: z.literal(PUBLIC_IP_ASSESSMENT_PAGE_SIZE),
  totalCount: z.int().nonnegative(),
  hasMore: z.boolean(),
  items: z.array(itemSchema).max(PUBLIC_IP_ASSESSMENT_PAGE_SIZE),
});

export type PublicIpAssessment = z.infer<typeof responseSchema>;
export type PublicIpAssessmentItem = z.infer<typeof itemSchema>;

export async function fetchPublicIpAssessment(
  snapshotId: string,
  page: number,
  signal: AbortSignal,
): Promise<PublicIpAssessment> {
  const id = parsePublicIpAssessmentSnapshotId(snapshotId);

  if (id === null || !Number.isInteger(page) || page < 1 || page > 2_147_483_647) {
    throw new Error("Invalid assessment snapshot or page.");
  }

  // Use the browser transport so the standard proxy handles the customer session and scope.
  if (typeof window === "undefined") {
    throw new Error("The public IP assessment requires the browser session.");
  }

  const search = new URLSearchParams({ page: String(page), pageSize: String(PUBLIC_IP_ASSESSMENT_PAGE_SIZE) });

  await ensureOidcBearerReady();
  signal.throwIfAborted();

  const request = await resolveRequest(`/v1/securenow/free/public-ip-assessment/${id}?${search}`);
  const { headers, correlationId } = applyCorrelationHeaders(request.headers);
  headers.set(PRODUCT_LINE_UPSTREAM_HEADER, "security");

  const response = await fetch(request.url, serverFetchInit(headers, { signal }));
  captureTraceContextFromResponse(response);

  if (!response.ok) {
    throwApiRequestError(response, await response.text(), correlationId);
  }

  const result = responseSchema.safeParse(await response.json());
  if (
    !result.success ||
    result.data.snapshotId.toLowerCase() !== id ||
    result.data.page !== page ||
    result.data.hasMore !== (page * result.data.pageSize < result.data.totalCount) ||
    result.data.items.length !== Math.max(0, Math.min(
      result.data.pageSize,
      result.data.totalCount - (page - 1) * result.data.pageSize,
    ))
  ) {
    throw new Error("Unexpected public IP assessment response.");
  }

  return result.data;
}

export async function fetchFreeArchitectureDiagram(snapshotId: string, signal: AbortSignal): Promise<string> {
  const id = parsePublicIpAssessmentSnapshotId(snapshotId);
  if (id === null || typeof window === "undefined") {
    throw new Error("Invalid diagram snapshot or browser session.");
  }

  await ensureOidcBearerReady();
  signal.throwIfAborted();
  const request = await resolveRequest(`/v1/securenow/free/architecture-diagram/${id}`);
  const { headers, correlationId } = applyCorrelationHeaders(request.headers);
  headers.set(PRODUCT_LINE_UPSTREAM_HEADER, "security");
  headers.set("Accept", "text/x-mermaid");
  const response = await fetch(request.url, serverFetchInit(headers, { signal }));
  captureTraceContextFromResponse(response);
  if (!response.ok) {
    throwApiRequestError(response, await response.text(), correlationId);
  }
  if (response.headers.get("content-type")?.split(";", 1)[0]?.trim().toLowerCase() !== "text/x-mermaid") {
    throw new Error("Unexpected architecture diagram response.");
  }
  const source = await response.text();
  signal.throwIfAborted();
  if (source.trim().length === 0) {
    throw new Error("The architecture diagram is empty.");
  }
  return source;
}
