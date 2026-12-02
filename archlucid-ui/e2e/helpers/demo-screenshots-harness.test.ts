import { mkdtempSync, readFileSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { expect, it } from "vitest";

import { writeDemoScreenshotsReports } from "./demo-screenshots-harness";

it("keeps each multiline preflight check and screenshot issue in one Markdown table row", () => {
  const outDir = mkdtempSync(join(tmpdir(), "demo-screenshot-report-"));
  try {
    writeDemoScreenshotsReports(outDir, {
      generatedAtUtc: "2026-01-01T00:00:00.000Z",
      uiBaseUrl: "http://example.test",
      apiBaseUrl: "http://example.test",
      viewport: { width: 800, height: 600 },
      preflight: {
        ok: false,
        checks: [{ name: "API | health", ok: false, detail: "first|part\r\nsecond\\part" }],
        alertsDemoReady: false,
        alertCount: 0,
      },
      routes: [{
        route: "/welcome",
        path: "/welcome",
        screenshotFile: null,
        status: "fail",
        issues: ["alpha|beta\ngamma"],
      }],
      exitFailedRouteCount: 1,
    });

    const markdown = readFileSync(join(outDir, "report.md"), "utf8").split(/\r?\n/);
    expect(markdown.some((line) => line.startsWith("| API \\| health | false | first\\|part") &&
      line.endsWith("second\\\\part |"))).toBe(true);
    expect(markdown.some((line) => line.endsWith("| **fail** | alpha\\|beta gamma |"))).toBe(true);
  } finally {
    rmSync(outDir, { recursive: true, force: true });
  }
});
