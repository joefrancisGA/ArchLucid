import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

import { describe, expect, it } from "vitest";

import { readDeferredChunkImportLoaderSource } from "@/lib/operator/deferred-chunk-import-loader-source.test-helper";
import { assertNoValueImportOfBinding } from "@/testing/source-scan-harness";

const routeDir = dirname(fileURLToPath(import.meta.url));
const componentsAlertsDir = join(routeDir, "..", "..", "..", "..", "components", "alerts");

const chromeSource = readFileSync(join(routeDir, "AlertsHubChrome.tsx"), "utf8");
const contentSource = readFileSync(join(componentsAlertsDir, "AlertsInboxContent.tsx"), "utf8");
const interactiveSource = readFileSync(join(componentsAlertsDir, "AlertsInboxInteractiveClient.tsx"), "utf8");
const deferredSource = readFileSync(join(componentsAlertsDir, "alerts-inbox-deferred-chunks.tsx"), "utf8");
const manifestLoaderSource = readDeferredChunkImportLoaderSource();

const bannedChromeImports = ['@/components/alerts/AlertsGovernanceContextPanel"'] as const;
const bannedInteractiveImports = [
  '@/components/alerts/AlertsInboxDialogs"',
  '@/components/AlertRulesAlertsInboxVocabularyRail"',
  '@/components/AlertsFindingsVocabularyRail"',
  '@/components/alerts/AlertsInboxVocabularyRails"',
  '@/components/alerts/AlertsInboxNextReviewFooterClient"',
] as const;

describe("alerts inbox deferred imports (wave 11 hub First Load)", () => {
  it("keeps governance context panel off AlertsHubChrome static import graph", () => {
    for (const bannedImport of bannedChromeImports) {
      expect(chromeSource).not.toContain(bannedImport);
    }

    expect(chromeSource).toContain("alerts-inbox-deferred-chunks");
    expect(chromeSource).toContain("AlertsGovernanceContextPanelDeferred");
    expect(chromeSource).toContain("AlertsHubBuyerChromeDeferred");
    expect(chromeSource).not.toContain('from "./AlertsHubBuyerChrome"');
  });

  it("keeps interactive inbox client off AlertsInboxContent static import graph (PP-02)", () => {
    // Type-only imports of props remain allowed; value imports of the client are not
    // (including default+named / default+namespace forms).
    assertNoValueImportOfBinding(
      contentSource,
      "AlertsInboxInteractiveClient",
      "@/components/alerts/AlertsInboxInteractiveClient",
      { fileName: "AlertsInboxContent.tsx" },
    );

    expect(contentSource).toContain("alerts-inbox-deferred-chunks");
    expect(contentSource).toContain("AlertsInboxInteractiveClientDeferred");
  });

  it("keeps inbox dialogs off AlertsInboxInteractiveClient static import graph", () => {
    for (const bannedImport of bannedInteractiveImports) {
      expect(interactiveSource).not.toContain(bannedImport);
    }

    expect(interactiveSource).toContain("alerts-inbox-deferred-chunks");
    expect(interactiveSource).toContain("AlertsInboxDialogsDeferred");
    expect(interactiveSource).toContain("AlertsInboxVocabularyRailsDeferred");
    expect(interactiveSource).toContain("AlertsInboxNextReviewFooterClientDeferred");
  });

  it("dynamic-imports every alerts inbox panel via manifest loaders", () => {
    expect(deferredSource).toContain("createDeferredComponentFromManifest");
    expect(deferredSource).not.toContain("next/dynamic");
    expect(manifestLoaderSource).toContain('import("@/components/alerts/AlertsInboxInteractiveClient")');
    expect(manifestLoaderSource).toContain('import("@/components/alerts/AlertsGovernanceContextPanel")');
    expect(manifestLoaderSource).toContain('import("@/components/alerts/AlertsInboxDialogs")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/governance/alerts/AlertsHubBuyerChrome")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/alerts/AlertsInboxVocabularyRails")');
    expect(manifestLoaderSource).toContain(
      'import("@/components/alerts/AlertsInboxNextReviewFooterClient")',
    );
    expect(deferredSource).toContain("alerts-inbox-interactive-client");
    expect(deferredSource).toContain("alerts-inbox-governance-context-panel");
    expect(deferredSource).toContain("alerts-inbox-dialogs");
    expect(deferredSource).toContain("alerts-hub-buyer-chrome");
    expect(deferredSource).toContain("alerts-inbox-vocabulary-rails");
    expect(deferredSource).toContain("alerts-inbox-next-review-footer");
  });
});
