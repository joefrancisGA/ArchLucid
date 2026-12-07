import { readFileSync } from "node:fs";
import { join } from "node:path";
import { describe, expect, it } from "vitest";

describe("SidebarNav demo UI alignment", () => {
  it("passes resolvedDemoUi into SidebarNavCluster for collapse-consistent gating", () => {
    const source = readFileSync(
      join(process.cwd(), "src/components/SidebarNav.tsx"),
      "utf8",
    );

    expect(source).toContain("demoUi={resolvedDemoUi}");
    expect(source).not.toMatch(/demoUi=\{demoUi\}/);
  });
});