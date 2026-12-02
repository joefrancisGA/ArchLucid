import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { downloadHelpTopicPdf } from "./help-topic-pdf-download";

vi.mock("@/lib/proxy-fetch-registration-scope", () => ({
  mergeRegistrationScopeForProxy: (init: RequestInit) => init,
}));

vi.mock("@/lib/api/http", () => ({
  applyCorrelationHeaders: (headers: Headers) => ({ headers, correlationId: "corr-1" }),
  ensureOidcBearerReady: vi.fn(),
  isBrowser: () => true,
  throwApiRequestError: vi.fn(),
}));

vi.mock("@/lib/correlation", () => ({
  captureTraceContextFromResponse: vi.fn(),
}));

const fetchResponse = vi.fn<typeof fetch>();
const clickDownload = vi.fn<(this: HTMLAnchorElement) => void>();

describe("downloadHelpTopicPdf", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.stubGlobal("fetch", fetchResponse);
    const originalUrl = URL;
    vi.stubGlobal("URL", class extends originalUrl {
      static override createObjectURL = () => "blob:http://localhost/help-pdf";
      static override revokeObjectURL = () => {};
    });
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(clickDownload);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it("does not save a 200 HTML page as the help topic PDF", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("<!doctype html><html></html>", {
        status: 200,
        headers: { "Content-Type": "text/html; charset=utf-8" },
      }),
    );

    await expect(downloadHelpTopicPdf("connect-aws")).rejects.toThrow(/unexpected content type/i);
    expect(clickDownload).not.toHaveBeenCalled();
  });
});
