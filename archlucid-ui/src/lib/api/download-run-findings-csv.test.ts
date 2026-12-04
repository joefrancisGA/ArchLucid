import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const clickDownload = vi.fn<(this: HTMLAnchorElement) => void>();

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
  beforeEach(() => {
    const originalUrl = URL;
    vi.stubGlobal("URL", class extends originalUrl {
      static override createObjectURL = () => "blob:http://localhost/findings-csv";
      static override revokeObjectURL = () => {};
    });
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(clickDownload);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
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

    expect(clickDownload).not.toHaveBeenCalled();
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

    expect(clickDownload).not.toHaveBeenCalled();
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

    expect(clickDownload).toHaveBeenCalledTimes(1);
    expect(clickDownload.mock.contexts[0]?.download).toBe("architecture-run-run-1-findings.csv");
  });
});
