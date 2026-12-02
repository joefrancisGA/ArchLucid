import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { downloadTraceabilityBundleWithWorkingGate } from "./traceability-bundle-download";

vi.mock("@/lib/proxy-fetch-registration-scope", () => ({
  mergeRegistrationScopeForProxy: (init: RequestInit) => init,
}));

vi.mock("@/lib/api/downloads-blob-urls", () => ({
  getTraceabilityBundleDownloadUrl: (runId: string) => `/api/proxy/traceability/${runId}`,
}));

const fetchResponse = vi.fn<typeof fetch>();
const clickDownload = vi.fn<(this: HTMLAnchorElement) => void>();

describe("downloadTraceabilityBundleWithWorkingGate", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.stubGlobal("fetch", fetchResponse);
    const originalUrl = URL;
    vi.stubGlobal("URL", class extends originalUrl {
      static override createObjectURL = () => "blob:http://localhost/traceability";
      static override revokeObjectURL = () => {};
    });
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(clickDownload);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it("does not save a 200 HTML page as the traceability zip", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("<!doctype html><html></html>", {
        status: 200,
        headers: { "Content-Type": "text/html; charset=utf-8" },
      }),
    );

    await expect(
      downloadTraceabilityBundleWithWorkingGate({
        runId: "run-1",
        workingDesk: false,
        skipVerify: true,
      }),
    ).rejects.toThrow(/unexpected content type/i);
    expect(clickDownload).not.toHaveBeenCalled();
  });
});
