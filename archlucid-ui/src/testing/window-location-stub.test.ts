import { readdirSync, readFileSync, statSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

import { restoreWindowLocation, stubWindowLocation } from "@/testing/window-location-stub";

const srcRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const jsdomLocation = window.location;

// Split so this file does not contain the raw defineProperty call the scan rejects.
const locationStubMarkers = [
  "Object.defineProperty(window, " + '"location"',
  "Object.defineProperty(window, " + "'location'",
];

describe("window location stub", () => {
  it("requires a value object", () => {
    expect(() => stubWindowLocation(null)).toThrow(/value object/);
  });

  it("installs the stub for the test body", () => {
    stubWindowLocation({ pathname: "/auth/bootstrap" });

    expect(window.location.pathname).toBe("/auth/bootstrap");
  });

  it("puts the jsdom Location back after the previous test", () => {
    expect(window.location).toBe(jsdomLocation);
  });

  it("restores the captured Location when a later stub replaces it", () => {
    const real = window.location;

    stubWindowLocation({ pathname: "/first" });
    stubWindowLocation({ pathname: "/second" });

    expect(window.location.pathname).toBe("/second");

    restoreWindowLocation();

    expect(window.location).toBe(real);
  });

  it("leaves the jsdom Location alone when no stub was installed", () => {
    const real = window.location;

    restoreWindowLocation();

    expect(window.location).toBe(real);
  });

  it("rejects raw window.location defineProperty outside the helper", () => {
    const offenders: string[] = [];

    collectLocationStubOffenders(srcRoot, offenders);

    expect(offenders).toEqual([]);
  });

  it("restores location from the shared vitest setup", () => {
    const setupPath = path.resolve(srcRoot, "..", "vitest.setup.ts");
    const setupSource = readFileSync(setupPath, "utf8");

    expect(setupSource).toContain("restoreWindowLocation()");
  });
});

function collectLocationStubOffenders(directory: string, offenders: string[]): void {
  for (const entry of readdirSync(directory)) {
    const fullPath = path.join(directory, entry);
    const isDirectory = statSync(fullPath).isDirectory();

    if (isDirectory) {
      if (entry === "node_modules" || entry === "dist") {
        continue;
      }

      collectLocationStubOffenders(fullPath, offenders);
      continue;
    }

    if (!isTypeScriptSource(entry) || entry === "window-location-stub.ts") {
      continue;
    }

    const source = readFileSync(fullPath, "utf8");

    if (locationStubMarkers.some((marker) => source.includes(marker))) {
      offenders.push(path.relative(srcRoot, fullPath));
    }
  }
}

function isTypeScriptSource(entry: string): boolean {
  if (entry.endsWith(".ts") || entry.endsWith(".tsx")) {
    return true;
  }

  return false;
}
