import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round201 light desk 35 mounted contract", () => {
  it("mounts Azure day-2 checklist on SecureNow home overview", () => {
    const overview = readUiSource(
      "app/(operator)/governance/infrastructure/_sections/InfrastructureOverviewClient.tsx",
    );
    expect(overview).toContain("SecureNowAzureCompatibilityDay2ChecklistPanel");
    const panel = readUiSource("components/product-line/SecureNowAzureCompatibilityDay2ChecklistPanel.tsx");
    expect(panel).toContain('data-testid="securenow-azure-compatibility-day2-checklist"');
  });
});