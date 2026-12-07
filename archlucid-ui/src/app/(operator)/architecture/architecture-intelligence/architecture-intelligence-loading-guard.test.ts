import { readFileSync } from "node:fs";
import { join } from "node:path";

import { describe, expect, it } from "vitest";

const LOADING_PATH = join(
  process.cwd(),
  "src/app/(operator)/architecture/architecture-intelligence/loading.tsx",
);
const PAGE_PATH = join(
  process.cwd(),
  "src/app/(operator)/architecture/architecture-intelligence/page.tsx",
);

describe("architecture-intelligence loading route", () => {
  it("uses ArchitectureIntelligencePageSkeleton to match Suspense fallback", () => {
    const loadingSource = readFileSync(LOADING_PATH, "utf8");
    const pageSource = readFileSync(PAGE_PATH, "utf8");

    expect(loadingSource).toContain("ArchitectureIntelligencePageSkeleton");
    expect(loadingSource).not.toContain("GenericPageSkeleton");
    expect(pageSource).toContain("<ArchitectureIntelligencePageSkeleton />");
  });
});