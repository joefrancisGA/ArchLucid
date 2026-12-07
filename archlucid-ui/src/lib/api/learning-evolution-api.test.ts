import { afterEach, describe, expect, it, vi } from "vitest";

import { ApiRequestError } from "@/lib/api-request-error";

import { getLatestLearningProfile } from "./learning-evolution-api";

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

describe("getLatestLearningProfile rejects HTML 200 bodies as ApiRequestError", () => {
  it("does not throw SyntaxError when a 200 login page is returned", async () => {
    installHtmlOkFetch();

    await expect(getLatestLearningProfile()).rejects.toMatchObject({
      name: "ApiRequestError",
      httpStatus: 200,
    });
    await expect(getLatestLearningProfile()).rejects.toBeInstanceOf(ApiRequestError);
    await expect(getLatestLearningProfile()).rejects.not.toBeInstanceOf(SyntaxError);
  });

  it("preserves the request correlation id on an HTML 200", async () => {
    installHtmlOkFetch();

    try {
      await getLatestLearningProfile();
      throw new Error("expected getLatestLearningProfile to reject");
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

  it("returns null when the latest profile is missing", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(async () => new Response("", { status: 404, statusText: "Not Found" })),
    );

    await expect(getLatestLearningProfile()).resolves.toBeNull();
  });

  it("returns a recognized learning profile JSON body", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn(
        async () =>
          new Response(JSON.stringify({ generatedUtc: "2026-12-06T00:00:00Z" }), {
            status: 200,
            headers: { "Content-Type": "application/json" },
          }),
      ),
    );

    await expect(getLatestLearningProfile()).resolves.toMatchObject({
      generatedUtc: "2026-12-06T00:00:00Z",
    });
  });
});
