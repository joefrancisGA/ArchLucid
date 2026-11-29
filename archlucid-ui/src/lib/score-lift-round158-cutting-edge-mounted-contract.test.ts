import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round158 cutting-edge mounted contract", () => {
  it("mounts cutting-edge substrate on infrastructure Ask and factory header", () => {
    const ask = readUiSource("app/(operator)/governance/infrastructure/ask/InfrastructureAskClient.tsx");
    expect(ask).toContain('testId="infra-ask-cutting-edge-substrate"');
    expect(ask).toContain("infra-ask-ranked-path-topic-gate");

    const factory = readUiSource("app/(operator)/governance/remediation-factory/RemediationFactoryClient.tsx");
    expect(factory).toContain('testId="remediation-factory-cutting-edge-substrate"');
    expect(factory).toContain("remediation-ranked-paths-cutting-edge-substrate");
  });
});
