import { readFileSync } from "node:fs";
import { join } from "node:path";

import { describe, expect, it } from "vitest";

const PAGE_PATH = join(
  process.cwd(),
  "src/app/(operator)/architecture/architectures/[architectureId]/drafts/[draftId]/page.tsx",
);

describe("nested architecture draft page route", () => {
  it("decodes and resolves architecture segment before parentArchitectureId checks", () => {
    const source = readFileSync(PAGE_PATH, "utf8");

    expect(source).toContain("decodeURIComponent");
    expect(source).toContain("resolveArchitectureRouteSegment");
    expect(source).toContain('resolved.kind !== "identity"');
    expect(source).toContain("parentArchitectureId !== architectureId");
    expect(source).not.toMatch(/parentArchitectureId[^\n]+architectureId\.trim\(\)/);
  });
});