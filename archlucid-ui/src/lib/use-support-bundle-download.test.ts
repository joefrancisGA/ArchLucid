import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useSupportBundleDownload } from "./use-support-bundle-download";

const fetchResponse = vi.fn<typeof fetch>();
const clickDownload = vi.fn<(this: HTMLAnchorElement) => void>();

describe("useSupportBundleDownload", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.stubGlobal("fetch", fetchResponse);
    const originalUrl = URL;
    vi.stubGlobal("URL", class extends originalUrl {
      static override createObjectURL = () => "blob:http://localhost/support-bundle";
      static override revokeObjectURL = () => {};
    });
    vi.spyOn(HTMLAnchorElement.prototype, "click").mockImplementation(clickDownload);
    document.body.innerHTML = "";
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it("does not save a 200 HTML response as the support bundle zip", async () => {
    fetchResponse.mockResolvedValueOnce(
      new Response("<!doctype html><html></html>", {
        status: 200,
        headers: { "Content-Type": "text/html; charset=utf-8" },
      }),
    );

    const { result } = renderHook(() => useSupportBundleDownload());

    await act(async () => {
      await result.current.onDownload();
    });

    expect(result.current.bundleStatus).toBe("failed");
    expect(result.current.error).toMatch(/unexpected content type/i);
    expect(clickDownload).not.toHaveBeenCalled();
  });
});
