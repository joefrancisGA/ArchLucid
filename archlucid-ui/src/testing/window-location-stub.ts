/**
 * Test-only replacement for assigning a stand-in over `window.location`.
 *
 * jsdom keeps one Location on the window for the file. A spec that installs a
 * plain object and never puts the original back makes later tests read that
 * stub (a leftover `replace`, `assign`, or `pathname`). The first call captures
 * the real Location; `restoreWindowLocation` puts that same object back.
 * `vitest.setup.ts` calls restore after every test. This module also registers
 * that restore, so the saved Location is cleared even when the setup import
 * and a spec import are separate copies.
 */
import { afterEach } from "vitest";

let originalLocation: Location | null = null;

export function stubWindowLocation(value: object | null): void {
  if (value == null) {
    throw new Error("A window.location stub requires a value object.");
  }

  if (originalLocation == null) {
    originalLocation = window.location;
  }

  Object.defineProperty(window, "location", {
    configurable: true,
    writable: true,
    value,
  });
}

export function restoreWindowLocation(): void {
  if (originalLocation == null) {
    return;
  }

  const saved: Location = originalLocation;
  originalLocation = null;

  Object.defineProperty(window, "location", {
    configurable: true,
    value: saved,
  });
}

afterEach(() => {
  restoreWindowLocation();
});
