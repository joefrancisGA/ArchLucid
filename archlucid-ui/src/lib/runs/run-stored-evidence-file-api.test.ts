import { beforeEach, describe, expect, it, vi } from "vitest";

import { fetchRunStoredEvidenceFileBlob } from "./run-stored-evidence-file-api";

vi.mock("@/lib/api/http", () => ({
  apiGet: vi.fn(),
  ensureOidcBearerReady: vi.fn(),
  resolveBinaryGetRequest: vi.fn(async () => ({
    url: "https://example.test/evidence",
    headers: { Authorization: "Bearer token" },
  })),
  throwApiRequestError: vi.fn(),
  withCorrelationHeaders: (headers: Headers) => headers,
}));

const fetchResponse = vi.fn<typeof fetch>();

describe("fetchRunStoredEvidenceFileBlob", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.stubGlobal("fetch", fetchResponse);
  });

  it("does not save a 200 HTML page as stored evidence", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("<!doctype html><html></html>", {
        status: 200,
        headers: { "Content-Type": "text/html; charset=utf-8" },
      }),
    );

    await expect(
      fetchRunStoredEvidenceFileBlob("run-1", "evidence-1", "attachment"),
    ).rejects.toThrow(/HTML instead of stored evidence/i);
  });

  it("still allows image evidence content types", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("png-bytes", {
        status: 200,
        headers: { "Content-Type": "image/png" },
      }),
    );

    const result = await fetchRunStoredEvidenceFileBlob("run-1", "evidence-1", "inline");

    expect(result.contentType).toBe("image/png");
  });
});
