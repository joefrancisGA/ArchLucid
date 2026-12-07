import { afterEach, describe, expect, it, vi } from "vitest";

import { ApiRequestError } from "@/lib/api-request-error";
import { apiGet, apiPatchJson, apiPostJson, apiPutJson } from "@/lib/api/http";

function installHtmlOkFetch(): ReturnType<typeof vi.fn> {
  const fetchMock = vi.fn(
    async () =>
      new Response("<!doctype html><html><title>Sign in</title></html>", {
        status: 200,
        statusText: "OK",
        headers: { "Content-Type": "text/html; charset=utf-8" },
      }),
  );
  vi.stubGlobal("fetch", fetchMock);

  return fetchMock;
}

afterEach(() => {
  vi.unstubAllGlobals();
});

describe("JSON HTTP verbs reject HTML 200 bodies as ApiRequestError", () => {
  it("apiGet does not throw SyntaxError when a 200 login page is returned", async () => {
    installHtmlOkFetch();

    await expect(apiGet("/v1/version")).rejects.toMatchObject({
      name: "ApiRequestError",
      httpStatus: 200,
    });
    await expect(apiGet("/v1/version")).rejects.toBeInstanceOf(ApiRequestError);
    await expect(apiGet("/v1/version")).rejects.not.toBeInstanceOf(SyntaxError);
  });

  it("apiGet preserves the request correlation id on an HTML 200", async () => {
    installHtmlOkFetch();

    try {
      await apiGet("/v1/version");
      throw new Error("expected apiGet to reject");
    } catch (error: unknown) {
      expect(error).toBeInstanceOf(ApiRequestError);

      if (!(error instanceof ApiRequestError)) {
        return;
      }

      expect(error.correlationId).toMatch(
        /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i,
      );
    }
  });

  it("apiPostJson does not throw SyntaxError when a 200 login page is returned", async () => {
    installHtmlOkFetch();

    await expect(apiPostJson("/v1/architecture/request", {})).rejects.toBeInstanceOf(ApiRequestError);
    await expect(apiPostJson("/v1/architecture/request", {})).rejects.not.toBeInstanceOf(SyntaxError);
  });

  it("apiPatchJson does not throw SyntaxError when a 200 login page is returned", async () => {
    installHtmlOkFetch();

    await expect(apiPatchJson("/v1/user/preferences", {})).rejects.toBeInstanceOf(ApiRequestError);
  });

  it("apiPutJson does not throw SyntaxError when a 200 login page is returned", async () => {
    installHtmlOkFetch();

    await expect(apiPutJson("/v1/user/preferences/time-zone", { timeZone: "UTC" })).rejects.toBeInstanceOf(
      ApiRequestError,
    );
  });

  it("apiPutJson still treats an empty 200 body as success", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () => new Response("", { status: 200, headers: { "Content-Type": "application/json" } })),
    );

    await expect(apiPutJson("/v1/user/preferences/time-zone", { timeZone: "UTC" })).resolves.toBeUndefined();
  });
});
