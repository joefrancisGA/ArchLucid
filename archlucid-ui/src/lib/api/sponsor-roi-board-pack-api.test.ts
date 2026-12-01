import { afterEach, describe, expect, it, vi } from "vitest";

const triggerBrowserBlobDownload = vi.hoisted(() => vi.fn(async () => undefined));

vi.mock("./downloads-blob-trigger-browser", () => ({
  triggerBrowserBlobDownload: (...args: unknown[]) => triggerBrowserBlobDownload(...args),
}));

vi.mock("@/lib/proxy-fetch-registration-scope", () => ({
  mergeRegistrationScopeForProxy: (init: RequestInit) => init,
}));

import { downloadSponsorRoiBoardPack } from "./sponsor-roi-board-pack-api";

describe("downloadSponsorRoiBoardPack", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    triggerBrowserBlobDownload.mockClear();
  });

  it("does not save a 200 HTML page as a PDF board pack", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () =>
        new Response("<!doctype html><html></html>", {
          status: 200,
          headers: { "Content-Type": "text/html; charset=utf-8" },
        }),
      ),
    );

    await expect(downloadSponsorRoiBoardPack({ format: "pdf" })).rejects.toThrow(/text\/html/);

    expect(triggerBrowserBlobDownload).not.toHaveBeenCalled();
  });

  it("does not save a 200 HTML page as a markdown board pack", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () =>
        new Response("<!doctype html><html></html>", {
          status: 200,
          headers: { "Content-Type": "text/html; charset=utf-8" },
        }),
      ),
    );

    await expect(downloadSponsorRoiBoardPack({ format: "md" })).rejects.toThrow(/text\/html/);

    expect(triggerBrowserBlobDownload).not.toHaveBeenCalled();
  });

  it("still downloads when PDF content type matches", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () =>
        new Response("%PDF-1.4", {
          status: 200,
          headers: { "Content-Type": "application/pdf" },
        }),
      ),
    );

    await downloadSponsorRoiBoardPack({ format: "pdf" });

    expect(triggerBrowserBlobDownload).toHaveBeenCalledTimes(1);
    expect(triggerBrowserBlobDownload.mock.calls[0]?.[1]).toBe("sponsor-roi-board-pack.pdf");
  });
});
