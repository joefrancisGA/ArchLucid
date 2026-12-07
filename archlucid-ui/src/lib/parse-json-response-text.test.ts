import { describe, expect, it } from "vitest";

import { tryParseJsonResponseText } from "@/lib/parse-json-response-text";

describe("tryParseJsonResponseText", () => {
  it("returns null for empty or whitespace-only bodies", () => {
    expect(tryParseJsonResponseText("")).toBeNull();
    expect(tryParseJsonResponseText("   ")).toBeNull();
  });

  it("parses valid JSON payloads", () => {
    expect(tryParseJsonResponseText<{ hasBaselineArtifacts: boolean }>('{"hasBaselineArtifacts":false}')).toEqual({
      hasBaselineArtifacts: false,
    });
  });

  it("returns null for HTML and other non-JSON bodies", () => {
    expect(tryParseJsonResponseText("<!doctype html><html></html>")).toBeNull();
    expect(tryParseJsonResponseText("{not-json")).toBeNull();
  });
});
