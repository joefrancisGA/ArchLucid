import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

import * as ts from "typescript";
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

function literalModuleText(expression: ts.Expression | undefined): string | null {
  if (expression === undefined || !ts.isStringLiteralLike(expression)) {
    return null;
  }

  return expression.text;
}

function moduleSpecifierText(node: ts.ImportDeclaration | ts.ExportDeclaration): string | null {
  return literalModuleText(node.moduleSpecifier);
}

function namedImportsPullRuntime(named: ts.NamedImports): boolean {
  // `import {} from` still evaluates the module for side effects.
  if (named.elements.length === 0) {
    return true;
  }

  return named.elements.some((element) => element.isTypeOnly !== true);
}

/** True when an import declaration can pull the module into the runtime graph. */
function importDeclarationPullsRuntime(node: ts.ImportDeclaration): boolean {
  const clause = node.importClause;

  if (clause === undefined) {
    return true;
  }

  if (clause.isTypeOnly === true) {
    return false;
  }

  if (clause.name !== undefined) {
    return true;
  }

  const bindings = clause.namedBindings;

  if (bindings === undefined) {
    return false;
  }

  if (ts.isNamespaceImport(bindings)) {
    return true;
  }

  return namedImportsPullRuntime(bindings);
}

function namedExportsPullRuntime(named: ts.NamedExports): boolean {
  // `export {} from` still evaluates the module.
  if (named.elements.length === 0) {
    return true;
  }

  return named.elements.some((element) => element.isTypeOnly !== true);
}

/** True when a re-export can pull the module into the runtime graph. */
function exportDeclarationPullsRuntime(node: ts.ExportDeclaration): boolean {
  if (node.moduleSpecifier === undefined) {
    return false;
  }

  if (node.isTypeOnly === true) {
    return false;
  }

  const clause = node.exportClause;

  if (clause === undefined || ts.isNamespaceExport(clause)) {
    return true;
  }

  return namedExportsPullRuntime(clause);
}

function externalModuleReferenceText(node: ts.ImportEqualsDeclaration): string | null {
  const reference = node.moduleReference;

  if (!ts.isExternalModuleReference(reference)) {
    return null;
  }

  return literalModuleText(reference.expression);
}

function scriptKindForScan(options: RuntimeImportScanOptions): ts.ScriptKind {
  if (options.scriptKind !== undefined) {
    return options.scriptKind;
  }

  const fileName = options.fileName ?? "";

  if (fileName.endsWith(".tsx")) {
    return ts.ScriptKind.TSX;
  }

  if (fileName.endsWith(".jsx")) {
    return ts.ScriptKind.JSX;
  }

  if (fileName.endsWith(".js") || fileName.endsWith(".cjs") || fileName.endsWith(".mjs")) {
    return ts.ScriptKind.JS;
  }

  return ts.ScriptKind.TS;
}

/**
 * True when source has an ESM runtime import/re-export, or `import x = require("…")`, of `modulePath`.
 * `import type`, `import { type … }`, and `export { type … }` stay allowed.
 * Dynamic `import()` and bare `require()` calls are not scanned.
 */
export type RuntimeImportScanOptions = {
  /** Overrides extension inference. */
  readonly scriptKind?: ts.ScriptKind;
  /** Used to pick script kind when omitted (`.tsx`→TSX, `.jsx`→JSX, `.js`/`.cjs`/`.mjs`→JS, else TS). */
  readonly fileName?: string;
};

export type RuntimeImportHit = {
  readonly kind: "import" | "export" | "import-equals";
  readonly fileName: string;
  readonly line: number;
  readonly character: number;
};

function createSourceFileForImportScan(
  sourceText: string,
  options: RuntimeImportScanOptions,
): ts.SourceFile {
  const scriptKind = scriptKindForScan(options);
  const fileName =
    options.fileName ??
    (scriptKind === ts.ScriptKind.TSX
      ? "deferred-import-guard.tsx"
      : scriptKind === ts.ScriptKind.JSX
        ? "deferred-import-guard.jsx"
        : scriptKind === ts.ScriptKind.JS
          ? "deferred-import-guard.js"
          : "deferred-import-guard.ts");

  return ts.createSourceFile(fileName, sourceText, ts.ScriptTarget.Latest, false, scriptKind);
}

/**
 * `createSourceFile` attaches parse diagnostics at runtime; TS 6+ public
 * `SourceFile` typings omit the field, so read it through a narrow view.
 */
