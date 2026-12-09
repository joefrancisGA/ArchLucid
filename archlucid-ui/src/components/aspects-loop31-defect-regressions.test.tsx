import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, expect, it } from "vitest";

describe("ASPECTS-FE-D-48286-artifact-single-download-blocks-octet-stream", () => {
  it("passes octet-stream content-type guard prefixes for single artifact downloads", () => {
    const source = readFileSync(
      join(__dirname, "../lib/api/downloads-blob-trigger-artifact-single.ts"),
      "utf8",
    );

    expect(source).toContain('expectedContentTypePrefixes: ["application/octet-stream", "application/json"]');
  });
});