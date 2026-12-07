import { describe, expect, it } from "vitest";

import {
  assertNoValueImportFromModule,
  expectSourceContains,
  expectSourceNotContains,
  findRuntimeImportFromModule,
  readPackageSource,
  readRegisteredSource,
  readSiblingSource,
  requireSourceIndex,
} from "./source-scan-harness";
import { SOURCE_SCAN_TARGETS, resolveSourceScanTargetPath } from "./source-scan-targets";

describe("source-scan harness", () => {
  it("flags double-quoted and single-quoted value imports from a deferred module", () => {
    const modulePath = "@/components/reviews/RunDetailPresenterElicitationBridge";

    expect(() =>
      assertNoValueImportFromModule(
        `import Bridge from "${modulePath}";`,
        modulePath,
      ),
    ).toThrow();

    expect(() =>
      assertNoValueImportFromModule(
        `import { Bridge } from '${modulePath}';`,
        modulePath,
      ),
    ).toThrow();

    expect(() =>
      assertNoValueImportFromModule(`import "${modulePath}";`, modulePath),
    ).toThrow();
  });

  it("reports the first runtime hit kind and 1-based line/column", () => {
    const modulePath = "@/components/alerts/AlertsInboxInteractiveClient";
    const source = `const keep = true;\nimport { Client } from "${modulePath}";\n`;
    const hit = findRuntimeImportFromModule(source, modulePath, {
      fileName: "fixture.ts",
    });

    expect(hit).toEqual({
      kind: "import",
      fileName: "fixture.ts",
      line: 2,
      character: 1,
    });
    expect(() =>
      assertNoValueImportFromModule(source, modulePath, { fileName: "fixture.ts" }),
    ).toThrow(/runtime import of .+ at fixture\.ts:2:1/);
  });

  it("allows import type of a deferred module", () => {
    const modulePath = "@/components/reviews/RunDetailPresenterElicitationBridge";

    expect(() =>
      assertNoValueImportFromModule(
        `import type { RunDetailPresenterElicitationBridgeProps } from "${modulePath}";`,
        modulePath,
      ),
    ).not.toThrow();
  });

  it("flags compact and comment-trivia value imports", () => {
    const modulePath = "@/components/alerts/AlertsInboxInteractiveClient";

    expect(() =>
      assertNoValueImportFromModule(`import{X}from"${modulePath}";`, modulePath),
    ).toThrow();
    expect(() => assertNoValueImportFromModule(`import"${modulePath}";`, modulePath)).toThrow();
    expect(() =>
      assertNoValueImportFromModule(
        `import /*c*/ { X } from "${modulePath}";`,
        modulePath,
      ),
    ).toThrow();
  });

  it("flags empty named imports and allows per-specifier type re-exports", () => {
    const modulePath = "@/components/reviews/RunDetailPresenterElicitationBridge";

    expect(() =>
      assertNoValueImportFromModule(`import {} from "${modulePath}";`, modulePath),
    ).toThrow();
    expect(() =>
      assertNoValueImportFromModule(`export { type BridgeProps } from "${modulePath}";`, modulePath),
    ).not.toThrow();
    expect(() =>
      assertNoValueImportFromModule(
        `export { type BridgeProps, Bridge } from "${modulePath}";`,
        modulePath,
      ),
    ).toThrow();
  });

  it("allows type-only named specifiers and rejects mixed type and value specifiers", () => {
    const modulePath = "@/components/alerts/AlertsInboxInteractiveClient";

    expect(() =>
      assertNoValueImportFromModule(
        `import { type AlertsInboxInteractiveClientProps } from "${modulePath}";`,
        modulePath,
      ),
    ).not.toThrow();
    expect(() =>
      assertNoValueImportFromModule(
        `import { type AlertsInboxInteractiveClientProps, AlertsInboxInteractiveClient } from "${modulePath}";`,
        modulePath,
      ),
    ).toThrow();
  });

  it("fails closed when the scanned source does not parse", () => {
    const modulePath = "@/components/alerts/AlertsInboxInteractiveClient";

    expect(() =>
      assertNoValueImportFromModule("import { Client from \"" + modulePath + "\";", modulePath),
    ).toThrow(/import-guard source must parse/);
  });

  it("parses .jsx sources as JSX rather than TSX", () => {
    const modulePath = "@/components/alerts/AlertsInboxInteractiveClient";

    expect(() =>
      assertNoValueImportFromModule(
        `export function View() { return <section />; }\nimport { Client } from "${modulePath}";`,
        modulePath,
        { fileName: "AlertsInboxContent.jsx" },
      ),
    ).toThrow();
  });

  it("flags no-substitution template module specifiers", () => {
    const modulePath = "@/components/reviews/RunDetailPresenterElicitationBridge";

    expect(() =>
      assertNoValueImportFromModule("import Bridge from `" + modulePath + "`;", modulePath),
    ).toThrow();
    expect(() =>
      assertNoValueImportFromModule(
        "import client = require(`" + modulePath + "`);",
        modulePath,
      ),
    ).toThrow();
  });

  it("flags import-equals require and parses JSX sources as TSX from the file name", () => {
    const modulePath = "@/components/alerts/AlertsInboxInteractiveClient";

    expect(() =>
      assertNoValueImportFromModule(`import client = require("${modulePath}");`, modulePath),
    ).toThrow();
    expect(() =>
      assertNoValueImportFromModule(
        `export function View(): JSX.Element { return <section />; }\nimport { Client } from "${modulePath}";`,
        modulePath,
        { fileName: "AlertsInboxContent.tsx" },
      ),
    ).toThrow();
  });

  it("resolves registered targets under the package root", () => {
    const absolute = resolveSourceScanTargetPath("run-detail-page-view");

    expect(absolute.replace(/\\/g, "/")).toContain(
      SOURCE_SCAN_TARGETS["run-detail-page-view"],
    );
  });

  it("reads registered source for a known UI module", () => {
    const source = readRegisteredSource("run-detail-page-view");

    expectSourceContains(source, "buildRunDetailPresentation", "run-detail-page-view");
    expectSourceNotContains(source, "from \"@/lib/run-detail-workspace-derive\"", "run-detail-page-view");
  });

  it("reads sibling source relative to this test file", () => {
    const source = readSiblingSource(import.meta.url, "source-scan-targets.ts");

    expectSourceContains(source, "SOURCE_SCAN_TARGETS", "source-scan-targets.ts");
  });

  it("reads package-relative source", () => {
    const source = readPackageSource("src/testing/source-scan-harness.ts");

    expectSourceContains(source, "readRegisteredSource", "harness");
  });

  it("requireSourceIndex fails clearly when the needle is absent", () => {
    const source = "abc";

    expect(() => requireSourceIndex(source, "zzz", "fixture")).toThrow();
  });
});
