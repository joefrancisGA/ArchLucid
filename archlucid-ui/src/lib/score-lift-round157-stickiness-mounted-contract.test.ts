import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round157 stickiness mounted contract", () => {
  it("mounts stickiness parity on home, factory, and pilot decision", () => {
    const home = readUiSource("components/product-line/SecureNowReturnHomeSection.tsx");
    expect(home).toContain("securenow-return-home-canonical-fallback");
    expect(home).toContain("countSecureNowOpenDiagramQuestions");
    expect(home).toContain("listSecureNowQuestions");

  const factory = readUiSource("app/(operator)/governance/remediation-factory/RemediationFactoryClient.tsx");
    expect(factory).toContain('testIdPrefix="remediation-factory-ranked-paths"');
    expect(factory).toContain('testIdPrefix="remediation-factory-attack-path"');
    expect(factory).toContain("showWatchedPathPin={productLine === \"security\"}");

    const rankedTable = readUiSource("app/(operator)/governance/remediation-factory/RemediationFactoryRankedPathsTable.tsx");
    expect(rankedTable).toContain("showWatchedPathPin");
    expect(rankedTable).toContain("SecureNowPinPathButton");

    const pilot = readUiSource("app/(operator)/administration/securenow-pilot-decision/SecureNowPilotDecisionPageView.tsx");
    expect(pilot).toContain('testIdPrefix="securenow-pilot-decision"');
  });
});
