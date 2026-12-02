import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

function readUiSource(relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(import.meta.url)), "..", relativePath), "utf8");
}

describe("score lift round195 meeting packet prerequisite mounted contract", () => {
  it("mounts named prerequisite lines on blocked meeting packet print and package print", () => {
    const packetSource = readUiSource("components/reviews/ReviewMeetingPacketButton.tsx");
    const printSource = readUiSource("components/reviews/PackagePrintButton.tsx");

    expect(packetSource).toContain('testIdSuffix="meeting-packet-print"');
    expect(packetSource).toContain('testIdSuffix="meeting-packet-export"');
    expect(printSource).toContain('testIdSuffix="package-print"');

    expect(packetSource).toMatch(
      /<RunDetailDeliverablesBlockedPrerequisiteLine\b[\s\S]*?\bpackageSealed=\{false\}/,
    );
    expect(printSource).toMatch(
      /<RunDetailDeliverablesBlockedPrerequisiteLine\b[\s\S]*?\bpackageSealed=\{false\}/,
    );
  });
});
