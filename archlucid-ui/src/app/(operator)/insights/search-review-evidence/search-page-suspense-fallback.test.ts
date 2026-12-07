import { readFileSync } from "node:fs";
import { join } from "node:path";

import { describe, expect, it } from "vitest";

const PAGE_SOURCE = readFileSync(
  join(process.cwd(), "src/app/(operator)/insights/search-review-evidence/page.tsx"),
  "utf8",
);

describe("SearchPage Suspense fallback (ASPECTS-FE-D-44685)", () => {
  it("preserves search chrome while client children suspend", () => {
    expect(PAGE_SOURCE).toContain('import { SearchPageSkeleton } from "./_sections/SearchPageSkeleton"');
    expect(PAGE_SOURCE).toMatch(/<Suspense fallback=\{<SearchPageSkeleton\s*\/>\}>/);
    expect(PAGE_SOURCE).not.toContain("fallback={null}");
  });
});