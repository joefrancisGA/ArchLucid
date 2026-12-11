import { readdirSync, readFileSync, statSync } from "node:fs";
import { join, relative } from "node:path";

import { describe, expect, it } from "vitest";

import { scanFileForVagueConnectionCopy, scanLineForVagueConnectionCopy } from "@/lib/connection-type-copy-guard";

const LIB_ROOT = join(process.cwd(), "src/lib");

function walkTsFiles(directory: string, matches: (name: string) => boolean, out: string[] = []): string[] {
  for (const entry of readdirSync(directory)) {
    const fullPath = join(directory, entry);
    const stat = statSync(fullPath);

    if (stat.isDirectory()) {
      walkTsFiles(fullPath, matches, out);
      continue;
    }

    if (!entry.endsWith(".ts") || entry.endsWith(".test.ts")) {
      continue;
    }

    if (matches(entry) || matches(fullPath)) {
      out.push(fullPath);
    }
  }

  return out;
}

function isGuardTarget(filePath: string): boolean {
  const normalized = filePath.replaceAll("\\", "/");

  if (normalized.includes("/connect-") && normalized.endsWith("-help-content.ts")) {
    return true;
  }

  if (normalized.endsWith("-copy.ts") || normalized.includes("-copy/")) {
    return true;
  }

  if (normalized.includes("/contextual-help/cloud-connections-integration-rows.ts")) {
    return true;
  }

  return [
    "azure-boards-connection-status.ts",
    "azure-boards-stored-health.ts",
    "cloud-first-inventory-coach.ts",
    "workspace-ai-availability.ts",
    "simulator-mode-chrome-copy.ts",
    "resolve-shell-ai-readiness-recovery-steps.ts",
    "review-failure-recovery-role-copy.ts",
    "servicenow-integration-present.ts",
    "jira-integration-present.ts",
    "-permissions-manifest.ts",
  ].some((name) => normalized.endsWith(name) || normalized.includes(name));
}

describe("connection-type-copy-guard", () => {
  it("flags bare the connection phrasing", () => {
    expect(scanLineForVagueConnectionCopy('return "The connection is optional.";')).toContain("the-connection");
    expect(
      scanLineForVagueConnectionCopy('return "The Azure cloud connection is optional.";'),
    ).toEqual([]);
  });

  it("keeps buyer integration copy free of vague connection phrasing", () => {
    const targets = walkTsFiles(LIB_ROOT, isGuardTarget);
    const violations = targets.flatMap((filePath) => {
      const content = readFileSync(filePath, "utf8");
      return scanFileForVagueConnectionCopy(relative(process.cwd(), filePath), content);
    });

    if (violations.length > 0) {
      const sample = violations
        .slice(0, 12)
        .map((v) => `${v.patternId} @ ${v.lineNumber}: ${v.excerpt}`)
        .join("\n");

      expect.fail(`Vague connection copy (${violations.length}):\n${sample}`);
    }

    expect(targets.length).toBeGreaterThan(40);
  });
});