import { describe, expect, it } from "vitest";

import { pushBulletLines } from "@/lib/export-markdown-text";

describe("export-markdown-text", () => {
  it("normalizes Unicode whitespace without losing surrounding text", () => {
    const lines: string[] = [];
    pushBulletLines(lines, ["東京🚀\u00a0\u2003résumé"]);

    expect(lines).toEqual(["- 東京🚀 résumé"]);
  });

  it("emits stored-empty copy for blank string list entries (P-09)", () => {
    const lines: string[] = [];

    pushBulletLines(lines, ["", "keep"]);

    expect(lines).toEqual(["- Entry was stored empty.", "- keep"]);
  });
});
