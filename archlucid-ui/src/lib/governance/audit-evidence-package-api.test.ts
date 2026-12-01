import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { downloadAuditEvidencePackageZip } from "./audit-evidence-package-api";

vi.mock("@/lib/proxy-fetch-registration-scope", () => ({
  mergeRegistrationScopeForProxy: (init: RequestInit) => init,
}));

const fetchResponse = vi.fn<typeof fetch>();
const clickDownload = vi.fn<(this: HTMLAnchorElement) => void>();

describe("downloadAuditEvidencePackageZip", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.stubGlobal("fetch", fetchResponse);
    const originalUrl = URL;
    vi.stubGlobal("URL", class extends originalUrl {
      static override createObjectURL = () => "blob:http://localhost/audit-evidence";
      static override revokeObjectURL = () => {};
    });
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(clickDownload);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it("does not save a 200 HTML page as the audit evidence package zip", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("<!doctype html><html></html>", {
        status: 200,
        headers: { "Content-Type": "text/html; charset=utf-8" },
      }),
    );

    await expect(downloadAuditEvidencePackageZip("assessment-1", "snapshot-1")).rejects.toThrow(
      /unexpected content type/i,
    );
    expect(clickDownload).not.toHaveBeenCalled();
  });

  it("preserves downloads of actual zip responses", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("PK", {
        status: 200,
        headers: { "Content-Type": "application/zip" },
      }),
    );

    await downloadAuditEvidencePackageZip("assessment-1", "snapshot-1");
    expect(clickDownload).toHaveBeenCalledOnce();
    expect(clickDownload.mock.contexts[0].download).toBe("audit-evidence-snapshot-1.zip");
  });
});
