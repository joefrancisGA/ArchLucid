import { afterEach, describe, expect, it, vi } from "vitest";

const triggerBrowserBlobDownload = vi.hoisted(() => vi.fn(async () => undefined));

vi.mock("@/lib/api/downloads-blob-trigger-browser", () => ({
  parseFilenameFromContentDisposition: () => "audit-export.csv",
  triggerBrowserBlobDownload: (...args: unknown[]) => triggerBrowserBlobDownload(...args),
}));

vi.mock("./http", async (importOriginal) => {
  const actual = await importOriginal<typeof import("./http")>();

  return {
    ...actual,
    ensureOidcBearerReady: vi.fn(async () => undefined),
    resolveBinaryGetRequest: vi.fn(async () => ({ url: "https://test/audit-export.csv", headers: {} })),
    withCorrelationHeaders: (headers: Headers) => headers,
    applyCorrelationHeaders: (headers: Headers) => ({ headers, correlationId: "corr-1" }),
  };
});

import { downloadAuditExportCsv } from "./audit-api";

describe("downloadAuditExportCsv", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    triggerBrowserBlobDownload.mockClear();
  });

  it("does not save a 200 HTML page as audit export CSV", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () =>
        new Response("<!doctype html><html></html>", {
          status: 200,
          headers: { "Content-Type": "text/html; charset=utf-8" },
        }),
      ),
    );

    await expect(
      downloadAuditExportCsv({
        fromUtcIso: "2026-01-01T00:00:00.000Z",
        toUtcIso: "2026-01-02T00:00:00.000Z",
      }),
    ).rejects.toThrow(/text\/html/);

    expect(triggerBrowserBlobDownload).not.toHaveBeenCalled();
  });

  it("still downloads when content type is text/csv with charset", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () =>
        new Response("eventType,actor\nlogin,user-1", {
          status: 200,
          headers: { "Content-Type": "text/csv; charset=utf-8" },
        }),
      ),
    );

    await downloadAuditExportCsv({
      fromUtcIso: "2026-01-01T00:00:00.000Z",
      toUtcIso: "2026-01-02T00:00:00.000Z",
    });

    expect(triggerBrowserBlobDownload).toHaveBeenCalledTimes(1);
    expect(triggerBrowserBlobDownload.mock.calls[0]?.[1]).toBe("audit-export.csv");
  });
});
