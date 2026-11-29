import { afterEach, expect, it, vi } from "vitest";

import { fetchPublicIpAssessment } from "./public-ip-assessment-api";

const SNAPSHOT = "0ac0aa42-69dc-4d01-851d-7f26b1eac7f2";
const ROW_ID = "bce746ab-8293-49ce-9a86-2d97e8b85969";

const responseBody = {
  snapshotId: SNAPSHOT,
  capturedUtc: "2026-11-27T12:30:00Z",
  captureStatus: "Partial",
  hasCaptureGaps: true,
  observedReachability: "notAssessed",
  page: 2,
  pageSize: 50,
  totalCount: 51,
  hasMore: false,
  items: [{
    publicIpResourceId: "/subscriptions/example/providers/Microsoft.Network/publicIPAddresses/test",
    ipAddress: "2001:db8::1",
    attachmentStatus: "attached",
    attachedResourceId: "/subscriptions/example/providers/Microsoft.Network/networkInterfaces/test",
    intendedReachability: "restrictiveControlPresent",
    evidence: [{ resourceRowId: ROW_ID, kind: "inboundDenyRulePresent", provenance: "ObservedFact" }],
  }],
};

afterEach(() => vi.unstubAllGlobals());

it("makes a cancellable, no-store SecureNow GET through the existing proxy and reads only the preview contract", async () => {
  const fetchMock = vi.fn().mockResolvedValue(Response.json({
    ...responseBody,
    attackPaths: [{ rank: 1 }],
    items: [{ ...responseBody.items[0], verificationRecord: "not part of this preview" }],
  }));
  vi.stubGlobal("fetch", fetchMock);
  const signal = new AbortController().signal;

  await expect(fetchPublicIpAssessment(SNAPSHOT.toUpperCase(), 2, signal)).resolves.toEqual(responseBody);

  expect(fetchMock).toHaveBeenCalledTimes(1);
  const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
  expect(url).toBe(`http://localhost/api/proxy/v1/securenow/free/public-ip-assessment/${SNAPSHOT}?page=2&pageSize=50`);
  expect(init).toMatchObject({ cache: "no-store", credentials: "same-origin", signal });
  expect(init.method ?? "GET").toBe("GET");
  expect(new Headers(init.headers).get("x-archlucid-product-line")).toBe("security");
  expect(new Headers(init.headers).has("authorization")).toBe(false);
});

it.each([
  { snapshotId: ROW_ID },
  { page: 1 },
  { hasMore: true },
  { items: [] },
  { observedReachability: "blocked" },
])("rejects payloads outside the requested assessment and inventory-only contract (%o)", async (override) => {
  vi.stubGlobal("fetch", vi.fn().mockResolvedValue(Response.json({ ...responseBody, ...override })));

  await expect(fetchPublicIpAssessment(SNAPSHOT, 2, new AbortController().signal))
    .rejects.toThrow("Unexpected public IP assessment response.");
});

it.each([
  ["00000000-0000-0000-0000-000000000000", 1],
  ["../operational-security/paths", 1],
  [SNAPSHOT, 0],
  [SNAPSHOT, 1.5],
])("does not send invalid snapshot %s or page %s", async (snapshotId, page) => {
  const fetchMock = vi.fn();
  vi.stubGlobal("fetch", fetchMock);

  await expect(fetchPublicIpAssessment(snapshotId, page, new AbortController().signal))
    .rejects.toThrow("Invalid assessment snapshot or page.");
  expect(fetchMock).not.toHaveBeenCalled();
});

it.each([401, 403, 404, 409])("preserves the upstream %s instead of presenting denied data as empty", async (status) => {
  vi.stubGlobal("fetch", vi.fn().mockResolvedValue(Response.json({ status, title: "Unavailable" }, { status })));

  await expect(fetchPublicIpAssessment(SNAPSHOT, 1, new AbortController().signal)).rejects.toMatchObject({ httpStatus: status });
});
