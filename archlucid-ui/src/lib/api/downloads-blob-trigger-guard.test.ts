import { describe, expect, it } from "vitest";

import { assertBinaryDownloadContentType } from "./downloads-blob-trigger-guard";

describe("assertBinaryDownloadContentType", () => {
  it("accepts text/markdown with a charset suffix for manifest exports", () => {
    const response = new Response("# markdown", {
      status: 200,
      headers: { "Content-Type": "text/markdown; charset=utf-8" },
    });

    expect(() => assertBinaryDownloadContentType(response, ["text/markdown"])).not.toThrow();
  });
});
