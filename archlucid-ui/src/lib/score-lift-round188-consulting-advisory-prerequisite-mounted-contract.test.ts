import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

const MOUNTS = [
  ["components/ConsultingDocxExportButton.tsx", "consulting-docx"],
  ["components/ReviewBoardWhitelabelConsultingExportButton.tsx", "whitelabel-consulting"],
  ["components/ExportTerraformAdvisoryButton.tsx", "terraform-advisory"],
] as const;

describe("score lift round188 consulting advisory prerequisite mounted contract", () => {
  it("mounts the named prerequisite line on blocked consulting and advisory exports", () => {
    for (const [relativePath, suffix] of MOUNTS) {
      const source = readUiSource(relativePath);
      expect(source).toContain("RunDetailDeliverablesBlockedPrerequisiteLine");
      expect(source).toContain(`testIdSuffix="${suffix}"`);
      expect(source).toContain("runCollateralExportBlockedBecauseUnsealed");
    }
  });
});
