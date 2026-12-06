import { afterEach, describe, expect, it, vi } from "vitest";

import { ApiRequestError } from "@/lib/api-request-error";

import { revokeArchitectureShare } from "./architecture-share-api";
import { fetchBackgroundJobResultJson } from "./background-jobs-api";
import { completeItsmAtlassianOAuthConsent } from "./itsm-outbound-connections-oauth";
import { getDemoExplain } from "./pilots-marketing";
import { rebuildLearningProfile, replayRun } from "./recommendation-replay-api";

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

describe("direct-fetch JSON callers reject HTML 200 bodies as ApiRequestError", () => {
  it("completeItsmAtlassianOAuthConsent does not throw SyntaxError on a 200 login page", async () => {
    installHtmlOkFetch();

    await expect(
      completeItsmAtlassianOAuthConsent({ code: "auth-code", state: "oauth-state" }),
    ).rejects.toBeInstanceOf(ApiRequestError);
    await expect(
      completeItsmAtlassianOAuthConsent({ code: "auth-code", state: "oauth-state" }),
    ).rejects.not.toBeInstanceOf(SyntaxError);
  });

  it("revokeArchitectureShare does not throw SyntaxError on a 200 login page", async () => {
    installHtmlOkFetch();

    await expect(revokeArchitectureShare("architecture-1", "actor-oid-1")).rejects.toBeInstanceOf(
      ApiRequestError,
    );
  });

  it("fetchBackgroundJobResultJson preserves correlation instead of a generic JSON error", async () => {
    installHtmlOkFetch();

    try {
      await fetchBackgroundJobResultJson("job-1");
      throw new Error("expected fetchBackgroundJobResultJson to reject");
    } catch (error: unknown) {
      expect(error).toBeInstanceOf(ApiRequestError);

      if (!(error instanceof ApiRequestError)) {
        return;
      }

      expect(error.httpStatus).toBe(200);
      expect(error.correlationId).toMatch(
        /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i,
      );
      expect(error.message).not.toBe("Background job result was not valid JSON.");
    }
  });

  it("getDemoExplain does not throw SyntaxError on a 200 login page", async () => {
    installHtmlOkFetch();

    await expect(getDemoExplain()).rejects.toBeInstanceOf(ApiRequestError);
  });

  it("rebuildLearningProfile does not surface a JSON SyntaxError on a 200 login page", async () => {
    installHtmlOkFetch();

    await expect(rebuildLearningProfile()).rejects.toThrow("Request failed (200 OK)");
    await expect(rebuildLearningProfile()).rejects.not.toBeInstanceOf(SyntaxError);
  });

  it("replayRun does not surface a JSON SyntaxError on a 200 login page", async () => {
    installHtmlOkFetch();

    await expect(
      replayRun("00000000-0000-0000-0000-000000000001", "ReconstructOnly"),
    ).rejects.toThrow("Request failed (200 OK)");
  });
});
