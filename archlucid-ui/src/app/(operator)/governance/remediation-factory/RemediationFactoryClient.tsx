"use client";

import Link from "next/link";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { EnterpriseCompactEmptyState } from "@/components/EnterpriseCompactEmptyState";
import { CopyIdButton } from "@/components/CopyIdButton";
import { ShortcutHint } from "@/components/ShortcutHint";
import { OperatorPageFreshnessMetadata } from "@/components/operator/OperatorPageFreshnessMetadata";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { SecurityEvidencePathInspectPanel } from "@/components/security/SecurityEvidencePathInspectPanel";
import { RemediationFactoryRankedPathAskHandoff } from "@/components/remediation-factory/RemediationFactoryRankedPathAskHandoff";
import { FatalPageReportProblemSupportRow } from "@/components/support/FatalPageReportProblemAction";
import { OperatorErrorRecoveryContract } from "@/components/usability/OperatorErrorRecoveryContract";
import { PageShortcutsDisclosure } from "@/components/usability/PageShortcutsDisclosure";
import {
  SecureNowArchitectOutcomeMetricsPanel,
  type SecureNowArchitectOutcomeQueryState,
} from "@/components/security/SecureNowArchitectOutcomeMetricsPanel";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import {
  formatSecurityEvidencePathKindLabel,
  formatSecurityEvidencePathRankOrderDisplay,
} from "@/lib/security-evidence-path-presentation";
import { buildRemediationSimulatorScoreBreakdownCopy } from "@/lib/remediation-priority-reader-sentence";
import { resolveRemediationPriorityQueueRankOrder } from "@/lib/remediation-priority-when-band";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { useLatestPartialCaptureSnapshotId } from "@/hooks/use-latest-partial-capture-snapshot-id";
import { useSecureNowCollectionSetupInput } from "@/hooks/use-securenow-collection-setup-input";
import { useSecureNowPartialCaptureReturnPath } from "@/hooks/use-securenow-partial-capture-return-path";
import { SECURENOW_PARTIAL_CAPTURE_RANKED_PATHS_LINE } from "@/lib/product-line/securenow-partial-capture-honesty-copy";
import { REMEDIATION_FACTORY_PRIORITY_QUEUE_PARTIAL_RANK_LINE } from "@/lib/remediation-factory/remediation-factory-priority-queue-partial-rank-copy";
import { SecureNowPartialCaptureRecoveryParagraph } from "@/components/product-line/SecureNowPartialCaptureRecoveryLinks";
import { isSecureNowCollectionSetupComplete } from "@/lib/product-line/format-securenow-collection-setup-progress";
import { SecureNowPilotWalkthroughBanner } from "@/components/product-line/SecureNowPilotWalkthroughBanner";
import { SecureNowRemediationFactoryStepFocusBanner } from "@/components/product-line/SecureNowRemediationFactoryStepFocusBanner";
import { SecureNowRemediationFactoryCollectionSetupBanner } from "@/components/product-line/SecureNowRemediationFactoryCollectionSetupBanner";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SecureNowAdminSecondCapturePathDeltaStrip } from "@/components/product-line/SecureNowAdminSecondCapturePathDeltaStrip";
import { SecureNowAdoptionFrictionNextStepAuto } from "@/components/product-line/SecureNowAdoptionFrictionNextStepAuto";
import { SecureNowReaderScopeWorkbenchStrip } from "@/components/product-line/SecureNowReaderScopeWorkbenchStrip";
import { SecureNowSponsorRoiCollectionScopeHonestyLine } from "@/components/product-line/SecureNowSponsorRoiCollectionScopeHonestyLine";
import { StatusTag } from "@/components/ui/status-tag";
import { Button } from "@/components/ui/button";
import { RefreshButton } from "@/components/ui/refresh-button";
import {
  PageContextualHelpButton,
  PAGE_HELP_SHORT_TRIGGER_TEXT,
} from "@/components/usability/PageContextualHelpButton";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeaderCell,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { useRemediationFactoryShortcuts } from "@/hooks/useRemediationFactoryShortcuts";
import { focusGovernanceFindingsQueuePathInspectPanel } from "@/hooks/use-governance-findings-queue-path-inspect-shortcuts";
import {
  focusRemediationFactoryEvidence,
  focusRemediationFactoryQueueRow,
} from "@/lib/governance/governance-findings-queue-keyboard-focus";
import { SecurityEvidencePathAuthorityNotice } from "@/components/security/SecurityEvidencePathAuthorityNotice";
import { fetchRemediationScoreExplanation } from "@/lib/remediation-factory-api";
import { formatRemediationPriorityReaderSurfaceSentence } from "@/lib/remediation-priority-reader-surface";
import {
  REMEDIATION_FACTORY_SIMULATOR_NOT_INVENTORY_CAPTURE_LINE,
  REMEDIATION_FACTORY_SIMULATOR_RANK_DISCIPLINE,
} from "@/lib/remediation-factory-simulator-rank-honesty-copy";
import { REMEDIATION_FACTORY_SIMULATOR_PARTIAL_CAPTURE_LINE } from "@/lib/remediation-factory/remediation-factory-simulator-partial-capture-copy";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import { REMEDIATION_FACTORY_CORE_READ_RETRY_RANK_UNCHANGED_LINE } from "@/lib/remediation-factory/remediation-factory-core-read-honesty-copy";
import {
  remediationFactoryExecutiveMetricsErrorRecovery,
  remediationFactoryPriorityQueueErrorRecovery,
  remediationFactoryRankedPathsErrorRecovery,
} from "@/lib/remediation-factory/remediation-factory-error-recovery";
import { remediationFactoryRankedPathsEmptyForProductLine } from "@/lib/remediation-factory/remediation-factory-inventory-upload-href";
import { remediationFactoryPriorityQueueEmptyForProductLine } from "@/lib/remediation-factory/remediation-factory-priority-queue-empty-href";
import { REMEDIATION_WAVES_SECTION_ID } from "@/lib/remediation-wave-list-copy";
import type {
  RemediationFactoryMetrics,
  RemediationPrioritizationExplanation,
} from "@/lib/remediation-factory-types";
import {
  useRemediationFactoryMetricsQuery,
  useRemediationRankedFindingsQuery,
} from "@/hooks/use-remediation-factory-query";
import { useSecurityEvidenceRankedPathsQuery } from "@/hooks/use-security-evidence-ranked-paths-query";
import { useSecurityEvidencePathReportQuery } from "@/hooks/use-security-evidence-path-report-query";
import { useOperatorRelativeFreshnessNowMs } from "@/hooks/use-operator-relative-freshness-now-ms";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens-shell-typography";
import { OPERATOR_NAV_LINK_LABELS } from "@/lib/i18n";
import { remediationFactoryOpenFindingsHref } from "@/lib/remediation-factory/remediation-factory-open-findings-href";
import { remediationFactoryCutsForRankedPage } from "@/lib/remediation-factory/remediation-factory-page-cut-points";
import { formatRemediationFactoryRankedPathsPaginationLine } from "@/lib/remediation-factory/remediation-factory-ranked-path-page-line";
import {
  REMEDIATION_FACTORY_FINDINGS_AUDIENCE_LINE,
  remediationFactoryPriorityQueueFocusLine,
} from "@/lib/remediation-factory/remediation-factory-priority-queue-audience";
import { SECURENOW_REMEDIATION_FACTORY_PATH } from "@/lib/governance/governance-route-paths";
import { resolveSecureNowPageHeading } from "@/lib/product-line/securenow-page-heading";
import { remediationFactoryPathForProductLine } from "@/lib/product-line/securenow-remediation-factory-route";
import { remediationInstancesPathForProductLine } from "@/lib/product-line/securenow-remediation-instances-route";
import {
  remediationFactoryPathViewLabel,
  remediationFactorySelectedPathViewLine,
  resolveRemediationFactoryPathViewForRankedPath,
  type RemediationFactoryPathView,
} from "@/lib/governance/remediation-factory-path-view";
import {
  computeRemediationFactoryPriorityViewCounts,
  isRemediationFactoryPriorityViewFiltered,
  normalizeRemediationFactoryPriorityViewQuery,
  remediationFactoryPriorityFindingMatchesView,
  remediationFactoryPriorityViewLabel,
  type RemediationFactoryPriorityView,
} from "@/lib/governance/remediation-factory-priority-view";
import {
  SECURENOW_PATH_RANKED_PATHS_LEAD,
  SECURENOW_PATH_RANKED_PATHS_TITLE,
} from "@/lib/product-line/securenow-path-inspect-copy";
import {
  SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL,
} from "@/lib/product-line/securenow-ai-agent-exposure";
import { formatIsoUtcForDisplay } from "@/lib/format-iso-utc";
import { cn } from "@/lib/utils";

