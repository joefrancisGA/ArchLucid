import { beforeEach, describe, expect, it, vi } from "vitest";

import { downloadRunFindingsCsv } from "./findings-api";

const triggerBrowserBlobDownload = vi.fn();

vi.mock("./http", async (importOriginal) => ({
  ...await importOriginal(),
  ensureOidcBearerReady: vi.fn(async () => undefined),
  resolveBinaryGetRequest: vi.fn(async () => ({
    url: "https://example.test/findings/csv",
    headers: { Authorization: "Bearer token" },
  })),
  withCorrelationHeaders: (headers) => headers,
  applyCorrelationHeaders: (headers) => ({ headers, correlationId: "corr-1" }),
}));

vi.mock("./downloads-blob-trigger-browser", () => ({
  parseFilenameFromContentDisposition: () => null,
  triggerBrowserBlobDownload,
}));

const fetchResponse = vi.fn();

describe("downloadRunFindingsCsv", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.stubGlobal("fetch", fetchResponse);
  });

  it("does not save a 200 HTML login page as findings CSV", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("<!doctype html><html></html>", {
        status: 200,
        headers: { "Content-Type": "text/html; charset=utf-8" },
      }),
    );

    await expect(downloadRunFindingsCsv("run-1")).rejects.toThrow(/unexpected content type/i);
    expect(triggerBrowserBlobDownload).not.toHaveBeenCalled();
  });

  it("still downloads a CSV export when the server returns text/csv", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("finding,severity\nf-1,high", {
        status: 200,
        headers: { "Content-Type": "text/csv; charset=utf-8" },
      }),
    );

    await downloadRunFindingsCsv("run-1");

    expect(triggerBrowserBlobDownload).toHaveBeenCalledOnce();
  });
});
