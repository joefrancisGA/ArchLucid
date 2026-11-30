import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round172 CE+AR pairing mounted contract", () => {
  it("wraps digests and findings header substrates; orders factory CE before AR", () => {
    const digests = readUiSource("components/digests/DigestsBrowseContent.tsx");
    expect(digests).toContain('testId="digests-browse-cutting-edge-substrate"');
    expect(digests).toContain('testId="digests-browse-agent-readiness-substrate"');
    const digestsCe = digests.indexOf('testId="digests-browse-cutting-edge-substrate"');
    expect(digests.lastIndexOf("<>", digestsCe)).toBeGreaterThan(-1);

    const findings = readUiSource("app/(operator)/governance/findings/GovernanceFindingsQueueHeader.tsx");
    expect(findings).toContain("governance-findings-agent-readiness-substrate");

    const factory = readUiSource("app/(operator)/governance/remediation-factory/RemediationFactoryClient.tsx");
    const factoryCe = factory.indexOf('testId="remediation-factory-cutting-edge-substrate"');
    const factoryAr = factory.indexOf('testId="remediation-factory-agent-readiness-substrate"');
    expect(factoryCe).toBeGreaterThan(-1);
    expect(factoryAr).toBeGreaterThan(factoryCe);
  });
});