import { RemediationFactoryAttackPathReportSection } from "./RemediationFactoryAttackPathReportSection";
import { RemediationFactoryTopCutPointsSection } from "./RemediationFactoryTopCutPointsSection";
import { RemediationFactoryContextStrip } from "./RemediationFactoryContextStrip";
import { REMEDIATION_CONTROL_ID_NOT_STORED, RemediationFactoryPriorityTable } from "./RemediationFactoryPriorityTable";
import { RemediationFactoryPriorityQueueEmptyPartialHonesty } from "./RemediationFactoryPriorityQueueEmptyPartialHonesty";
import { RemediationFactoryPriorityQueueLoadFailurePartialHonesty } from "./RemediationFactoryPriorityQueueLoadFailurePartialHonesty";
import { RemediationFactoryExecutiveMetricsLoadFailurePartialHonesty } from "./RemediationFactoryExecutiveMetricsLoadFailurePartialHonesty";
import { RemediationFactoryRankedPathsLoadFailurePartialHonesty } from "./RemediationFactoryRankedPathsLoadFailurePartialHonesty";
import { RemediationFactoryRankedPathsEmptyPartialHonesty } from "./RemediationFactoryRankedPathsEmptyPartialHonesty";
import { RemediationFactoryRankedPathsEmptyAcceleratorHandoff } from "./RemediationFactoryRankedPathsEmptyAcceleratorHandoff";
import { RemediationFactoryRankedPathsViewFilterEmptyPartialHonesty } from "./RemediationFactoryRankedPathsViewFilterEmptyPartialHonesty";
import { RemediationFactorySimulatorLoadFailurePartialHonesty } from "./RemediationFactorySimulatorLoadFailurePartialHonesty";
import { REMEDIATION_FACTORY_RANKED_PATHS_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/remediation-factory/remediation-factory-ranked-paths-empty-not-load-failure-copy";
import { REMEDIATION_FACTORY_RANKED_PATHS_VIEW_FILTER_NOT_LOAD_FAILURE_LINE } from "@/lib/remediation-factory/remediation-factory-ranked-paths-view-filter-not-load-failure-copy";
import { RemediationFactoryRankedPathsShortcutHints } from "./RemediationFactoryRankedPathsShortcutHints";
import { RemediationFactoryRankedPathsTable } from "./RemediationFactoryRankedPathsTable";
import { remediationFactoryPageShortcutsDisclosureEntries } from "./remediation-factory-page-shortcuts-disclosure";
import {
  computeRemediationFactoryRankedPathViewCounts,
  isRemediationFactoryRankedPathViewFiltered,
  normalizeRemediationFactoryPathViewQuery,
  remediationFactoryRankedFindingMatchesSelectedFindingId,
  remediationFactoryRankedPathMatchesSelectedPathId,
  remediationFactoryRankedPathMatchesView,
  remediationFactoryRankedPathViewFilteredCount,
  shouldSkipRemediationFactoryPathViewNavigation,
} from "./remediation-factory-ranked-path-view-counts";
import {
  resolveAttackPathReportSnapshotId,
  shouldShowAttackPathReportRankedSnapshotHint,
} from "./resolve-attack-path-report-snapshot-id";
import {
  REMEDIATION_FACTORY_ARCHITECT_SNAPSHOTS_EMPTY,
  REMEDIATION_FACTORY_EXECUTIVE_METRICS_LOADING,
  REMEDIATION_FACTORY_PATH_INSPECT_SELECT_PROMPT,
  REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY,
  REMEDIATION_FACTORY_RANKED_PATHS_EMPTY,
  REMEDIATION_FACTORY_SIMULATOR_SELECT_PROMPT,
  resolveRemediationFactoryPathInspectSelectPrompt,
  resolveRemediationFactoryPriorityQueueEmptyState,
  resolveRemediationFactoryRankedPathsEmptyState,
  resolveRemediationFactorySimulatorSelectPrompt,
  resolveRemediationFactoryArchitectSnapshotsEmptyState,
} from "./remediation-factory-empty-states";
import {
  buildRemediationFactoryExecutiveMetricPresentations,
  REMEDIATION_FACTORY_EXECUTIVE_METRICS_SCOPE,
  REMEDIATION_FACTORY_EXECUTIVE_METRICS_TITLE,
} from "./remediation-factory-metric-presentation";
import {
  remediationFactoryDataStaleCue,
  remediationFactoryFreshnessLabel,
  resolveRemediationFactoryLastRefreshedAt,
} from "./remediation-factory-freshness";
import { useRemediationFactoryUrlState } from "./use-remediation-factory-url-state";
import {
  REMEDIATION_FACTORY_RANKED_PAGE_PARAM,
  REMEDIATION_FACTORY_RANKED_PATHS_DEFAULT_PAGE_SIZE,
} from "./remediation-factory-url-state";
import {
  REMEDIATION_FACTORY_OPEN_WAVES_LABEL,
  REMEDIATION_FACTORY_PAGE_SUBTITLE,
  REMEDIATION_FACTORY_PATH_INSPECT_PANEL_ID,
  REMEDIATION_FACTORY_PRIMARY_CONTENT_ID,
  REMEDIATION_FACTORY_RANKED_PATHS_LOADING,
  REMEDIATION_FACTORY_SKIP_LINK_LABEL,
} from "./remediation-factory-page-copy";
import { RemediationFactoryMetricsMeasurementDisclosure } from "./RemediationFactoryMetricsMeasurementDisclosure";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";

const REMEDIATION_FACTORY_SECURITY_ONLY_VIEWS = new Set<string>([
  "ai-agent-exposure",
  "retrieval-store-write-exposure",
  "ai-egress-exposure",
  "declared-influence-exposure",
]);

const PRIORITY_VIEWS: ReadonlyArray<{ readonly value: RemediationFactoryPriorityView; readonly label: string }> = [
  { value: "all", label: "All findings" },
  { value: "ai-agent-exposure", label: SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL },
  { value: "retrieval-store-write-exposure", label: SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL },
  { value: "ai-egress-exposure", label: SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL },
  { value: "declared-influence-exposure", label: SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL },
];

const PATH_VIEWS = [
  { value: "all", label: "All paths" },
  { value: "public-exposure", label: "Public exposure" },
  { value: "privilege", label: "Privilege paths" },
  { value: "insufficient-evidence", label: "Insufficient evidence" },
  { value: "ai-agent-exposure", label: SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL },
  { value: "retrieval-store-write-exposure", label: SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL },
  { value: "ai-egress-exposure", label: SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL },
  { value: "declared-influence-exposure", label: SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL },
] as const;

function ExecutiveMetricsGrid(props: { readonly metrics: RemediationFactoryMetrics; readonly openFindingsHref: string; readonly productLine: ProductLineId }) {
  const tiles = buildRemediationFactoryExecutiveMetricPresentations({
    metrics: props.metrics,
    openFindingsHref: props.openFindingsHref,
    productLine: props.productLine,
  });

  return (
    <section aria-labelledby="remediation-executive-metrics-heading" className="space-y-3">
      <header className="space-y-1">
        <h2 id="remediation-executive-metrics-heading" className={OPERATOR_TYPOGRAPHY.sectionTitle}>
          {REMEDIATION_FACTORY_EXECUTIVE_METRICS_TITLE}
        </h2>
        <p className={OPERATOR_TYPOGRAPHY.helper}>{REMEDIATION_FACTORY_EXECUTIVE_METRICS_SCOPE}</p>
        <SecureNowSponsorRoiCollectionScopeHonestyLine
          className={OPERATOR_TYPOGRAPHY.helper}
          testId="remediation-executive-metrics-collection-scope-honesty"
        />
      </header>
      <EnterpriseTable ariaLabel="Executive remediation metrics">
        <EnterpriseTableHead>
          <EnterpriseTableRow>
            <EnterpriseTableHeaderCell>Metric</EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell className="text-right">Value</EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>What it measures</EnterpriseTableHeaderCell>
          </EnterpriseTableRow>
        </EnterpriseTableHead>
        <EnterpriseTableBody>
          {tiles.map((tile) => {
            const href = tile.presentation.href;
            const metricLabel =
              href !== undefined && href.length > 0 ? (
                <Link href={href} className={OPERATOR_LINK.inline}>
                  {tile.label}
                </Link>
              ) : (
                tile.label
              );

            return (
              <EnterpriseTableRow key={tile.key} data-testid={`remediation-metric-${tile.label}`}>
                <EnterpriseTableCell>{metricLabel}</EnterpriseTableCell>
                <EnterpriseTableCell className="text-right tabular-nums">
                  <span className={OPERATOR_TYPOGRAPHY.dataValue}>{tile.presentation.displayValue}</span>
                  {tile.presentation.state === "notMeasured" ? (
                    <StatusTag kind="draft" label="Not measured" />
                  ) : null}
                </EnterpriseTableCell>
                <EnterpriseTableCell>
                  <p className={OPERATOR_TYPOGRAPHY.helper}>{tile.presentation.scopeNote}</p>
                  {tile.hint ? <p className={OPERATOR_TYPOGRAPHY.helper}>{tile.hint}</p> : null}
                </EnterpriseTableCell>
              </EnterpriseTableRow>
            );
          })}
        </EnterpriseTableBody>
      </EnterpriseTable>
      <RemediationFactoryMetricsMeasurementDisclosure />
    </section>
  );
}

function RemediationSimulatorOutput(props: {
  readonly explanation: RemediationPrioritizationExplanation;
  readonly generatedAt: Date;
}) {
  const { productLine } = useProductLine();
  const partialCapture = useLatestSnapshotCaptureIsPartial(isSecureNowProductLine(productLine));
  const generatedAtIso = props.generatedAt.toISOString();
  const { ruleLine, copyPayload } = buildRemediationSimulatorScoreBreakdownCopy({
    findingId: props.explanation.findingId,
    generatedAtIso,
    ruleVersion: props.explanation.ruleVersion,
    explanationSummary: props.explanation.explanationSummary,
  });

  return (
    <div
      className="space-y-2 rounded border border-border bg-muted/30 p-3"
      data-testid="remediation-simulator-output"
    >
      <div className="flex flex-wrap items-center gap-2">
        <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>Score breakdown</h3>
        <StatusTag kind="neutral" label="Simulator — not a live scanner feed" />
      </div>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
        This explains the queue ranking; it does not apply a remediation.
      </p>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-simulator-rank-discipline">
        {REMEDIATION_FACTORY_SIMULATOR_RANK_DISCIPLINE}
      </p>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-simulator-not-inventory-capture">
        {REMEDIATION_FACTORY_SIMULATOR_NOT_INVENTORY_CAPTURE_LINE}
      </p>
      <SecurityEvidencePathAuthorityNotice
        authority={props.explanation.stateAwarePathAuthority}
        testId="remediation-simulator-authority-withhold"
      />
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)} data-testid="remediation-simulator-reader-sentence">
        {formatRemediationPriorityReaderSurfaceSentence(
          props.explanation.breakdownJson,
          props.explanation.stateAwarePathAuthority,
        )}
      </p>
      {partialCapture ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-simulator-partial-capture">
          {REMEDIATION_FACTORY_SIMULATOR_PARTIAL_CAPTURE_LINE}
        </p>
      ) : null}
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
        Finding{" "}
        <span className="font-mono">{props.explanation.findingId}</span>
        <CopyIdButton value={props.explanation.findingId} aria-label="Copy finding ID" />
      </p>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
        Generated {formatIsoUtcForDisplay(props.generatedAt.toISOString())}
      </p>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
        Rule version: {props.explanation.ruleVersion}
      </p>
      {ruleLine !== null ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>{ruleLine}</p>
      ) : null}
      <div className="flex items-center gap-2">
        <CopyIdButton value={copyPayload} aria-label="Copy score breakdown" />
        <span className={OPERATOR_TYPOGRAPHY.helper}>Copy citable breakdown</span>
      </div>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
        Copies this explanation. It does not create a sealed review record.
      </p>
    </div>
  );
}

