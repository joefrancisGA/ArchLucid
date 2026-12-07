import { readFileSync } from "node:fs";
import { basename, dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

import { describe, expect, it } from "vitest";

import { readDeferredChunkImportLoaderSource } from "@/lib/operator/deferred-chunk-import-loader-source.test-helper";
import {
  assertNoValueImportOfBinding,
  readRegisteredSource,
  readRunDetailPageViewFamilySource,
  readRunDetailTabbedWorkspaceFamilySource,
} from "@/testing/source-scan-harness";
import {
  SOURCE_SCAN_TARGETS,
  type SourceScanTargetId,
} from "@/testing/source-scan-targets";

const sectionsDir = dirname(fileURLToPath(import.meta.url));

const deferredChunkFamilyFiles = [
  "run-detail-page-view-deferred-chunks.tsx",
  "run-detail-page-view-deferred-chunks-workspace.tsx",
  "run-detail-page-view-deferred-chunks-governance.tsx",
  "run-detail-page-view-deferred-chunks-evidence.tsx",
  "run-detail-page-view-deferred-chunks-review-package.ts",
  "run-detail-page-view-deferred-chunks-diagnostics.ts",
  "run-detail-page-view-deferred-chunks-compare.ts",
  "run-detail-page-view-deferred-chunks-modals.ts",
  "run-detail-page-view-deferred-chunks-architecture.ts",
] as const;

function readDeferredChunkFamilySource(): string {
  return deferredChunkFamilyFiles
    .map((fileName) => readFileSync(join(sectionsDir, fileName), "utf8"))
    .join("\n");
}

const pageViewSource = readFileSync(join(sectionsDir, "RunDetailPageView.tsx"), "utf8");
const pageViewFamilySource = readRunDetailPageViewFamilySource();
const pageViewCommittedSource = readRegisteredSource("run-detail-page-view-committed");
const tabbedWorkspaceFamilySource = readRunDetailTabbedWorkspaceFamilySource();
const pageViewCreateHomeSource = readRegisteredSource("run-detail-page-view-create-home");
const pipelineToolsSource = readFileSync(
  join(sectionsDir, "RunDetailOperatorPipelineToolsCollapsible.tsx"),
  "utf8",
);
const deferredCompositionSource = [
  pageViewFamilySource,
  pageViewCommittedSource,
  tabbedWorkspaceFamilySource,
  pageViewCreateHomeSource,
  readRegisteredSource("run-detail-evidence-tab-composition"),
  readRegisteredSource("run-detail-activity-tab-composition"),
].join("\n");

const deferredChunksSource = readDeferredChunkFamilySource();

const residualShellBannedImports = [
  '@/components/reviews/RunDetailFirstScreenProofStatusClient"',
  '@/components/ArchitectureIntelligenceReviewToolStrip"',
  '@/components/SignedRecordsReviewDetailVocabularyRail"',
  './RunDetailWorkingArchitectureIdentityChrome"',
  './RunDetailBuyerChrome"',
  './RunDetailNextReviewFooterClient"',
] as const;

const manifestLoaderSource = readDeferredChunkImportLoaderSource();

const explanationCollapsibleSource = readFileSync(
  join(sectionsDir, "RunDetailRunExplanationCollapsible.tsx"),
  "utf8",
);

const belowFoldSource = readFileSync(join(sectionsDir, "RunDetailBelowFoldSections.tsx"), "utf8");

const midDeferredSource = readFileSync(join(sectionsDir, "RunDetailMidDeferredSections.tsx"), "utf8");

const decisionDeltaDeferredSource = readFileSync(
  join(sectionsDir, "RunDetailDecisionDeltaDeferred.tsx"),
  "utf8",
);

const explanationDeferredSource = readFileSync(
  join(sectionsDir, "RunDetailExplanationDeferred.tsx"),
  "utf8",
);

const sponsorBriefingSource = readFileSync(
  join(sectionsDir, "RunDetailSponsorBriefingSection.tsx"),
  "utf8",
);

const tabbedDeferredIslandsSource = readFileSync(
  join(sectionsDir, "RunDetailTabbedDeferredIslands.tsx"),
  "utf8",
);

const tabbedDeferredChunksSource = readFileSync(
  join(sectionsDir, "run-detail-tabbed-deferred-chunks.tsx"),
  "utf8",
);

const bannedStaticImports = [
  '@/components/runs/RunEstimatedLlmCostCard"',
  '@/components/runs/RunAgentResultsSummaryCard"',
  '@/components/reviews/ReviewAgentExecutionLogSection"',
  '@/components/runs/RunRetrievalGroundingSummaryCard"',
  '@/components/runs/RunProgressTracker"',
  '@/components/runs/RunTrustEvidenceCardSection"',
  '@/components/SampleReviewPackageSummary"',
  '@/components/architecture/ArchitectureCreatedWorkspace"',
  '@/components/architecture/ArchitectureCreateWorkItemSection"',
  '@/components/architecture/ArchitectureSponsorSharingPanel"',
  '@/components/FirstWeekRouteGuidance"',
  '@/components/runs/RunExplanationConfidenceBanner"',
  '@/components/reviews/RunDetailGovernanceAlerts"',
  '@/components/runs/RunDetailOutcomeCards"',
  '@/components/draft-intake/WhatIfBranchCompareBanner"',
  '@/components/usability/CommitBlockingFindingsBanner"',
  '@/components/usability/StalledReviewGuidanceCallout"',
  '@/components/cto-demo/CtoDemoReviewRouteGuard"',
  '@/components/findings/ReviewDetailPolicyPackImpactCallout"',
  '@/components/runs/RunDetailLastFailureCard"',
  '@/components/reviews/ReviewWorkspaceShell"',
  '@/components/reviews/RunDetailOverviewPanelClient"',
  '@/components/reviews/ReviewInPipelineBanner"',
  '@/components/reviews/RunDetailInFlightDeskChrome"',
  '@/components/reviews/RunDetailInFlightPipelineChrome"',
  '@/components/reviews/ReviewDefensibilityStrip"',
  '@/components/runs/RunDetailSectionNav"',
  '@/components/runs/RunDetailActivityTabSectionNav"',
  '@/components/operator/OperatorRelatedSurfacesDisclosure"',
  './RunDetailOperatorTechnicalForensicsPanel"',
  './RunDetailArtifactsExportsSection"',
  './RunDetailWorkspaceChrome"',
  './RunDetailWorkspaceStickyActions"',
  './RunDetailWorkspaceStickyActionsResolved"',
  './ReviewPackagePrimaryAction"',
  './ReviewPackageDoThisNextStrip"',
  './RunDetailSponsorBottomLine"',
  './RunDetailManifestSummarySection"',
  './RunDetailSubmittedArchitectureSection"',
  './RunDetailCaptureEvidenceSection"',
  './RunDetailBuyerPilotConversionSection"',
  './RunDetailBuyerModeFallbackBanner"',
  './RunDetailExecutiveSummaryCtaCard"',
  './RunDetailGovernanceDecisionSection"',
  './RunDetailReviewPackageSection"',
  './RunDetailGovernanceCta"',
  '@/components/operator/OperatorDemoStaticBanner"',
  '@/components/usability/DemoDataBadge"',
  '@/components/usability/PersistentSponsorEmailStrip"',
  '@/components/usability/ShareableReviewLinkButton"',
  '@/components/runs/RunDetailEvidenceInventorySection"',
  '@/components/runs/RunDetailEvidenceScopeHeader"',
  '@/components/help/HelpPageSituationRegistrar"',
  '@/components/review-intake/ReviewGenerationCreatedNotice"',
  '@/components/reviews/ReviewSealedIndicatorChip"',
  './RunDetailManifestSummaryAlerts"',
  './RunDetailRunActionsSection"',
  './RunDetailEvidenceTabPanel"',
  './RunDetailReviewPackageShareRow"',
  './RunDetailDemoMarketingChrome"',
  './RunDetailBelowFoldSections"',
  '@/components/ChangesSinceLastReviewBanner"',
  '@/components/RunSavingsSummary"',
  './RunDetailDecisionDeltaPanel"',
  './RunDetailRunExplanationCollapsible"',
  './RunDetailCreateHomeEvidencePanel"',
  './RunDetailActivitySourcesPanel"',
  './resolve-review-package-primary-action"',
  './resolve-review-package-do-this-next"',
  '@/components/golden-walkthrough/GoldenSponsorPackageWalkthroughDestination"',
] as const;

const presenterBridgeModule = "@/components/reviews/RunDetailPresenterElicitationBridge";

const tabbedWorkspacePresenterBridgeTargets = [
  "run-detail-tabbed-workspace",
  "run-detail-tabbed-workspace-shell",
  "run-detail-tabbed-workspace-resolve",
  "run-detail-tabbed-workspace-overview-shell",
] as const satisfies readonly SourceScanTargetId[];

/** Value imports of the bridge are banned; `import type` of props remains allowed (PP-01 / Copilot). */
function assertNoValueImportOfPresenterBridge(source: string, fileName: string): void {
  assertNoValueImportOfBinding(source, "RunDetailPresenterElicitationBridge", presenterBridgeModule, {
    fileName,
  });
}

function assertNoValueImportOfPresenterBridgeOnTarget(targetId: SourceScanTargetId): void {
  assertNoValueImportOfPresenterBridge(
    readRegisteredSource(targetId),
    basename(SOURCE_SCAN_TARGETS[targetId]),
  );
}

describe("run detail bundle deferred imports (TB-697 / TB-933 / TB-2021 / TB-2117 / TB-2142)", () => {
  it("keeps heavy review-detail modules off the page view static import graph", () => {
    for (const bannedImport of bannedStaticImports) {
      expect(pageViewSource).not.toContain(bannedImport);
    }

    assertNoValueImportOfPresenterBridge(
      pageViewSource,
      basename(SOURCE_SCAN_TARGETS["run-detail-page-view"]),
    );

    for (const targetId of tabbedWorkspacePresenterBridgeTargets) {
      assertNoValueImportOfPresenterBridgeOnTarget(targetId);
    }

    for (const bannedImport of residualShellBannedImports) {
      expect(pageViewFamilySource).not.toContain(bannedImport);
      expect(tabbedWorkspaceFamilySource).not.toContain(bannedImport);
    }

    expect(pipelineToolsSource).not.toContain('./RunDetailAiRefinePanel"');
    expect(pipelineToolsSource).toContain("RunDetailAiRefinePanelDeferred");

    expect(deferredCompositionSource).toContain("RunDetailWorkspaceHeaderDeferred");
    expect(deferredCompositionSource).toContain("RunDetailWorkspaceSummaryStripDeferred");
    expect(deferredCompositionSource).toContain("RunDetailWorkspaceBlockingBannerDeferred");
    expect(deferredCompositionSource).toContain("RunDetailReviewPackageDoThisNextResolvedDeferred");
    expect(deferredCompositionSource).toContain("RunDetailReviewPackageSponsorHandoffGateDeferred");
    expect(deferredCompositionSource).toContain("RunDetailCreateHomeEvidencePanelDeferred");
    expect(deferredCompositionSource).toContain("RunDetailCreateHomeActivityPanelDeferred");
    expect(deferredCompositionSource).toContain("RunDetailActivitySourcesPanelDeferred");
    expect(deferredCompositionSource).not.toContain("ReviewPackageDoThisNextStripDeferred");
    expect(deferredCompositionSource).not.toContain("RunDetailWorkspaceStickyActionsDeferred");
    expect(deferredCompositionSource).not.toContain("ReviewPackagePrimaryActionDeferred");
    expect(deferredCompositionSource).toContain("RunDetailSponsorBottomLineDeferred");
    expect(deferredCompositionSource).toContain("RunDetailSectionNavDeferred");
    expect(deferredCompositionSource).toContain("RunDetailTabbedSectionNavDeferred");
    expect(deferredCompositionSource).toContain("RunDetailActivityTabSectionNavDeferred");
    expect(deferredCompositionSource).toContain("OperatorRelatedSurfacesDisclosureDeferred");
    expect(deferredCompositionSource).toContain("RunDetailManifestSummarySectionDeferred");
    expect(deferredCompositionSource).toContain("RunDetailSubmittedArchitectureSectionDeferred");
    expect(deferredCompositionSource).toContain("RunDetailCaptureEvidenceSectionDeferred");
    expect(deferredCompositionSource).toContain("RunDetailBuyerPilotConversionSectionDeferred");
    expect(deferredCompositionSource).toContain("RunDetailSponsorReportCtaCardDeferred");
    expect(deferredCompositionSource).toContain("RunDetailGovernanceDecisionSectionDeferred");
    expect(deferredCompositionSource).toContain("RunDetailReviewPackageSectionDeferred");
    expect(deferredCompositionSource).toContain("RunDetailBuyerModeFallbackBannerDeferred");
    expect(deferredCompositionSource).toContain("RunDetailGovernanceCtaDeferred");
    expect(deferredCompositionSource).toContain("RunDetailEvidenceTabPanelDeferred");
    expect(deferredCompositionSource).toContain("RunDetailReviewPackageShareRowDeferred");
    expect(deferredCompositionSource).toContain("RunDetailDemoMarketingChromeDeferred");
    expect(deferredCompositionSource).toContain("RunDetailManifestSummaryAlertsDeferred");
    expect(deferredCompositionSource).toContain("RunDetailRunActionsSectionDeferred");
    expect(deferredCompositionSource).toContain("HelpPageSituationRegistrarDeferred");
    expect(deferredCompositionSource).toContain("ReviewGenerationCreatedNoticeDeferred");
    expect(deferredCompositionSource).toContain("RunDetailBelowFoldSectionsDeferred");
    expect(deferredCompositionSource).toContain('./RunDetailBelowFoldSectionsDeferred"');
    expect(deferredCompositionSource).not.toContain("GoldenSponsorPackageWalkthroughDestinationDeferred");
    expect(deferredChunksSource).toContain('"run-detail-golden-sponsor-walkthrough"');
    expect(deferredCompositionSource).toContain("RunDetailWorkspaceShell");
    expect(deferredCompositionSource).not.toContain("./RunDetailWorkspaceChrome");
    expect(deferredCompositionSource).toContain("RunDetailPresenterElicitationBridgeDeferred");
    expect(deferredChunksSource).toContain("RunDetailPresenterElicitationBridgeDeferred");
    expect(deferredChunksSource).toContain('"run-detail-presenter-elicitation-bridge"');
    expect(deferredChunksSource).toContain("RunDetailInFlightPipelineChromeDeferred");
    expect(deferredChunksSource).toContain('"run-detail-in-flight-pipeline-chrome"');
    expect(deferredChunksSource).toContain("ReviewDefensibilityStripDeferred");
    expect(deferredChunksSource).toContain('"run-detail-defensibility-strip"');
    expect(deferredChunksSource).toContain("RunDetailFirstScreenProofStatusClientDeferred");
    expect(deferredChunksSource).toContain('"run-detail-first-screen-proof-status"');
    expect(deferredChunksSource).toContain("RunDetailWorkingArchitectureIdentityChromeDeferred");
    expect(deferredChunksSource).toContain('"run-detail-working-architecture-identity-chrome"');
    expect(deferredChunksSource).toContain("RunDetailBuyerChromeDeferred");
    expect(deferredChunksSource).toContain('"run-detail-buyer-chrome"');
    expect(deferredChunksSource).toContain("RunDetailNextReviewFooterClientDeferred");
    expect(deferredChunksSource).toContain('"run-detail-next-review-footer"');
    expect(deferredChunksSource).toContain("ArchitectureIntelligenceReviewToolStripDeferred");
    expect(deferredChunksSource).toContain('"run-detail-architecture-intelligence-tool-strip"');
    expect(deferredChunksSource).toContain("SignedRecordsReviewDetailVocabularyRailDeferred");
    expect(deferredChunksSource).toContain('"run-detail-signed-records-vocabulary-rail"');
    expect(deferredChunksSource).toContain("RunDetailAiRefinePanelDeferred");
    expect(deferredChunksSource).toContain('"run-detail-ai-refine-panel"');
    expect(tabbedWorkspaceFamilySource).toContain("RunDetailInFlightPipelineChromeDeferred");
    expect(tabbedWorkspaceFamilySource).toContain("ReviewDefensibilityStripDeferred");
    expect(tabbedWorkspaceFamilySource).toContain("RunDetailFirstScreenProofStatusClientDeferred");
    expect(deferredChunksSource).toContain("ReviewDetailWorkspaceDeferred");
    expect(deferredCompositionSource).toContain("RunDetailOverviewPanelClientDeferred");
    expect(deferredCompositionSource).toContain("RunDetailOperatorTechnicalForensicsPanelDeferred");
    expect(deferredCompositionSource).toContain("RunDetailOutcomeCardsDeferred");
    expect(deferredCompositionSource).toContain("RunDetailArtifactsExportsSectionDeferred");
    expect(deferredCompositionSource).toContain("run-detail-page-view-deferred-chunks");
    expect(deferredCompositionSource).toContain("@/components/resolve-run-detail-last-failure-summary");
  });

  it("dynamic-imports operator forensics and activity-tab chunks", () => {
    expect(deferredChunksSource).toContain("RunDetailEstimatedLlmCostCardDeferred");
    expect(deferredChunksSource).toContain("createDeferredComponentFromManifest");
    expect(deferredChunksSource).toContain('"run-detail-review-workspace-shell"');
    expect(deferredChunksSource).toContain('"run-detail-overview-panel"');
    expect(deferredChunksSource).toContain('"run-detail-evidence-tab"');
    expect(deferredChunksSource).not.toContain('"run-detail-below-fold"');
    expect(deferredChunksSource).toContain('"run-detail-architecture-created-workspace"');
    expect(deferredChunksSource).toContain('"run-detail-create-home-evidence"');
    expect(deferredChunksSource).toContain('"run-detail-create-home-activity"');
    expect(deferredChunksSource).toContain('"run-detail-technology-baseline"');
    expect(deferredChunksSource).toContain('"run-detail-changes-since-last-review"');
    expect(deferredChunksSource).toContain('"run-detail-savings-summary"');
    expect(deferredChunksSource).toContain('"run-detail-decision-delta"');
    expect(deferredChunksSource).toContain('"run-detail-explanation-collapsible"');
    expect(deferredChunksSource).toContain('"run-detail-activity-sources"');
    expect(deferredChunksSource).toContain('"run-detail-workspace-header"');
    expect(deferredChunksSource).toContain('"run-detail-workspace-summary-strip"');
    expect(deferredChunksSource).toContain('"run-detail-workspace-blocking-banner"');
    expect(deferredChunksSource).toContain('"run-detail-workspace-sticky-actions"');
    expect(deferredChunksSource).toContain('"run-detail-section-nav"');
    expect(deferredChunksSource).toContain('"run-detail-outcome-cards"');
    expect(deferredChunksSource).toContain('"run-detail-artifacts-exports-section"');
    expect(deferredChunksSource).toContain('"run-detail-operator-technical-forensics"');
    expect(deferredChunksSource).toContain('"run-detail-sponsor-bottom-line"');
    expect(deferredChunksSource).toContain('"run-detail-review-package-do-this-next-resolved"');
    expect(deferredChunksSource).toContain('"run-detail-review-package-sponsor-handoff-gate"');
    expect(deferredChunksSource).toContain('"run-detail-help-page-situation-registrar"');
    expect(deferredChunksSource).toContain('"run-detail-review-generation-created-notice"');
    expect(deferredChunksSource).toContain('"run-detail-progress-tracker"');
    expect(deferredChunksSource).toContain('"run-detail-estimated-llm-cost-card"');
    expect(deferredChunksSource).toContain('"run-detail-capture-evidence-section"');
    expect(deferredChunksSource).toContain('"run-detail-manifest-summary-section"');
    expect(deferredChunksSource).toContain('"run-detail-agent-results-summary-card"');
    expect(deferredChunksSource).toContain('"run-detail-review-agent-execution-log-section"');
    expect(deferredChunksSource).toContain('"run-detail-retrieval-grounding-summary-card"');
    expect(deferredChunksSource).toContain('"run-detail-run-metadata-section"');
    expect(deferredChunksSource).toContain('"run-detail-last-failure-card"');
    expect(deferredChunksSource).toContain('"run-detail-trust-evidence-card-section"');
    expect(deferredChunksSource).toContain('"run-detail-sample-review-package-summary"');
    expect(deferredChunksSource).toContain('"run-detail-architecture-create-work-item-section"');
    expect(deferredChunksSource).toContain('"run-detail-architecture-sponsor-sharing-panel"');
    expect(deferredChunksSource).toContain('"run-detail-first-week-route-guidance"');
    expect(deferredChunksSource).toContain('"run-detail-cold-open-orientation"');
    expect(deferredChunksSource).toContain('"run-detail-explanation-confidence-banner"');
    expect(deferredChunksSource).toContain('"run-detail-governance-alerts"');
    expect(deferredChunksSource).toContain('"run-detail-what-if-branch-compare-banner"');
    expect(deferredChunksSource).toContain('"run-detail-commit-blocking-findings-banner"');
    expect(deferredChunksSource).toContain('"run-detail-stalled-review-guidance-callout"');
    expect(deferredChunksSource).toContain('"run-detail-cto-demo-review-route-guard"');
    expect(deferredChunksSource).toContain('"run-detail-policy-pack-impact-callout"');
    expect(deferredChunksSource).toContain('"run-detail-tabbed-section-nav"');
    expect(deferredChunksSource).toContain('"run-detail-activity-tab-section-nav"');
    expect(deferredChunksSource).toContain('"run-detail-related-surfaces-disclosure"');
    expect(deferredChunksSource).toContain('"run-detail-before-after-delta-panel"');
    expect(deferredChunksSource).toContain('"run-detail-recurrence-schedule-post-commit-card"');
    expect(deferredChunksSource).toContain('"run-detail-retrieval-grounding-section"');
    expect(deferredChunksSource).toContain('"run-detail-advanced-analysis-section"');
    expect(deferredChunksSource).toContain('"run-detail-sponsor-report-cta-card"');
    expect(deferredChunksSource).toContain('"run-detail-review-package-primary-action"');
    expect(deferredChunksSource).toContain('"run-detail-review-package-sponsor-handoff-strip"');
    expect(deferredChunksSource).toContain('"run-detail-review-package-do-this-next-strip"');
    expect(deferredChunksSource).toContain('"run-detail-governance-decision-section"');
    expect(deferredChunksSource).toContain('"run-detail-review-package-section"');
    expect(deferredChunksSource).toContain('"run-detail-submitted-architecture-section"');
    expect(deferredChunksSource).toContain('"run-detail-governance-cta"');
    expect(deferredChunksSource).toContain('"run-detail-buyer-pilot-conversion-section"');
    expect(deferredChunksSource).toContain('"run-detail-buyer-mode-fallback-banner"');
    expect(deferredChunksSource).toContain('"run-detail-review-package-share-row"');
    expect(deferredChunksSource).toContain('"run-detail-demo-marketing-chrome"');
    expect(deferredChunksSource).toContain('"run-detail-manifest-summary-alerts"');
    expect(deferredChunksSource).toContain('"run-detail-holistic-critic-panel"');
    expect(deferredChunksSource).toContain('"run-detail-run-actions-section"');
    expect(deferredChunksSource).toContain('"run-detail-golden-sponsor-walkthrough"');
    expect(deferredChunksSource).toContain('"run-detail-export-deliverable-dialog"');
    expect(deferredChunksSource).toContain('"run-detail-generate-adr-from-run-modal"');
    expect(deferredChunksSource).toContain('"run-detail-compare-to-baseline-cta"');
    expect(tabbedDeferredChunksSource).toContain("createDeferredComponentFromManifest");
    expect(tabbedDeferredChunksSource).toContain('"run-detail-post-commit-habit-loop"');
    expect(tabbedDeferredChunksSource).toContain('"run-detail-architecture-graph-section"');
    expect(tabbedDeferredIslandsSource).toContain("run-detail-tabbed-deferred-chunks");
    expect(tabbedDeferredIslandsSource).toContain("RunDetailPostCommitHabitLoopCardDeferred");
    expect(tabbedDeferredIslandsSource).toContain("RunDetailArchitectureGraphSectionDeferred");
    expect(tabbedDeferredIslandsSource).not.toContain("next/dynamic");
    expect(manifestLoaderSource).toContain('import("@/components/reviews/ReviewWorkspaceShell")');
    expect(manifestLoaderSource).toContain('import("@/components/reviews/RunDetailOverviewPanelClient")');
    expect(manifestLoaderSource).toContain('import("@/components/architecture/ArchitectureCreatedReviewWorkspaceShell")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailEvidenceTabPanel")',
    );
    expect(manifestLoaderSource).not.toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailBelowFoldSections")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailCreateHomeEvidencePanel")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailCreateHomeActivityPanel")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/components/reviews/technology-baseline/TechnologyBaselineSection")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/ChangesSinceLastReviewBanner")');
    expect(manifestLoaderSource).toContain('import("@/components/RunSavingsSummary")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailDecisionDeltaPanel")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailRunExplanationCollapsible")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailActivitySourcesPanel")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailWorkspaceChrome")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailWorkspaceSummaryStripTabAware")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailWorkspaceStickyActionsResolved")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunDetailSectionNav")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunDetailOutcomeCards")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArtifactsExportsSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailOperatorTechnicalForensicsPanel")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailSponsorBottomLine")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailReviewPackageDoThisNextResolved")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailReviewPackageSponsorHandoffGate")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/help/HelpPageSituationRegistrar")');
    expect(manifestLoaderSource).toContain(
      'import("@/components/review-intake/ReviewGenerationCreatedNotice")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunProgressTracker")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunEstimatedLlmCostCard")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailCaptureEvidenceSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailManifestSummarySection")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunAgentResultsSummaryCard")');
    expect(manifestLoaderSource).toContain('import("@/components/reviews/ReviewAgentExecutionLogSection")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunRetrievalGroundingSummaryCard")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailRunMetadataSection")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunDetailLastFailureCard")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunTrustEvidenceCardSection")');
    expect(manifestLoaderSource).toContain('import("@/components/SampleReviewPackageSummary")');
    expect(manifestLoaderSource).toContain('import("@/components/architecture/ArchitectureCreateWorkItemSection")');
    expect(manifestLoaderSource).toContain('import("@/components/architecture/ArchitectureSponsorSharingPanel")');
    expect(manifestLoaderSource).toContain('import("@/components/FirstWeekRouteGuidance")');
    expect(manifestLoaderSource).toContain('import("@/components/reviews/RunDetailColdOpenOrientationClient")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunExplanationConfidenceBanner")');
    expect(manifestLoaderSource).toContain('import("@/components/reviews/RunDetailGovernanceAlerts")');
    expect(manifestLoaderSource).toContain('import("@/components/draft-intake/WhatIfBranchCompareBanner")');
    expect(manifestLoaderSource).toContain('import("@/components/usability/CommitBlockingFindingsBanner")');
    expect(manifestLoaderSource).toContain('import("@/components/usability/StalledReviewGuidanceCallout")');
    expect(manifestLoaderSource).toContain('import("@/components/cto-demo/CtoDemoReviewRouteGuard")');
    expect(manifestLoaderSource).toContain('import("@/components/findings/ReviewDetailPolicyPackImpactSection")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunDetailTabbedSectionNav")');
    expect(manifestLoaderSource).toContain('import("@/components/BeforeAfterDeltaPanel")');
    expect(manifestLoaderSource).toContain('import("@/components/governance/RecurrenceSchedulePostCommitCard")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailRetrievalGroundingSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailAdvancedAnalysisSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailExecutiveSummaryCtaCard")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/ReviewPackagePrimaryActionTabAware")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/ReviewPackageSponsorHandoffStrip")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/ReviewPackageDoThisNextStrip")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailGovernanceDecisionSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailReviewPackageSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailSubmittedArchitectureSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailGovernanceCta")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailBuyerPilotConversionSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailBuyerModeFallbackBanner")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailReviewPackageShareRow")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailDemoMarketingChrome")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailManifestSummaryAlerts")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailHolisticCriticPanel")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailRunActionsSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/components/golden-walkthrough/GoldenSponsorPackageWalkthroughDestination")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/usability/ExportDeliverableDialog")');
    expect(manifestLoaderSource).toContain('import("@/components/GenerateAdrFromRunModal")');
    expect(manifestLoaderSource).toContain('import("@/components/CompareToBaselineCta")');
    expect(manifestLoaderSource).toContain('import("@/components/PostCommitHabitLoopCard")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailArchitectureGraphSection")',
    );
    expect(deferredChunksSource).toContain("RunDetailArchitectureCreateWorkItemSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailArchitectureSponsorSharingPanelDeferred");
    expect(deferredChunksSource).toContain("RunDetailSampleReviewPackageSummaryDeferred");
    expect(deferredChunksSource).toContain("RunDetailFirstWeekRouteGuidanceDeferred");
    expect(deferredChunksSource).toContain("RunDetailColdOpenOrientationDeferred");
    expect(deferredChunksSource).toContain("RunDetailExplanationConfidenceBannerDeferred");
    expect(deferredChunksSource).not.toContain('import("@/components/SampleReviewPackageSummary")');
    expect(deferredChunksSource).not.toContain('import("@/components/architecture/ArchitectureCreateWorkItemSection")');
    expect(deferredChunksSource).not.toContain('import("@/components/architecture/ArchitectureSponsorSharingPanel")');
    expect(deferredChunksSource).not.toContain('import("@/components/FirstWeekRouteGuidance")');
    expect(deferredChunksSource).not.toContain('import("@/components/reviews/RunDetailColdOpenOrientationClient")');
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunExplanationConfidenceBanner")');
    expect(deferredChunksSource).toContain("RunDetailArchitectureCreatedWorkspaceDeferred");
    expect(deferredChunksSource).not.toContain('import("@/components/architecture/ArchitectureCreatedWorkspace")');
    expect(deferredChunksSource).toContain("RunDetailProgressTrackerDeferred");
    expect(deferredChunksSource).toContain("RunDetailAgentResultsSummaryCardDeferred");
    expect(deferredChunksSource).toContain("RunDetailReviewAgentExecutionLogSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailRetrievalGroundingSummaryCardDeferred");
    expect(deferredChunksSource).toContain("RunDetailRunMetadataSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailLastFailureCardDeferred");
    expect(deferredChunksSource).toContain("RunDetailTrustEvidenceCardSectionDeferred");
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunAgentResultsSummaryCard")');
    expect(deferredChunksSource).not.toContain('import("@/components/reviews/ReviewAgentExecutionLogSection")');
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunRetrievalGroundingSummaryCard")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailRunMetadataSection")');
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunDetailLastFailureCard")');
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunTrustEvidenceCardSection")');
    expect(deferredChunksSource).toContain("RunDetailOutcomeCardsDeferred");
    expect(deferredChunksSource).toContain("RunDetailGovernanceAlertsDeferred");
    expect(deferredChunksSource).toContain("RunDetailWhatIfBranchCompareBannerDeferred");
    expect(deferredChunksSource).toContain("RunDetailCommitBlockingFindingsBannerDeferred");
    expect(deferredChunksSource).toContain("RunDetailStalledReviewGuidanceCalloutDeferred");
    expect(deferredChunksSource).toContain("RunDetailCtoDemoReviewRouteGuardDeferred");
    expect(deferredChunksSource).toContain("RunDetailPolicyPackImpactCalloutDeferred");
    expect(deferredChunksSource).not.toContain('import("@/components/reviews/RunDetailGovernanceAlerts")');
    expect(deferredChunksSource).not.toContain('import("@/components/draft-intake/WhatIfBranchCompareBanner")');
    expect(deferredChunksSource).not.toContain('import("@/components/usability/CommitBlockingFindingsBanner")');
    expect(deferredChunksSource).not.toContain('import("@/components/usability/StalledReviewGuidanceCallout")');
    expect(deferredChunksSource).not.toContain('import("@/components/cto-demo/CtoDemoReviewRouteGuard")');
    expect(deferredChunksSource).not.toContain('import("@/components/findings/ReviewDetailPolicyPackImpactSection")');
    expect(deferredChunksSource).toContain("RunDetailTabbedSectionNavDeferred");
    expect(deferredChunksSource).toContain("RunDetailActivityTabSectionNavDeferred");
    expect(deferredChunksSource).toContain("OperatorRelatedSurfacesDisclosureDeferred");
    expect(deferredChunksSource).toContain("BeforeAfterDeltaPanelDeferred");
    expect(deferredChunksSource).toContain("RecurrenceSchedulePostCommitCardDeferred");
    expect(deferredChunksSource).toContain("RunDetailRetrievalGroundingSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailAdvancedAnalysisSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailSponsorReportCtaCardDeferred");
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunDetailTabbedSectionNav")');
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunDetailActivityTabSectionNav")');
    expect(deferredChunksSource).not.toContain('import("@/components/BeforeAfterDeltaPanel")');
    expect(deferredChunksSource).not.toContain('import("@/components/governance/RecurrenceSchedulePostCommitCard")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailRetrievalGroundingSection")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailAdvancedAnalysisSection")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailExecutiveSummaryCtaCard")');
    expect(deferredChunksSource).toContain("RunDetailOperatorTechnicalForensicsPanelDeferred");
    expect(deferredChunksSource).toContain("RunDetailArtifactsExportsSectionDeferred");
    expect(deferredChunksSource).toContain("ReviewDetailWorkspaceDeferred");
    expect(deferredChunksSource).not.toContain('import("@/components/reviews/ReviewWorkspaceShell")');
    expect(deferredChunksSource).toContain("RunDetailOverviewPanelClientDeferred");
    expect(deferredChunksSource).not.toContain('import("@/components/reviews/RunDetailOverviewPanelClient")');
    expect(deferredChunksSource).toContain("RunDetailWorkspaceHeaderDeferred");
    expect(deferredChunksSource).toContain("RunDetailWorkspaceSummaryStripDeferred");
    expect(deferredChunksSource).toContain("RunDetailWorkspaceBlockingBannerDeferred");
    expect(deferredChunksSource).toContain("ReviewPackagePrimaryActionDeferred");
    expect(deferredChunksSource).toContain("ReviewPackageSponsorHandoffStripDeferred");
    expect(deferredChunksSource).toContain("ReviewPackageDoThisNextStripDeferred");
    expect(deferredChunksSource).toContain("RunDetailGovernanceDecisionSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailReviewPackageSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailSubmittedArchitectureSectionDeferred");
    expect(deferredChunksSource).not.toContain('import("./ReviewPackagePrimaryActionTabAware")');
    expect(deferredChunksSource).not.toContain('import("./ReviewPackageSponsorHandoffStrip")');
    expect(deferredChunksSource).not.toContain('import("./ReviewPackageDoThisNextStrip")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailGovernanceDecisionSection")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailReviewPackageSection")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailSubmittedArchitectureSection")');
    expect(deferredChunksSource).toContain("RunDetailWorkspaceStickyActionsResolvedDeferred");
    expect(deferredChunksSource).toContain("RunDetailWorkspaceStickyActionsDeferred");
    expect(deferredChunksSource).toContain("ReviewPackagePrimaryActionDeferred");
    expect(deferredChunksSource).toContain("RunDetailSponsorBottomLineDeferred");
    expect(deferredChunksSource).toContain("RunDetailSectionNavDeferred");
    expect(deferredChunksSource).toContain("RunDetailManifestSummarySectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailSubmittedArchitectureSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailCaptureEvidenceSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailGovernanceDecisionSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailReviewPackageSectionDeferred");
    expect(deferredChunksSource).toContain("RunDetailBuyerModeFallbackBannerDeferred");
    expect(deferredChunksSource).not.toContain('import("./RunDetailWorkspaceChrome")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailWorkspaceStickyActions")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailWorkspaceStickyActionsResolved")');
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunDetailSectionNav")');
    expect(deferredChunksSource).not.toContain(
      'import("./RunDetailWorkspaceSummaryStripTabAware")',
    );
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunDetailOutcomeCards")');
    expect(deferredChunksSource).not.toContain(
      'import("./RunDetailOperatorTechnicalForensicsPanel")',
    );
    expect(deferredChunksSource).not.toContain('import("./RunDetailArtifactsExportsSection")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailSponsorBottomLine")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailReviewPackageDoThisNextResolved")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailReviewPackageSponsorHandoffGate")');
    expect(deferredChunksSource).not.toContain('import("@/components/help/HelpPageSituationRegistrar")');
    expect(deferredChunksSource).not.toContain(
      'import("@/components/review-intake/ReviewGenerationCreatedNotice")',
    );
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunProgressTracker")');
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunEstimatedLlmCostCard")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailCaptureEvidenceSection")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailManifestSummarySection")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailBuyerPilotConversionSection")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailExecutiveSummaryCtaCard")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailGovernanceCta")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailBuyerModeFallbackBanner")');
    expect(deferredChunksSource).toContain("RunDetailEvidenceTabPanelDeferred");
    expect(deferredChunksSource).not.toContain('import("./RunDetailEvidenceTabPanel")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailReviewPackageShareRow")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailDemoMarketingChrome")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailManifestSummaryAlerts")');
    expect(deferredChunksSource).not.toContain('import("@/components/runs/RunDetailOutcomeCards")');
    expect(deferredChunksSource).not.toContain(
      'import("./RunDetailOperatorTechnicalForensicsPanel")',
    );
    expect(deferredChunksSource).not.toContain('import("./RunDetailArtifactsExportsSection")');
    expect(deferredChunksSource).toContain("RunDetailReviewPackageDoThisNextResolvedDeferred");
    expect(deferredChunksSource).toContain("RunDetailReviewPackageSponsorHandoffGateDeferred");
    expect(deferredChunksSource).not.toContain('import("./RunDetailReviewPackageDoThisNextResolved")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailReviewPackageSponsorHandoffGate")');
    expect(deferredChunksSource).toContain("RunDetailCreateHomeEvidencePanelDeferred");
    expect(deferredChunksSource).toContain("RunDetailCreateHomeActivityPanelDeferred");
    expect(deferredChunksSource).not.toContain('import("./RunDetailCreateHomeEvidencePanel")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailCreateHomeActivityPanel")');
    expect(deferredChunksSource).toContain("RunDetailActivitySourcesPanelDeferred");
    expect(deferredChunksSource).not.toContain('import("./RunDetailActivitySourcesPanel")');
    expect(deferredChunksSource).toContain("GoldenSponsorPackageWalkthroughDestinationDeferred");
    expect(deferredChunksSource).not.toContain(
      'import("@/components/golden-walkthrough/GoldenSponsorPackageWalkthroughDestination")',
    );
    expect(deferredChunksSource).not.toContain('import("./RunDetailHolisticCriticPanel")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailRunActionsSection")');
    expect(deferredChunksSource).not.toContain('import("@/components/usability/ExportDeliverableDialog")');
    expect(deferredChunksSource).not.toContain('import("@/components/GenerateAdrFromRunModal")');
    expect(deferredChunksSource).not.toContain('import("@/components/CompareToBaselineCta")');
  });

  it("dynamic-imports findings/explanation client leaves (TB-2021)", () => {
    expect(explanationCollapsibleSource).not.toMatch(
      /import\s+\{\s*RunDetailFindingsWorkspace\s*\}\s+from\s+["']\.\/RunDetailFindingsWorkspace["']/,
    );
    expect(explanationCollapsibleSource).not.toMatch(
      /import\s+\{\s*FindingsWhatIfAnalysisPanel\s*\}\s+from/,
    );
    expect(explanationCollapsibleSource).not.toMatch(
      /import\s+\{\s*RunExplanationSection\s*\}\s+from/,
    );
    expect(explanationCollapsibleSource).not.toMatch(
      /import\s+\{\s*RunFindingExplainabilityTable\s*\}\s+from/,
    );
    expect(explanationCollapsibleSource).not.toContain("next/dynamic");
    expect(explanationCollapsibleSource).toContain("run-detail-explanation-collapsible-deferred-chunks");
    expect(explanationCollapsibleSource).toContain("RunDetailFindingsWorkspaceDeferred");
    expect(explanationCollapsibleSource).toContain("FindingsWhatIfAnalysisPanelDeferred");
    expect(explanationCollapsibleSource).toContain("RunExplanationSectionDeferred");
    expect(explanationCollapsibleSource).toContain("RunFindingExplainabilityTableDeferred");
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailFindingsWorkspace")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/findings/FindingsWhatIfAnalysisPanel")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunExplanationSection")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunFindingExplainabilityTable")');
  });

  it("dynamic-imports below-fold habit/authority/grounding islands (TB-2021)", () => {
    expect(belowFoldSource).not.toMatch(
      /import\s+\{\s*PostCommitHabitLoopCard\s*\}\s+from/,
    );
    expect(belowFoldSource).not.toMatch(
      /import\s+\{\s*RecurrenceSchedulePostCommitCard\s*\}\s+from/,
    );
    expect(belowFoldSource).not.toMatch(
      /import\s+\{\s*RunDetailAuthorityChainSection\s*\}\s+from/,
    );
    expect(belowFoldSource).not.toMatch(
      /import\s+\{\s*RunDetailRetrievalGroundingSection\s*\}\s+from/,
    );
    expect(belowFoldSource).not.toContain('./RunDetailArtifactsExportsSection"');
    expect(belowFoldSource).toContain("RunDetailArtifactsExportsSectionDeferred");
    expect(belowFoldSource).toContain("RunDetailPostCommitHabitLoopCardDeferred");
    expect(belowFoldSource).toContain("RecurrenceSchedulePostCommitCardDeferred");
    expect(belowFoldSource).toContain("RunDetailAuthorityChainSectionDeferred");
    expect(belowFoldSource).toContain("RunDetailRetrievalGroundingSectionDeferred");
    expect(belowFoldSource).not.toContain("next/dynamic");
    expect(manifestLoaderSource).toContain('import("@/components/PostCommitHabitLoopCard")');
    expect(manifestLoaderSource).toContain(
      'import("@/components/governance/RecurrenceSchedulePostCommitCard")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailAuthorityChainSection")',
    );
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailRetrievalGroundingSection")',
    );
  });

  it("dynamic-imports mid/decision-delta/explanation leaves (wave 10)", () => {
    expect(midDeferredSource).not.toContain('@/components/ChangesSinceLastReviewBanner"');
    expect(midDeferredSource).not.toContain('@/components/RunSavingsSummary"');
    expect(midDeferredSource).toContain("ChangesSinceLastReviewBannerDeferred");
    expect(midDeferredSource).toContain("RunSavingsSummaryDeferred");
    expect(midDeferredSource).toContain("run-detail-page-view-deferred-chunks");

    expect(decisionDeltaDeferredSource).not.toContain('./RunDetailDecisionDeltaPanel"');
    expect(decisionDeltaDeferredSource).toContain("RunDetailDecisionDeltaPanelDeferred");
    expect(decisionDeltaDeferredSource).toContain("run-detail-page-view-deferred-chunks");

    expect(explanationDeferredSource).not.toContain('./RunDetailRunExplanationCollapsible"');
    expect(explanationDeferredSource).toContain("RunDetailRunExplanationCollapsibleDeferred");
    expect(explanationDeferredSource).toContain("run-detail-page-view-deferred-chunks");

    expect(explanationCollapsibleSource).not.toContain("next/dynamic");
    expect(explanationCollapsibleSource).toContain("run-detail-explanation-collapsible-deferred-chunks");
    expect(explanationCollapsibleSource).toContain("FindingsWhatIfAnalysisPanelDeferred");
    expect(explanationCollapsibleSource).toContain("RunDetailFindingsWorkspaceDeferred");
    expect(explanationCollapsibleSource).toContain("RunExplanationSectionDeferred");
    expect(explanationCollapsibleSource).toContain("RunFindingExplainabilityTableDeferred");
    expect(manifestLoaderSource).toContain('import("@/components/findings/FindingsWhatIfAnalysisPanel")');
    expect(manifestLoaderSource).toContain(
      'import("@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailFindingsWorkspace")',
    );
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunExplanationSection")');
    expect(manifestLoaderSource).toContain('import("@/components/runs/RunFindingExplainabilityTable")');

    expect(sponsorBriefingSource).not.toContain("next/dynamic");
    expect(sponsorBriefingSource).toContain("run-detail-sponsor-briefing-deferred-chunks");
    expect(sponsorBriefingSource).toContain("EmailRunToSponsorBannerDeferred");
    expect(sponsorBriefingSource).toContain("PilotRoiValidationHandoffClientDeferred");
    expect(manifestLoaderSource).toContain('import("@/components/EmailRunToSponsorBanner")');
    expect(manifestLoaderSource).toContain('import("@/components/pilots/PilotRoiValidationHandoffCard")');

    expect(deferredChunksSource).toContain("ChangesSinceLastReviewBannerDeferred");
    expect(deferredChunksSource).toContain("RunSavingsSummaryDeferred");
    expect(deferredChunksSource).toContain("RunDetailDecisionDeltaPanelDeferred");
    expect(deferredChunksSource).toContain("RunDetailRunExplanationCollapsibleDeferred");
    expect(deferredChunksSource).not.toContain('import("@/components/ChangesSinceLastReviewBanner")');
    expect(deferredChunksSource).not.toContain('import("@/components/RunSavingsSummary")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailDecisionDeltaPanel")');
    expect(deferredChunksSource).not.toContain('import("./RunDetailRunExplanationCollapsible")');
  });

  it("splits below-fold into nested Suspense boundaries (TB-2026)", () => {
    expect(belowFoldSource).toContain("RunDetailBelowFoldPipelineAsync");
    expect(belowFoldSource).toContain("RunDetailBelowFoldProjectContextAsync");
    expect(belowFoldSource).toContain("RunDetailBelowFoldPipelineSkeleton");
    expect(belowFoldSource).toContain("RunDetailBelowFoldProjectContextSkeleton");
    expect(belowFoldSource).toMatch(/export function RunDetailBelowFoldSections/);
    expect(belowFoldSource).not.toContain("loadRunDetailBelowFoldDeferredModel");
    expect(belowFoldSource).not.toContain("next/dynamic");
    expect(belowFoldSource).toContain("RunDetailAuthorityChainSectionDeferred");
    expect(belowFoldSource).toContain("RunDetailPostCommitHabitLoopCardDeferred");
    expect(belowFoldSource).toContain("BeforeAfterDeltaPanelDeferred");
  });
});
