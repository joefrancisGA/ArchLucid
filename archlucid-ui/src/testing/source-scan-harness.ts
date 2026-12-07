import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

import { expect } from "vitest";

import {
  resolveSourceScanTargetPath,
  type SourceScanTargetId,
} from "./source-scan-targets";

/** Reads UTF-8 source for a registered scan target (path lives in source-scan-targets.ts). */
export function readRegisteredSource(targetId: SourceScanTargetId): string {
  return readFileSync(resolveSourceScanTargetPath(targetId), "utf8");
}

/** Page-view composition root plus the shell that owns first-screen chrome. */
export function readRunDetailPageViewFamilySource(): string {
  return [
    readRegisteredSource("run-detail-page-view"),
    readRegisteredSource("run-detail-page-view-shell"),
  ].join("\n");
}

/** Tabbed workspace wrapper plus the shell and panel resolver that own tab markup. */
export function readRunDetailTabbedWorkspaceFamilySource(): string {
  return [
    readRegisteredSource("run-detail-tabbed-workspace"),
    readRegisteredSource("run-detail-tabbed-workspace-shell"),
    readRegisteredSource("run-detail-tabbed-workspace-resolve"),
    readRegisteredSource("run-detail-tabbed-workspace-overview-shell"),
  ].join("\n");
}

/**
 * Reads a file next to the calling test module.
 * Prefer {@link readRegisteredSource} when multiple tests scan the same product file.
 */
export function readSiblingSource(importMetaUrl: string, relativePath: string): string {
  return readFileSync(join(dirname(fileURLToPath(importMetaUrl)), relativePath), "utf8");
}

/** Reads a path under the archlucid-ui package root (Vitest cwd). */
export function readPackageSource(relativeFromPackageRoot: string): string {
  return readFileSync(join(process.cwd(), relativeFromPackageRoot), "utf8");
}

/** Reads a path under archlucid-ui/src. */
export function readUiSrcSource(relativeFromSrc: string): string {
  return readFileSync(join(process.cwd(), "src", relativeFromSrc), "utf8");
}

/** Asserts source text contains a needle; failure message includes the target label. */
export function expectSourceContains(
  source: string,
  needle: string,
  label: string = "source",
): void {
  expect(source, `${label} should contain ${JSON.stringify(needle)}`).toContain(needle);
}

/** Asserts source text does not contain a needle. */
export function expectSourceNotContains(
  source: string,
  needle: string,
  label: string = "source",
): void {
  expect(source, `${label} should not contain ${JSON.stringify(needle)}`).not.toContain(needle);
}

/** Asserts source text matches a regex. */
export function expectSourceMatches(
  source: string,
  pattern: RegExp,
  label: string = "source",
): void {
  expect(source, `${label} should match ${pattern}`).toMatch(pattern);
}

/** Asserts source text does not match a regex. */
export function expectSourceNotMatches(
  source: string,
  pattern: RegExp,
  label: string = "source",
): void {
  expect(source, `${label} should not match ${pattern}`).not.toMatch(pattern);
}

function escapeRegExpLiteral(value: string): string {
  return value.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

/**
 * Bans any non-`import type` static import of `modulePath` (PP-01 / PP-02 First Load guards).
 * Allows `import type … from "…"`. Rejects default/named/namespace/side-effect imports and
 * aliased defaults — anything that can pull the module into the runtime graph.
 * Quote style: open/close must match via backreference (`"`…`"` or `'…'`).
 */
export function assertNoValueImportFromModule(source: string, modulePath: string): void {
  const escapedModule = escapeRegExpLiteral(modulePath);

  expectSourceNotMatches(
    source,
    new RegExp(String.raw`import\s+(?!type\b)[^;]*?\s+from\s+(['"])${escapedModule}\1`),
    `value import from ${modulePath}`,
  );

  expectSourceNotMatches(
    source,
    new RegExp(String.raw`import\s+(['"])${escapedModule}\1`),
    `side-effect import of ${modulePath}`,
  );
}

/**
 * Binding-aware wrapper for deferred-chunk guards; bans the whole module path because any
 * value import of that module defeats First Load deferral (binding name is documentation only).
 */
export function assertNoValueImportOfBinding(
  source: string,
  _binding: string,
  modulePath: string,
): void {
  assertNoValueImportFromModule(source, modulePath);
}

/**
 * Index of `needle` in `source`, failing clearly when missing.
 * Useful for order assertions without opaque `-1` comparisons.
 */
export function requireSourceIndex(
  source: string,
  needle: string,
  label: string = "source",
): number {
  const index = source.indexOf(needle);

  expect(index, `${label} should contain ${JSON.stringify(needle)}`).toBeGreaterThan(-1);

  return index;
}