export function RemediationFactoryClient() {
  const { productLine } = useProductLine();
  const router = useRouter();
  const searchParams = useSearchParams();
  const linkedRunIdFromUrl = (searchParams.get("runId") ?? "").trim();
  const pathname = usePathname() ?? "";
  const navHref = remediationFactoryPathForProductLine(productLine);
  const pageTitle = resolveSecureNowPageHeading(
    productLine,
    OPERATOR_NAV_LINK_LABELS.remediationFactory,
    SECURENOW_REMEDIATION_FACTORY_PATH,
  );
  const openFindingsHref = remediationFactoryOpenFindingsHref(productLine);
  const {
    findingId: selectedFindingId,
    pathId: selectedPathId,
    rankedPage,
    syncSelection,
    selectFinding,
    selectPath: selectPathFromUrlState,
    setRankedPage,
    ...urlState
  } = useRemediationFactoryUrlState(productLine);
  const { collectionInput, isPending: collectionInputPending } = useSecureNowCollectionSetupInput({
    snapshotCaptureSucceeded: null,
  });
  const latestCapturePartial = useLatestSnapshotCaptureIsPartial(productLine === "security");
  const partialCaptureSnapshotId = useLatestPartialCaptureSnapshotId(latestCapturePartial);
  const partialCaptureReturnPath = useSecureNowPartialCaptureReturnPath();
  const rankedPathsEmptyState = useMemo((): typeof REMEDIATION_FACTORY_RANKED_PATHS_EMPTY => {
    const base =
      productLine !== "security" || collectionInputPending || collectionInput === null
        ? REMEDIATION_FACTORY_RANKED_PATHS_EMPTY
        : resolveRemediationFactoryRankedPathsEmptyState(
            isSecureNowCollectionSetupComplete(collectionInput),
          );

    return remediationFactoryRankedPathsEmptyForProductLine(productLine, base);
  }, [collectionInput, collectionInputPending, productLine]);
  const priorityQueueEmptyState = useMemo((): typeof REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY => {
    const base =
      productLine !== "security" || collectionInputPending || collectionInput === null
        ? REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY
        : resolveRemediationFactoryPriorityQueueEmptyState(
            isSecureNowCollectionSetupComplete(collectionInput),
          );

    return remediationFactoryPriorityQueueEmptyForProductLine(productLine, base);
  }, [collectionInput, collectionInputPending, productLine]);
  const simulatorSelectEmptyState = useMemo((): typeof REMEDIATION_FACTORY_SIMULATOR_SELECT_PROMPT => {
    if (productLine !== "security" || collectionInputPending || collectionInput === null) {
      return REMEDIATION_FACTORY_SIMULATOR_SELECT_PROMPT;
    }

    return resolveRemediationFactorySimulatorSelectPrompt(
      isSecureNowCollectionSetupComplete(collectionInput),
    );
  }, [collectionInput, collectionInputPending, productLine]);
  const architectSnapshotsEmptyState = useMemo((): typeof REMEDIATION_FACTORY_ARCHITECT_SNAPSHOTS_EMPTY => {
    if (productLine !== "security" || collectionInputPending || collectionInput === null) {
      return REMEDIATION_FACTORY_ARCHITECT_SNAPSHOTS_EMPTY;
    }

    return resolveRemediationFactoryArchitectSnapshotsEmptyState(
      isSecureNowCollectionSetupComplete(collectionInput),
    );
  }, [collectionInput, collectionInputPending, productLine]);
  const pathInspectSelectEmptyState = useMemo((): typeof REMEDIATION_FACTORY_PATH_INSPECT_SELECT_PROMPT => {
    if (productLine !== "security" || collectionInputPending || collectionInput === null) {
      return REMEDIATION_FACTORY_PATH_INSPECT_SELECT_PROMPT;
    }

    return resolveRemediationFactoryPathInspectSelectPrompt(
      isSecureNowCollectionSetupComplete(collectionInput),
    );
  }, [collectionInput, collectionInputPending, productLine]);
  const nowMs = useOperatorRelativeFreshnessNowMs();
  const rankedQuery = useRemediationRankedFindingsQuery();
  const rankedPathsPageSize = REMEDIATION_FACTORY_RANKED_PATHS_DEFAULT_PAGE_SIZE;
  const rankedPathsQuery = useSecurityEvidenceRankedPathsQuery(rankedPage, rankedPathsPageSize);
  const workbenchSnapshotId = urlState.toSnapshotId ?? urlState.fromSnapshotId;
  const reportSnapshotId = useMemo(
    () =>
      resolveAttackPathReportSnapshotId(
        urlState.toSnapshotId,
        urlState.fromSnapshotId,
        rankedPathsQuery.data?.items ?? [],
        rankedPathsQuery.isLoading,
      ),
    [
      urlState.toSnapshotId,
      urlState.fromSnapshotId,
      rankedPathsQuery.data?.items,
      rankedPathsQuery.isLoading,
    ],
  );
  const showAttackPathReportRankedSnapshotHint = useMemo(
    () =>
      shouldShowAttackPathReportRankedSnapshotHint(
        urlState.toSnapshotId,
        urlState.fromSnapshotId,
        rankedPathsQuery.data?.items ?? [],
      ),
    [urlState.toSnapshotId, urlState.fromSnapshotId, rankedPathsQuery.data?.items],
  );
  const attackPathReportQuery = useSecurityEvidencePathReportQuery(reportSnapshotId);
  const metricsQuery = useRemediationFactoryMetricsQuery();
  const remediationFactoryHardFailure =
    metricsQuery.isError && rankedQuery.isError && rankedPathsQuery.isError;
  const remediationFactoryHardFailureSurfaceId =
    productLine === "security"
      ? "compliance-remediation-factory-hard-failure"
      : "governance-remediation-factory-hard-failure";
  const remediationFactoryPriorityQueueFailureSurfaceId =
    productLine === "security"
      ? "compliance-remediation-factory-priority-queue-read-failed"
      : "governance-remediation-factory-priority-queue-read-failed";
  const remediationFactoryExecutiveMetricsFailureSurfaceId =
    productLine === "security"
      ? "compliance-remediation-factory-executive-metrics-read-failed"
      : "governance-remediation-factory-executive-metrics-read-failed";
  const remediationFactoryRankedPathsFailureSurfaceId =
    productLine === "security"
      ? "compliance-remediation-factory-ranked-paths-read-failed"
      : "governance-remediation-factory-ranked-paths-read-failed";
  const [outcomeQueryState, setOutcomeQueryState] = useState<SecureNowArchitectOutcomeQueryState | null>(null);
  const [simulatorExplanation, setSimulatorExplanation] = useState<RemediationPrioritizationExplanation | null>(null);
  const [simulatorGeneratedAt, setSimulatorGeneratedAt] = useState<Date | null>(null);
  const [simulatorError, setSimulatorError] = useState<string | null>(null);
  const [simulatorFindingId, setSimulatorFindingId] = useState<string | null>(null);
  const [pathViewFiltersExpanded, setPathViewFiltersExpanded] = useState(false);
  const [remediationUpperChromeExpanded, setRemediationUpperChromeExpanded] = useState(false);
  const pathInspectPanelRef = useRef<HTMLElement | null>(null);
  const ranked = rankedQuery.data ?? [];
  const rankedPaths = rankedPathsQuery.data?.items ?? [];
  const selectedFindingIdRef = useRef(selectedFindingId);
  const selectedPathIdRef = useRef(selectedPathId);
  const rankedRef = useRef(ranked);
  const rankedPathsRef = useRef(rankedPaths);
  selectedFindingIdRef.current = selectedFindingId;
  selectedPathIdRef.current = selectedPathId;
  rankedRef.current = ranked;
  rankedPathsRef.current = rankedPaths;
  const pathView = normalizeRemediationFactoryPathViewQuery(searchParams.get("pathView"));
  const priorityView = normalizeRemediationFactoryPriorityViewQuery(searchParams.get("priorityView"));
  const priorityViewCounts = useMemo(
    () => computeRemediationFactoryPriorityViewCounts(ranked),
    [ranked],
  );
  const visiblePriorityFindings = useMemo(() => {
    if (!isRemediationFactoryPriorityViewFiltered(priorityView)) {
      return ranked;
    }

    return ranked.filter((row) => remediationFactoryPriorityFindingMatchesView(priorityView, row));
  }, [priorityView, ranked]);
  const pathInspectFocusMode =
    productLine === "security" && selectedPathId !== null && selectedPathId.trim().length > 0;
  const pathViewCounts = useMemo(
    () => computeRemediationFactoryRankedPathViewCounts(rankedPaths),
    [rankedPaths],
  );

  useEffect(() => {
    if (selectedPathId === null) {
      setPathViewFiltersExpanded(false);
    }
  }, [selectedPathId]);

  const visibleRankedPaths = useMemo(() => {
    if (isRemediationFactoryRankedPathViewFiltered(pathView)) {
      return rankedPaths.filter((row) => remediationFactoryRankedPathMatchesView(pathView, row));
    }

    return rankedPaths;
  }, [pathView, rankedPaths]);
  const rankedPageForTopCuts = useMemo(() => {
    const page = rankedPathsQuery.data;

    if (page == null) {
      return null;
    }

    return {
      items: isRemediationFactoryRankedPathViewFiltered(pathView) ? visibleRankedPaths : page.items,
      topCutPoints: page.topCutPoints,
    };
  }, [pathView, rankedPathsQuery.data, visibleRankedPaths]);

  const rankedPathsPaginationLine = useMemo(() => {
    const totalCount = rankedPathsQuery.data?.totalCount ?? rankedPaths.length;

    if (totalCount === 0) {
      return null;
    }

    // The path view hides rows on this page. Count the rows still listed.
    return formatRemediationFactoryRankedPathsPaginationLine(rankedPage, visibleRankedPaths.length, totalCount);
  }, [rankedPage, rankedPathsQuery.data?.totalCount, visibleRankedPaths.length]);

  const rankedPathsComputedLine = useMemo(() => {
    if (visibleRankedPaths.length === 0) {
      return null;
    }

    // The path view hides rows. The time line is for the rows still listed.
    const computedTimes = visibleRankedPaths
      .map((row) => row.computedUtc.trim())
      .filter((computedUtc) => computedUtc.length > 0 && !Number.isNaN(Date.parse(computedUtc)));

    if (computedTimes.length !== visibleRankedPaths.length) {
      return null;
    }

    return computedTimes.every((computedUtc) => computedUtc === computedTimes[0])
      ? `Computed ${formatIsoUtcForDisplay(computedTimes[0]!)}.`
      : "Computed times differ across this page.";
  }, [visibleRankedPaths]);

  const setPathView = useCallback((value: string) => {
    const nextView = normalizeRemediationFactoryPathViewQuery(value);

    if (shouldSkipRemediationFactoryPathViewNavigation(nextView, pathView, searchParams.get("pathView"))) {
      return;
    }

    const params = new URLSearchParams(searchParams.toString());
    params.delete(REMEDIATION_FACTORY_RANKED_PAGE_PARAM);
    if (value === "all") {
      params.delete("pathView");
    } else {
      params.set("pathView", value);
    }
    const query = params.toString();
    router.replace(query.length > 0 ? `?${query}` : window.location.pathname, { scroll: false });
  }, [pathView, router, searchParams]);

  const setPriorityView = useCallback((value: RemediationFactoryPriorityView) => {
    const params = new URLSearchParams(searchParams.toString());

    if (value === "all") {
      params.delete("priorityView");
    } else {
      params.set("priorityView", value);
    }

    const query = params.toString();
    router.replace(query.length > 0 ? `?${query}` : window.location.pathname, { scroll: false });
  }, [router, searchParams]);

  const selectPath = useCallback(
    (nextPathId: string) => {
      const row = rankedPathsRef.current.find((entry) => remediationFactoryRankedPathMatchesSelectedPathId(entry.pathId, nextPathId));

      if (row === undefined) {
        selectPathFromUrlState(nextPathId);
        return;
      }

      selectPathFromUrlState(nextPathId, resolveRemediationFactoryPathViewForRankedPath(row));
    },
    [selectPathFromUrlState],
  );

  const refreshing =
    rankedQuery.isFetching
    || metricsQuery.isFetching
    || rankedPathsQuery.isFetching
    || outcomeQueryState?.snapshotsFetching === true
    || outcomeQueryState?.outcomeFetching === true;

  const lastRefreshedAt = useMemo(
    () =>
      resolveRemediationFactoryLastRefreshedAt({
        metricsUpdatedAt: metricsQuery.dataUpdatedAt,
        rankedUpdatedAt: rankedQuery.dataUpdatedAt,
        rankedPathsUpdatedAt: rankedPathsQuery.dataUpdatedAt,
        outcomeUpdatedAt: outcomeQueryState?.outcomeUpdatedAt,
        snapshotsUpdatedAt: outcomeQueryState?.snapshotsUpdatedAt,
      }),
    [
      metricsQuery.dataUpdatedAt,
      outcomeQueryState?.outcomeUpdatedAt,
      outcomeQueryState?.snapshotsUpdatedAt,
      rankedPathsQuery.dataUpdatedAt,
      rankedQuery.dataUpdatedAt,
    ],
  );

  const freshnessLabel = remediationFactoryFreshnessLabel({
    lastRefreshedAt,
    refreshing,
  });

  const staleCue = remediationFactoryDataStaleCue(lastRefreshedAt, nowMs);

  const refreshAll = useCallback(() => {
    void rankedQuery.refetch();
    void metricsQuery.refetch();
    void rankedPathsQuery.refetch();
    outcomeQueryState?.refetchAll();
  }, [metricsQuery, outcomeQueryState, rankedPathsQuery, rankedQuery]);

  const selectedFinding = ranked.find((row) => remediationFactoryRankedFindingMatchesSelectedFindingId(row.findingId, selectedFindingId)) ?? null;
  const selectedPath = rankedPaths.find((row) => remediationFactoryRankedPathMatchesSelectedPathId(row.pathId, selectedPathId)) ?? null;

  const selectionLabel = useMemo(() => {
    if (selectedFinding != null) {
      const rowIndex = ranked.indexOf(selectedFinding);
      // The queue row shows a stored rank when the payload includes one.
      const queueRank = resolveRemediationPriorityQueueRankOrder(selectedFinding.rankOrder, rowIndex + 1);

      const controlId = selectedFinding.controlId?.trim() ?? "";

      // The queue cell already says when the control id is missing. A dash reads as a missing finding.
      if (controlId.length === 0) {
        return `${REMEDIATION_CONTROL_ID_NOT_STORED} · rank ${queueRank}`;
      }

      return `Finding ${controlId} · rank ${queueRank}`;
    }

    if (selectedPath != null) {
      const rankLabel = formatSecurityEvidencePathRankOrderDisplay(selectedPath.rankOrder);
      // A missing rank must stay the omission sentence. Do not print the word null.
      const rankText = rankLabel === "Rank was not stored." ? rankLabel : `rank ${rankLabel}`;

      return `Path ${formatSecurityEvidencePathKindLabel(selectedPath.pathKind)} · ${rankText}`;
    }

    return null;
  }, [ranked, selectedFinding, selectedPath]);

  useEffect(() => {
    if (!rankedQuery.isSuccess || selectedFindingId === null) {
      return;
    }

    const stillPresent = ranked.some((row) => remediationFactoryRankedFindingMatchesSelectedFindingId(row.findingId, selectedFindingId));

    if (!stillPresent) {
      syncSelection({ findingId: null });
    }
  }, [ranked, rankedQuery.isSuccess, selectedFindingId, syncSelection]);

  useEffect(() => {
    if (!rankedPathsQuery.isSuccess || selectedPathId === null) {
      return;
    }

    const stillPresent = rankedPaths.some((row) => remediationFactoryRankedPathMatchesSelectedPathId(row.pathId, selectedPathId));

    if (!stillPresent) {
      syncSelection({ pathId: null });
    }
  }, [rankedPaths, rankedPathsQuery.isSuccess, selectedPathId, syncSelection]);

  useEffect(() => {
    if (!rankedPathsQuery.isSuccess || selectedPathId === null) {
      return;
    }

    const stillVisible = visibleRankedPaths.some((row) => remediationFactoryRankedPathMatchesSelectedPathId(row.pathId, selectedPathId));

    if (!stillVisible) {
      syncSelection({ pathId: null });
    }
  }, [rankedPathsQuery.isSuccess, selectedPathId, syncSelection, visibleRankedPaths]);

  useEffect(() => {
    setSimulatorError(null);
    setSimulatorExplanation(null);
    setSimulatorGeneratedAt(null);
    setSimulatorFindingId(null);
  }, [selectedFindingId]);

  const runSimulator = useCallback(async (findingId: string) => {
    setSimulatorError(null);
    setSimulatorFindingId(findingId);

    try {
      const explanation = await fetchRemediationScoreExplanation(findingId);
      setSimulatorExplanation(explanation);
      setSimulatorGeneratedAt(new Date());
    } catch {
      setSimulatorError("Could not load score explanation.");
      setSimulatorExplanation(null);
      setSimulatorGeneratedAt(null);
      setSimulatorFindingId(null);
    }
  }, []);

  const getNavigationAnchorRowId = useCallback(
    () => selectedFindingIdRef.current ?? selectedPathIdRef.current,
    [],
  );

  const onSelectRowId = useCallback(
    (rowId: string) => {
      if (rankedRef.current.some((row) => remediationFactoryRankedFindingMatchesSelectedFindingId(row.findingId, rowId))) {
        selectFinding(rowId);

        return;
      }

      if (rankedPathsRef.current.some((row) => remediationFactoryRankedPathMatchesSelectedPathId(row.pathId, rowId))) {
        selectPath(rowId);
      }
    },
    [selectFinding, selectPath],
  );

  const onFocusInspect = useCallback(() => {
    focusGovernanceFindingsQueuePathInspectPanel(pathInspectPanelRef.current);
  }, []);

  const onFocusEvidence = useCallback(() => {
    focusRemediationFactoryEvidence(getNavigationAnchorRowId(), pathInspectPanelRef.current);
  }, [getNavigationAnchorRowId]);

  const onReturnToQueue = useCallback(() => {
    focusRemediationFactoryQueueRow(getNavigationAnchorRowId());
  }, [getNavigationAnchorRowId]);

  const onSelectPathAndFocusInspect = useCallback(
    (pathId: string) => {
      selectPath(pathId);
      // Keep keyboard navigation deterministic: the inspect panel already exists,
      // so focus it synchronously instead of waiting for an animation frame.
      // The frame is only needed for the smooth scroll after React updates.
      pathInspectPanelRef.current?.focus();
      window.requestAnimationFrame(() => {
        pathInspectPanelRef.current?.scrollIntoView({ block: "start", behavior: "smooth" });
      });
    },
    [selectPath],
  );

  useEffect(() => {
    if (productLine !== "security" || selectedPathId === null) {
      return;
    }

    window.requestAnimationFrame(() => {
      focusGovernanceFindingsQueuePathInspectPanel(pathInspectPanelRef.current);
    });
  }, [productLine, selectedPathId]);

  useEffect(() => {
    if (!pathInspectFocusMode) {
      setRemediationUpperChromeExpanded(false);
      return;
    }

    setRemediationUpperChromeExpanded(false);
    setPathViewFiltersExpanded(false);
  }, [pathInspectFocusMode, selectedPathId]);

  const onExplainScore = useCallback(() => {
    const findingId = selectedFindingIdRef.current;

    if (findingId == null) {
      return;
    }

    void runSimulator(findingId);
  }, [runSimulator]);

  useRemediationFactoryShortcuts({
    getNavigationAnchorRowId,
    onSelectRowId,
    onFocusInspect,
    onFocusEvidence,
    onReturnToQueue,
    onExplainScore,
    explainEnabled: selectedFindingId != null,
  });

  return (
    <div className="space-y-4 p-4" data-testid="remediation-factory-page">
      <a
        href={`#${REMEDIATION_FACTORY_PRIMARY_CONTENT_ID}`}
        className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}
      >
        {REMEDIATION_FACTORY_SKIP_LINK_LABEL}
      </a>

      <OperatorPageHeader
        navHref={navHref}
        title={pageTitle}
        titleTestId="remediation-factory-page-title"
        subtitle={REMEDIATION_FACTORY_PAGE_SUBTITLE}
        subtitleTestId="remediation-factory-page-lead"
        actions={
          <div className="flex flex-wrap items-center gap-2">
            <PageContextualHelpButton triggerText={PAGE_HELP_SHORT_TRIGGER_TEXT} />
            <RefreshButton
              busy={refreshing}
              label="Refresh"
              data-testid="remediation-factory-refresh-button"
              onClick={refreshAll}
            />
          </div>
        }
        metadata={
          <div className="flex flex-wrap items-center gap-3">
            <OperatorPageFreshnessMetadata
              testId="remediation-factory-last-refreshed"
              lastRefreshedAt={lastRefreshedAt}
            >
              {freshnessLabel}
            </OperatorPageFreshnessMetadata>
            {staleCue !== null ? (
              <>
                <span data-testid="remediation-factory-stale-cue">
                  <StatusTag kind="needs-attention" label={staleCue} />
                </span>
                <span className={OPERATOR_TYPOGRAPHY.helper} data-testid="remediation-factory-stale-refresh-honesty">
                  Refresh rereads the SecureNow lists on this page. It does not change Azure.
                </span>
              </>
            ) : null}
          </div>
        }
      />

      <SecureNowRemediationFactoryCollectionSetupBanner />

      {remediationFactoryHardFailure ? (
        <div role="alert" className="space-y-2" data-testid="remediation-factory-hard-failure">
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
            Executive metrics, priority queue, and ranked paths could not be loaded together.
          </p>
          <p
            className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="remediation-factory-core-read-retry-rank-honesty"
          >
            {REMEDIATION_FACTORY_CORE_READ_RETRY_RANK_UNCHANGED_LINE}
          </p>
          <FatalPageReportProblemSupportRow
            surfaceId={remediationFactoryHardFailureSurfaceId}
            errorTitle={pageTitle}
            errorCode="remediation-factory-core-read-failed"
            correlationId={null}
            httpStatus={null}
          />
        </div>
      ) : null}

      {productLine === "security" ? (
        <>
          <SecureNowCuttingEdgeSubstrateAuto testId="remediation-factory-cutting-edge-substrate" />
          <SecureNowAgentReadinessSubstrateAuto testId="remediation-factory-agent-readiness-substrate" />
          <SecureNowAdoptionFrictionNextStepAuto testId="remediation-factory-adoption-friction-next-step" />
          <SecureNowReaderScopeWorkbenchStrip testId="remediation-factory-reader-scope-workbench" />
        </>
      ) : null}

      <SecureNowPilotWalkthroughBanner productLine={productLine} />

      {productLine === "security" && selectedPathId !== null && selectedPathId.trim().length > 0 ? (
        <SecureNowRemediationFactoryStepFocusBanner selectedPathId={selectedPathId} />
      ) : null}

      <main
        id={REMEDIATION_FACTORY_PRIMARY_CONTENT_ID}
        tabIndex={-1}
        className="scroll-mt-24 space-y-4"
        data-testid="remediation-factory-primary-content"
      >
      <RemediationFactoryContextStrip
        freshnessLabel={freshnessLabel}
        lastRefreshedAt={lastRefreshedAt}
        scopeLabel="Advisory remediation factory · current workspace scope"
        selectionLabel={selectionLabel}
        findingId={selectedFindingId}
        pathId={selectedPathId}
      />

      <PageShortcutsDisclosure
        testId="remediation-factory-page-shortcuts"
        entries={remediationFactoryPageShortcutsDisclosureEntries()}
      />

      {pathInspectFocusMode && !remediationUpperChromeExpanded ? (
        <div className="flex flex-wrap items-baseline gap-x-3 gap-y-1">
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-factory-upper-chrome-collapsed">
            Executive metrics, snapshot pair, attack-path report, and cut points are collapsed. Step focus is on the
            selected path below.
          </p>
          <Button
            type="button"
            size="sm"
            variant="outline"
            data-testid="remediation-factory-upper-chrome-expand"
            onClick={() => setRemediationUpperChromeExpanded(true)}
          >
            Show metrics and path report
          </Button>
        </div>
      ) : (
        <>
          {metricsQuery.isError ? (
            <>
              <OperatorErrorRecoveryContract
                presentation={remediationFactoryExecutiveMetricsErrorRecovery()}
                testId="remediation-executive-metrics-error-recovery"
              />
              <RefreshButton
                busy={metricsQuery.isFetching}
                label="Retry executive metrics"
                data-testid="remediation-executive-metrics-retry"
                onClick={() => void metricsQuery.refetch()}
              />
              {productLine === "security" && !remediationFactoryHardFailure ? (
                <>
                  <FatalPageReportProblemSupportRow
                    surfaceId={remediationFactoryExecutiveMetricsFailureSurfaceId}
                    errorTitle="Remediation factory executive metrics"
                    errorCode="remediation-factory-executive-metrics-load-failed"
                    correlationId={null}
                    httpStatus={null}
                  />
                  <RemediationFactoryExecutiveMetricsLoadFailurePartialHonesty />
                </>
              ) : null}
            </>
          ) : metricsQuery.data ? (
            <ExecutiveMetricsGrid metrics={metricsQuery.data} openFindingsHref={openFindingsHref} productLine={productLine} />
          ) : (
            <p className={OPERATOR_TYPOGRAPHY.helper}>{REMEDIATION_FACTORY_EXECUTIVE_METRICS_LOADING}</p>
          )}

          <SecureNowArchitectOutcomeMetricsPanel
            fromSnapshotId={urlState.fromSnapshotId}
            toSnapshotId={urlState.toSnapshotId}
            hasUrlSnapshotPair={urlState.hasSnapshotPair}
            onSnapshotPairChange={urlState.setSnapshotPair}
            onQueryStateChange={setOutcomeQueryState}
            snapshotsEmptyPreset={architectSnapshotsEmptyState}
          />

          {productLine === "security" ? (
            <SecureNowAdminSecondCapturePathDeltaStrip testIdPrefix="remediation-factory-attack-path" />
          ) : null}
          <RemediationFactoryAttackPathReportSection
            snapshotId={reportSnapshotId}
            reportQuery={attackPathReportQuery}
            selectedPathId={selectedPathId}
            onSelectPath={onSelectPathAndFocusInspect}
            awaitingRankedSnapshot={
              urlState.toSnapshotId === null
              && urlState.fromSnapshotId === null
              && rankedPathsQuery.isLoading
            }
            showRankedSnapshotHint={showAttackPathReportRankedSnapshotHint}
            partialCapture={productLine === "security" && latestCapturePartial}
            partialCaptureSnapshotId={partialCaptureSnapshotId}
          />

          <RemediationFactoryTopCutPointsSection
            cutPoints={remediationFactoryCutsForRankedPage(rankedPageForTopCuts, {
              omitSnapshotTopCutPointsFallback: isRemediationFactoryRankedPathViewFiltered(pathView),
            })}
            isLoading={rankedPathsQuery.isLoading}
            isError={rankedPathsQuery.isError}
            isFetching={rankedPathsQuery.isFetching}
            isSuccess={rankedPathsQuery.isSuccess}
            refetch={() => rankedPathsQuery.refetch()}
            selectedPathId={selectedPathId}
            onSelectPath={onSelectPathAndFocusInspect}
            productLine={productLine}
          />
          {pathInspectFocusMode ? (
            <Button
              type="button"
              size="sm"
              variant="outline"
              data-testid="remediation-factory-upper-chrome-collapse"
              onClick={() => setRemediationUpperChromeExpanded(false)}
            >
              Collapse metrics and path report
            </Button>
          ) : null}
        </>
      )}

      <section className="space-y-3" aria-label="Operator priority table">
        {productLine === "security" && latestCapturePartial ? (
          <SecureNowPartialCaptureRecoveryParagraph
            testId="remediation-partial-capture-priority-queue"
            partialCaptureSnapshotId={partialCaptureSnapshotId}
            returnPath={partialCaptureReturnPath}
            middleLine={SECURENOW_PARTIAL_CAPTURE_RANKED_PATHS_LINE}
            cloudConnectionsTestId="remediation-priority-queue-partial-capture-cloud-connections"
            extractUploadTestId="remediation-priority-queue-partial-capture-extract-upload"
          />
        ) : null}
        {productLine === "security" && selectedPathId !== null && selectedPathId.trim().length > 0 ? (
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-factory-priority-queue-collapsed">
            {remediationFactoryPriorityQueueFocusLine(ranked.length)}
          </p>
        ) : (
          <>
            <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>Priority queue</h2>
            <Link
              href={`${remediationInstancesPathForProductLine(productLine)}#${REMEDIATION_WAVES_SECTION_ID}`}
              className={OPERATOR_LINK.inline}
              data-testid="remediation-factory-open-waves"
            >
              {REMEDIATION_FACTORY_OPEN_WAVES_LABEL}
            </Link>
            <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="remediation-factory-findings-audience-line">
              {REMEDIATION_FACTORY_FINDINGS_AUDIENCE_LINE}
            </p>
            {productLine === "security" && latestCapturePartial ? (
              <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="remediation-factory-priority-queue-partial-rank">
                {REMEDIATION_FACTORY_PRIORITY_QUEUE_PARTIAL_RANK_LINE}
              </p>
            ) : null}
          </>
        )}
        {productLine === "security" && selectedPathId !== null && selectedPathId.trim().length > 0 ? null : rankedQuery.isError ? (
          <>
            <OperatorErrorRecoveryContract
              presentation={remediationFactoryPriorityQueueErrorRecovery()}
              testId="remediation-priority-queue-error-recovery"
            />
            <RefreshButton
              busy={rankedQuery.isFetching}
              label="Retry priority queue"
              data-testid="remediation-priority-queue-retry"
              onClick={() => void rankedQuery.refetch()}
            />
            {productLine === "security" ? (
              <>
                <FatalPageReportProblemSupportRow
                  surfaceId={remediationFactoryPriorityQueueFailureSurfaceId}
                  errorTitle="Remediation factory priority queue"
                  errorCode="remediation-factory-priority-queue-load-failed"
                  correlationId={null}
                  httpStatus={null}
                />
                <RemediationFactoryPriorityQueueLoadFailurePartialHonesty />
              </>
            ) : null}
          </>
        ) : ranked.length === 0 ? (
          <>
            <EnterpriseCompactEmptyState {...priorityQueueEmptyState} />
            {productLine === "security" ? <RemediationFactoryPriorityQueueEmptyPartialHonesty /> : null}
          </>
        ) : (
          <>
            {productLine === "security" ? (
              <div className="flex flex-wrap items-center gap-2" aria-label="Priority queue views">
                {PRIORITY_VIEWS.map((view) => (
                  <Button
                    key={view.value}
                    type="button"
                    size="sm"
                    variant={priorityView === view.value ? "default" : "outline"}
                    aria-pressed={priorityView === view.value}
                    data-testid={`remediation-priority-view-${view.value}`}
                    onClick={() => setPriorityView(view.value)}
                  >
                    {rankedQuery.isSuccess
                      ? `${view.label} · ${priorityViewCounts[view.value]}`
                      : view.label}
                  </Button>
                ))}
              </div>
            ) : null}
            {productLine === "security" && isRemediationFactoryPriorityViewFiltered(priorityView) ? (
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-priority-view-active-line">
                Queue view: {remediationFactoryPriorityViewLabel(priorityView)}.
              </p>
            ) : null}
            <RemediationFactoryPriorityTable
              rows={visiblePriorityFindings}
              selectedFindingId={selectedFindingId}
              onSelect={selectFinding}
              scopeLabel="Priority queue"
              totalCount={ranked.length}
              workbenchSnapshotId={workbenchSnapshotId}
              productLine={productLine}
            />
          </>
        )}
      </section>

      <section className="space-y-3" aria-label={SECURENOW_PATH_RANKED_PATHS_TITLE}>
        {productLine === "security" && latestCapturePartial ? (
          <SecureNowPartialCaptureRecoveryParagraph
            testId="remediation-partial-capture-ranked-paths"
            partialCaptureSnapshotId={partialCaptureSnapshotId}
            returnPath={partialCaptureReturnPath}
            middleLine={SECURENOW_PARTIAL_CAPTURE_RANKED_PATHS_LINE}
            cloudConnectionsTestId="remediation-partial-capture-cloud-connections"
            extractUploadTestId="remediation-partial-capture-extract-upload"
          />
        ) : null}
        {productLine === "security" ? (
          <SecureNowAdminSecondCapturePathDeltaStrip testIdPrefix="remediation-factory-ranked-paths" />
        ) : null}
        <header className="space-y-1">
          <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>{SECURENOW_PATH_RANKED_PATHS_TITLE}</h2>
                    {productLine === "security" ? (
            <>
              <SecureNowCuttingEdgeSubstrateAuto testId="remediation-ranked-paths-cutting-edge-substrate" />
              <SecureNowAgentReadinessSubstrateAuto testId="remediation-ranked-paths-agent-readiness-substrate" />
            </>
          ) : null}
          {productLine === "security" && selectedPathId !== null && selectedPathId.trim().length > 0 && !pathViewFiltersExpanded ? null : (
            <>
              <p className={OPERATOR_TYPOGRAPHY.helper}>{SECURENOW_PATH_RANKED_PATHS_LEAD}</p>
              <RemediationFactoryRankedPathsShortcutHints />
            </>
          )}
        </header>
        {productLine === "security" && selectedPathId !== null && selectedPathId.trim().length > 0 && !pathViewFiltersExpanded ? null : (
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-ranked-path-filters-scope">
            These filters narrow the path list only. Counts are for paths on this page.
          </p>
        )}
        {selectedPathId === null || pathViewFiltersExpanded ? (
          <div className="flex flex-wrap items-center gap-2" aria-label="Ranked path views">
            {PATH_VIEWS.filter((view) =>
              !REMEDIATION_FACTORY_SECURITY_ONLY_VIEWS.has(view.value) || productLine === "security").map((view) => (
              <Button
                key={view.value}
                type="button"
                size="sm"
                variant={pathView === view.value ? "default" : "outline"}
                aria-pressed={pathView === view.value}
                data-testid={`remediation-path-view-${view.value}`}
                onClick={() => setPathView(view.value)}
              >
                {rankedPathsQuery.isSuccess
                  ? `${view.label} · ${remediationFactoryRankedPathViewFilteredCount(view.value, pathViewCounts)}`
                  : view.label}
              </Button>
            ))}
          </div>
        ) : (
          <div className="flex flex-wrap items-baseline gap-x-3 gap-y-1">
            <p
              className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="remediation-ranked-path-view-selected-only"
            >
              {remediationFactorySelectedPathViewLine(remediationFactoryPathViewLabel(pathView as RemediationFactoryPathView), visibleRankedPaths.some((row) => remediationFactoryRankedPathMatchesSelectedPathId(row.pathId, selectedPathId)))}
            </p>
            <Button
              type="button"
              size="sm"
              variant="outline"
              data-testid="remediation-ranked-path-view-change"
              onClick={() => setPathViewFiltersExpanded(true)}
            >
              Change path view
            </Button>
          </div>
        )}
        {rankedPathsQuery.isLoading ? (
          <p className={OPERATOR_TYPOGRAPHY.helper}>{REMEDIATION_FACTORY_RANKED_PATHS_LOADING}</p>
        ) : rankedPathsQuery.isError ? (
          <>
            <OperatorErrorRecoveryContract
              presentation={remediationFactoryRankedPathsErrorRecovery()}
              testId="remediation-ranked-paths-error-recovery"
            />
            <RefreshButton
              busy={rankedPathsQuery.isFetching}
              label="Retry ranked paths"
              data-testid="remediation-ranked-paths-retry"
              onClick={() => void rankedPathsQuery.refetch()}
            />
            {productLine === "security" && !remediationFactoryHardFailure ? (
              <>
                <FatalPageReportProblemSupportRow
                  surfaceId={remediationFactoryRankedPathsFailureSurfaceId}
                  errorTitle="Remediation factory ranked paths"
                  errorCode="remediation-factory-ranked-paths-load-failed"
                  correlationId={null}
                  httpStatus={null}
                />
                <RemediationFactoryRankedPathsLoadFailurePartialHonesty />
              </>
            ) : null}
          </>
        ) : productLine === "security" && selectedPathId !== null && selectedPathId.trim().length > 0 && !pathViewFiltersExpanded ? null : (
          <>
            {rankedPathsComputedLine !== null ? (
              <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="remediation-ranked-paths-computed">
                {rankedPathsComputedLine}
              </p>
            ) : null}
            {rankedPathsPaginationLine !== null ? (
              <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="remediation-ranked-paths-pagination">
                {rankedPathsPaginationLine}
              </p>
            ) : null}
            {visibleRankedPaths.length === 0 ? (
              <EnterpriseCompactEmptyState
                {...rankedPathsEmptyState}
                footer={
                  <div className="space-y-2">
                    {rankedPaths.length > 0 ? (
                      <>
                        <p
                          className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
                          data-testid="remediation-factory-ranked-paths-view-filter-empty-not-failure"
                        >
                          {REMEDIATION_FACTORY_RANKED_PATHS_VIEW_FILTER_NOT_LOAD_FAILURE_LINE}
                        </p>
                        <RemediationFactoryRankedPathsViewFilterEmptyPartialHonesty />
                      </>
                    ) : (
                      <>
                        <p
                          className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
                          data-testid="remediation-factory-ranked-paths-empty-not-failure"
                        >
                          {REMEDIATION_FACTORY_RANKED_PATHS_EMPTY_NOT_LOAD_FAILURE_LINE}
                        </p>
                        <RemediationFactoryRankedPathsEmptyAcceleratorHandoff />
                        <RemediationFactoryRankedPathsEmptyPartialHonesty />
                      </>
                    )}
                  </div>
                }
              />
            ) : (
              <RemediationFactoryRankedPathsTable
                rows={visibleRankedPaths}
                selectedPathId={selectedPathId}
                onSelect={selectPath}
                scopeLabel={SECURENOW_PATH_RANKED_PATHS_TITLE}
                totalCount={rankedPathsQuery.data?.totalCount ?? rankedPaths.length}
                page={rankedPage}
                pageSize={rankedPathsPageSize}
                pageControlsBusy={rankedPathsQuery.isFetching}
                onPageChange={setRankedPage}
                showWatchedPathPin={productLine === "security"}
              />
            )}
          </>
        )}
      </section>

      {productLine === "security" && selectedPathId !== null && selectedPathId.trim().length > 0 ? (
        <RemediationFactoryRankedPathAskHandoff
          testId="remediation-factory-ranked-path-ask-handoff"
          snapshotId={workbenchSnapshotId ?? reportSnapshotId}
          securityEvidencePathId={selectedPathId}
          disabled={latestCapturePartial}
        />
      ) : null}

      <SecurityEvidencePathInspectPanel
        id={REMEDIATION_FACTORY_PATH_INSPECT_PANEL_ID}
        findingId={selectedFindingId}
        pathIdOverride={selectedPathId}
        panelRef={pathInspectPanelRef}
        selectedFinding={selectedFinding}
        selectedPath={selectedPath}
        selectPromptPreset={pathInspectSelectEmptyState}
        linkedRunId={linkedRunIdFromUrl.length > 0 ? linkedRunIdFromUrl : undefined}
      />

      <section
        id="remediation-priority-simulator"
        className="space-y-3 rounded border border-dashed border-border p-4"
        aria-label="Priority score simulator"
        data-testid="remediation-priority-simulator"
      >
        <div className="flex flex-wrap items-center gap-2">
          <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>Priority score simulator</h2>
          <StatusTag kind="neutral" label="Simulator — not a live scanner feed" />
        </div>
        {selectedFindingId == null ? (
          <EnterpriseCompactEmptyState {...simulatorSelectEmptyState} />
        ) : (
          <>
            <p className={OPERATOR_TYPOGRAPHY.helper}>
              Explain deterministic score breakdown for finding{" "}
              <span className="font-mono">{selectedFindingId}</span>.
            </p>
            <Button
              type="button"
              variant="primary"
              size="sm"
              disabled={selectedFindingId == null}
              onClick={() => selectedFindingId && runSimulator(selectedFindingId)}
            >
              Explain selected score <ShortcutHint shortcut="alt+e" />
            </Button>
          </>
        )}
        {simulatorError ? (
          <div className="space-y-2" data-testid="remediation-simulator-load-failure">
            <StatusTag kind="needs-attention" label={simulatorError} />
            {productLine === "security" ? (
              <>
                <FatalPageReportProblemSupportRow
                  surfaceId="compliance-remediation-factory-simulator-explain-failed"
                  errorTitle="Remediation factory score simulator"
                  errorCode="remediation-factory-simulator-explain-failed"
                  correlationId={null}
                  httpStatus={null}
                />
                <RemediationFactorySimulatorLoadFailurePartialHonesty />
              </>
            ) : null}
          </div>
        ) : null}
        {simulatorExplanation != null
          && simulatorGeneratedAt != null
          && simulatorFindingId !== null
          && simulatorFindingId !== selectedFindingId ? (
          <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="remediation-simulator-stale-honesty">
            Score breakdown below is for a different finding. Select the same row again or run Explain to refresh.
          </p>
        ) : null}
        {simulatorExplanation != null
          && simulatorGeneratedAt != null
          && simulatorFindingId === selectedFindingId ? (
          <RemediationSimulatorOutput explanation={simulatorExplanation} generatedAt={simulatorGeneratedAt} />
        ) : null}
      </section>
        {pathname === SECURENOW_REMEDIATION_FACTORY_PATH || pathname.startsWith("/security/remediation") ? (
          <p className={OPERATOR_TYPOGRAPHY.body} data-testid="infrastructure-remediation-factory-wayfinding">
            <Link className={OPERATOR_LINK.inline} href={SECURENOW_REMEDIATION_FACTORY_PATH}>
              Remediation factory
            </Link>
            {" · "}
            <Link className={OPERATOR_LINK.inline} href="/">
              Home
            </Link>
          </p>
        ) : null}
      </main>
    </div>
  );
}
