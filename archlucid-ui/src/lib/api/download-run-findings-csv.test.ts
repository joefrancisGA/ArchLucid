import { afterEach, describe, expect, it, vi } from "vitest";

const triggerBrowserBlobDownload = vi.hoisted(() => vi.fn(async () => undefined));

vi.mock("@/lib/api/downloads-blob-trigger-browser", () => ({
  parseFilenameFromContentDisposition: () => null,
  triggerBrowserBlobDownload: (...args: unknown[]) => triggerBrowserBlobDownload(...args),
}));

vi.mock("./http", async (importOriginal) => {
  const actual = await importOriginal<typeof import("./http")>();

  return {
    ...actual,
    ensureOidcBearerReady: vi.fn(async () => undefined),
    resolveBinaryGetRequest: vi.fn(async () => ({ url: "https://test/export.csv", headers: {} })),
    withCorrelationHeaders: (headers: Headers) => headers,
    applyCorrelationHeaders: (headers: Headers) => ({ headers, correlationId: "corr-1" }),
  };
});

import { downloadRunFindingsCsv } from "./findings-api";

describe("downloadRunFindingsCsv", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    triggerBrowserBlobDownload.mockClear();
  });

  it("does not save a 200 HTML page as findings CSV", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () =>
        new Response("<!doctype html><html></html>", {
          status: 200,
          headers: { "Content-Type": "text/html; charset=utf-8" },
        }),
      ),
    );

    await expect(downloadRunFindingsCsv("run-1")).rejects.toThrow(/text\/html/);

    expect(triggerBrowserBlobDownload).not.toHaveBeenCalled();
  });


  it("does not save a 200 application/json problem as findings CSV", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () =>
        new Response("{\"title\":\"blocked\"}", {
          status: 200,
          headers: { "Content-Type": "application/json" },
        }),
      ),
    );

    await expect(downloadRunFindingsCsv("run-1")).rejects.toThrow(/problem response/);

    expect(triggerBrowserBlobDownload).not.toHaveBeenCalled();
  });

  it("still downloads when content type is text/csv with charset", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () =>
        new Response("findingId,title\nf-1,Example", {
          status: 200,
          headers: { "Content-Type": "text/csv; charset=utf-8" },
        }),
      ),
    );

    await downloadRunFindingsCsv("run-1");

    expect(triggerBrowserBlobDownload).toHaveBeenCalledTimes(1);
    expect(triggerBrowserBlobDownload.mock.calls[0]?.[1]).toBe("architecture-run-run-1-findings.csv");
  });
});