type SourceFileWithParseDiagnostics = ts.SourceFile & {
  readonly parseDiagnostics: readonly ts.Diagnostic[];
};

function parseDiagnosticsFor(sourceFile: ts.SourceFile): readonly ts.Diagnostic[] {
  return (sourceFile as SourceFileWithParseDiagnostics).parseDiagnostics;
}

function formatFirstParseDiagnostic(sourceFile: ts.SourceFile): string {
  const diagnostic = parseDiagnosticsFor(sourceFile)[0];

  if (diagnostic === undefined) {
    return "unknown parse error";
  }

  const { line, character } = sourceFile.getLineAndCharacterOfPosition(diagnostic.start ?? 0);
  const message = ts.flattenDiagnosticMessageText(diagnostic.messageText, "\n");

  return `${sourceFile.fileName}:${line + 1}:${character + 1}: ${message}`;
}

/** Fail closed: unparseable sources must not silently clear the deferral guard. */
export function assertSourceParsesForImportScan(
  sourceText: string,
  options: RuntimeImportScanOptions = {},
): ts.SourceFile {
  const sourceFile = createSourceFileForImportScan(sourceText, options);

  if (parseDiagnosticsFor(sourceFile).length > 0) {
    expect.fail(`import-guard source must parse (${formatFirstParseDiagnostic(sourceFile)})`);
  }

  return sourceFile;
}

function hitFromNode(
  sourceFile: ts.SourceFile,
  node: ts.Node,
  kind: RuntimeImportHit["kind"],
): RuntimeImportHit {
  const { line, character } = sourceFile.getLineAndCharacterOfPosition(node.getStart(sourceFile));

  return {
    kind,
    fileName: sourceFile.fileName,
    line: line + 1,
    character: character + 1,
  };
}

/** First runtime ESM import/re-export or `import = require` of `modulePath`, if any. */
export function findRuntimeImportFromModule(
  sourceText: string,
  modulePath: string,
  options: RuntimeImportScanOptions = {},
): RuntimeImportHit | null {
  const sourceFile = assertSourceParsesForImportScan(sourceText, options);
  let hit: RuntimeImportHit | null = null;

  const visit = (node: ts.Node): void => {
    if (hit !== null) {
      return;
    }

    if (ts.isImportDeclaration(node) && moduleSpecifierText(node) === modulePath) {
      if (importDeclarationPullsRuntime(node)) {
        hit = hitFromNode(sourceFile, node, "import");
      }

      return;
    }

    if (ts.isExportDeclaration(node) && moduleSpecifierText(node) === modulePath) {
      if (exportDeclarationPullsRuntime(node)) {
        hit = hitFromNode(sourceFile, node, "export");
      }

      return;
    }

    if (ts.isImportEqualsDeclaration(node) && externalModuleReferenceText(node) === modulePath) {
      if (node.isTypeOnly !== true) {
        hit = hitFromNode(sourceFile, node, "import-equals");
      }

      return;
    }

    ts.forEachChild(node, visit);
  };

  visit(sourceFile);

  return hit;
}

export function sourceHasRuntimeImportFromModule(
  sourceText: string,
  modulePath: string,
  options: RuntimeImportScanOptions = {},
): boolean {
  return findRuntimeImportFromModule(sourceText, modulePath, options) !== null;
}

/**
 * Bans static runtime imports of `modulePath` (PP-01 / PP-02 First Load guards).
 * Parsed with the TypeScript compiler so whitespace, comments, and quote style cannot bypass it.
 * Unparseable sources fail the assertion (fail closed).
 */
export function assertNoValueImportFromModule(
  source: string,
  modulePath: string,
  options: RuntimeImportScanOptions = {},
): void {
  const hit = findRuntimeImportFromModule(source, modulePath, options);

  expect(
    hit,
    hit === null
      ? `runtime import of ${modulePath} should be absent`
      : `runtime ${hit.kind} of ${modulePath} at ${hit.fileName}:${hit.line}:${hit.character}`,
  ).toBeNull();
}

/**
 * Binding-aware wrapper for deferred-chunk guards; bans the whole module path because any
 * value import of that module defeats First Load deferral (binding name is documentation only).
 */
export function assertNoValueImportOfBinding(
  source: string,
  _binding: string,
  modulePath: string,
  options: RuntimeImportScanOptions = {},
): void {
  assertNoValueImportFromModule(source, modulePath, options);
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
