"use client";

import { useMemo } from "react";

import { AlertsFindingsVocabularyRail } from "@/components/AlertsFindingsVocabularyRail";
import { DecisionRegisterFindingsVocabularyRail } from "@/components/DecisionRegisterFindingsVocabularyRail";
import { FindingsQueueSearchEvidenceVocabularyRail } from "@/components/findings/FindingsQueueSearchEvidenceVocabularyRail";
import { GovernanceApprovalStatusBanner } from "@/components/governance/GovernanceApprovalStatusBanner";
import { GovernanceFindingsAssignedToMeBreadcrumb } from "@/components/governance/findings/GovernanceFindingsAssignedToMeBreadcrumb";
import { GovernanceFindingsQueueBreadcrumb } from "@/components/governance/findings/GovernanceFindingsQueueBreadcrumb";
import { SecureNowFindingsQueueAssignedPacksLine } from "@/components/governance/findings/SecureNowFindingsQueueAssignedPacksLine";
import { SecureNowFindingsQueueOpenGateStrip } from "@/components/governance/findings/SecureNowFindingsQueueOpenGateStrip";
import { SecureNowFindingsWk21HonestyStrip } from "@/components/governance/findings/SecureNowFindingsWk21HonestyStrip";
import { SecureNowReaderScopeWorkbenchStrip } from "@/components/product-line/SecureNowReaderScopeWorkbenchStrip";
import { GovernanceJobRouterStrip } from "@/components/governance/GovernanceJobRouterStrip";
import { LayerHeader } from "@/components/LayerHeader";
import { OperatorPageHeader } from "@/components/operator/OperatorPageHeader";
import { PageCapabilityBoundaryStrip } from "@/components/PageCapabilityBoundaryStrip";
import { PageContextualHelpButton } from "@/components/usability/PageContextualHelpButton";
import { RiskExceptionsFindingsVocabularyRail } from "@/components/RiskExceptionsFindingsVocabularyRail";
import { FindingsKeyboardTriageCoach } from "@/components/usability/FindingsKeyboardTriageCoach";
import { ShortcutHint } from "@/components/ShortcutHint";
import { RefreshButton } from "@/components/ui/refresh-button";
import { OperatorPageFreshnessMetadata } from "@/components/operator/OperatorPageFreshnessMetadata";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import { operatorFreshnessMetadataWithClockLabel } from "@/lib/operator/operator-last-refreshed-label";
import { SelfDescribingMetricCount } from "@/components/usability/SelfDescribingMetricCount";
import {
  GOVERNANCE_FINDINGS_PRIMARY_CONTENT_ID,
  GOVERNANCE_FINDINGS_SKIP_LINK_LABEL,
} from "@/lib/governance-findings-page-copy";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import {
  GOVERNANCE_ASSIGNED_TO_ME_PRIMARY_CONTENT_ID,
  GOVERNANCE_ASSIGNED_TO_ME_SKIP_LINK_LABEL,
} from "@/lib/governance/governance-assigned-to-me-page-copy";
import type { GovernanceApprovalProvenance } from "@/lib/governance/governance-approval-provenance";
import type { GovernanceJobId } from "@/lib/governance/governance-job-router";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";
import { governanceRegisterMetricPresentation } from "@/lib/metric-count-presentation";
import { resolveGovernanceFindingsClaimDiscipline } from "@/app/(operator)/governance/findings/governance-findings-queue-presentation";
import { resolvePageCapabilityBoundary } from "@/lib/page-capability-boundary";
import { governanceFindingsAudienceLine } from "@/lib/governance/governance-findings-evidence-copy";
import { useOperateCapability } from "@/hooks/use-operate-capability";
import { GOVERNANCE_FINDINGS_QUEUE_PATH_INSPECT_PAGE_SHORTCUTS } from "@/lib/governance/governance-findings-queue-path-inspect-page-shortcuts";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import Link from "next/link";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { useSecureNowPartialCaptureReturnPath } from "@/hooks/use-securenow-partial-capture-return-path";
import { SecureNowPartialCaptureRecoveryParagraph } from "@/components/product-line/SecureNowPartialCaptureRecoveryLinks";
import { useLatestPartialCaptureSnapshotId } from "@/hooks/use-latest-partial-capture-snapshot-id";
import { useSecureNowNeedsSecondCapturePathDelta } from "@/hooks/use-securenow-needs-second-capture-path-delta";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SecureNowTimeToValueNextStepAuto } from "@/components/product-line/SecureNowTimeToValueNextStepAuto";
import { GOVERNANCE_FINDINGS_QUEUE_SECOND_CAPTURE_PATH_DELTA_LINE } from "@/lib/governance/governance-findings-queue-second-capture-path-delta-copy";
import {
  isPositiveFiniteCount,
  resolveSecureNowFindingsQueueOpenGate,
} from "@/lib/product-line/securenow-findings-queue-open-gate";
import { FINDINGS_PAGE_SHORTCUTS } from "@/lib/shortcut-registry";
import { GovernanceFindingsQueueScopedViewSummary } from "@/app/(operator)/governance/findings/_sections/GovernanceFindingsQueueScopedViewSummary";

export type GovernanceFindingsQueueHeaderProps = {
  readonly isAssignedToMe: boolean;
  readonly buyerPolishedShell: boolean;
  readonly showGovernanceApprovalBanner: boolean;
  readonly governanceApprovalProvenance: GovernanceApprovalProvenance | null;
  readonly pageTitle: string;
  readonly pageSubtitle: string;
  readonly navHref: string;
  readonly assignedToMeStatusBadge: React.ReactNode;
  readonly assignedToMeHeaderMetadata: React.ReactNode | undefined;
  readonly assignedToMeHeaderActions: React.ReactNode;
  readonly registerSummary: {
    readonly openRisks: number;
    readonly expiringExceptions: number;
    readonly pendingOwner: number;
    readonly overdueReview: number;
    readonly criticalFindings: number;
  };
  readonly scopedRunId: string | null;
  readonly loading: boolean;
  readonly currentJobId: GovernanceJobId;
  readonly workingMode?: boolean;
  readonly pathname?: string | null;
  readonly scopedArchitectureId?: string | null;
  readonly architectureDisplayName?: string | null;
  readonly scopedRunTitle?: string | null;
  readonly onRefresh?: () => void;
  readonly queueRefreshing?: boolean;
  readonly queueLastRefreshedAt?: Date | null;
  readonly showScopedViewCriticalSummary?: boolean;
};

export function GovernanceFindingsQueueHeader({
  isAssignedToMe,
  buyerPolishedShell,
  showGovernanceApprovalBanner,
  governanceApprovalProvenance,
  pageTitle,
  pageSubtitle,
  navHref,
  assignedToMeStatusBadge,
  assignedToMeHeaderMetadata,
  assignedToMeHeaderActions,
  registerSummary,
  scopedRunId,
  loading,
  currentJobId,
  workingMode = false,
  pathname = null,
  scopedArchitectureId = null,
  architectureDisplayName = null,
  scopedRunTitle = null,
  onRefresh,
  queueRefreshing = false,
  queueLastRefreshedAt = null,
  showScopedViewCriticalSummary = false,
}: GovernanceFindingsQueueHeaderProps) {
  const { productLine } = useProductLine();
  const operateEnabled = useOperateCapability();
  const skipLinkTargetId = isAssignedToMe
    ? GOVERNANCE_ASSIGNED_TO_ME_PRIMARY_CONTENT_ID
    : GOVERNANCE_FINDINGS_PRIMARY_CONTENT_ID;
  const skipLinkLabel = isAssignedToMe
    ? GOVERNANCE_ASSIGNED_TO_ME_SKIP_LINK_LABEL
    : GOVERNANCE_FINDINGS_SKIP_LINK_LABEL;
  const claimDiscipline = resolveGovernanceFindingsClaimDiscipline(
    isAssignedToMe,
    productLine,
    buyerPolishedShell,
    {
      workingMode,
      pathname,
      scopedArchitectureId,
      architectureDisplayName,
      scopedRunId,
      scopedRunTitle,
      productLineId: productLine,
    },
  );
  const claimDisciplineTestId = isAssignedToMe
    ? "governance-assigned-to-me-claim-discipline"
    : "governance-findings-claim-discipline";
  const secureNowProductLine = isSecureNowProductLine(productLine);
  const partialCapture = useLatestSnapshotCaptureIsPartial(secureNowProductLine && !isAssignedToMe);
  const partialCaptureSnapshotId = useLatestPartialCaptureSnapshotId(secureNowProductLine && !isAssignedToMe && partialCapture);
  const partialCaptureReturnPath = useSecureNowPartialCaptureReturnPath();
  const needsSecondCapturePathDelta = useSecureNowNeedsSecondCapturePathDelta(
    secureNowProductLine && !isAssignedToMe && !partialCapture,
  );
  const secureNowFindingsOpenGates = useMemo(
    () =>
      secureNowProductLine
        ? resolveSecureNowFindingsQueueOpenGate(productLine, {
            isAssignedToMe,
            pendingOwner: registerSummary.pendingOwner,
            openRisks: registerSummary.openRisks,
            overdueReview: registerSummary.overdueReview,
            scopeParams: {
              runId: scopedRunId,
              architectureId: scopedArchitectureId,
            },
          })
        : [],
    [
      secureNowProductLine,
      productLine,
      isAssignedToMe,
      registerSummary.pendingOwner,
      registerSummary.openRisks,
      registerSummary.overdueReview,
      scopedRunId,
      scopedArchitectureId,
    ],
  );
  const findingsDeskShortcutEntries = [
    ...FINDINGS_PAGE_SHORTCUTS.filter(
      (entry) => operateEnabled || !["alt+1", "alt+2", "alt+3"].includes(entry.key),
    ),
    ...(secureNowProductLine ? GOVERNANCE_FINDINGS_QUEUE_PATH_INSPECT_PAGE_SHORTCUTS : []),
  ];
  const showFindingsDeskShortcutRow =
    !isAssignedToMe || (isAssignedToMe && secureNowProductLine);
  const findingsDeskShortcutRowTestId = isAssignedToMe
    ? "governance-assigned-to-me-shortcuts"
    : "governance-findings-shortcuts";

  return (
    <>
      {buyerPolishedShell || !isAssignedToMe ? (
        <a
          href={`#${skipLinkTargetId}`}
          className={HELP_PAGE_LAYOUT.technicalReferenceSkipLink}
        >
          {skipLinkLabel}
        </a>
      ) : null}

      {showGovernanceApprovalBanner ? (
        <GovernanceApprovalStatusBanner
          className="mb-4"
          onRiskRegisterPage={!isAssignedToMe}
          onAssignedToMeFindingsPage={isAssignedToMe}
          provenance={governanceApprovalProvenance}
        />
      ) : !isAssignedToMe && !buyerPolishedShell ? (
        <LayerHeader pageKey="governance-findings" density="compact" />
      ) : null}

      {workingMode || !buyerPolishedShell ? <FindingsKeyboardTriageCoach /> : null}

      <OperatorPageHeader
        navHref={navHref}
        title={pageTitle}
        subtitle={pageSubtitle}
        claimDiscipline={claimDiscipline}
        claimDisciplineTestId={claimDisciplineTestId}
        titleTestId="architecture-risk-register-page-title"
        breadcrumb={
          isAssignedToMe ? (
            <GovernanceFindingsAssignedToMeBreadcrumb />
          ) : buyerPolishedShell ? (
            <GovernanceFindingsQueueBreadcrumb productLine={productLine} />
          ) : undefined
        }
        statusBadge={assignedToMeStatusBadge}
        metadata={
          isAssignedToMe ? (
            assignedToMeHeaderMetadata
          ) : !loading ? (
            <>
              {!isAssignedToMe && buyerPolishedShell ? (
                <OperatorPageFreshnessMetadata
                  testId="governance-findings-queue-last-refreshed"
                  lastRefreshedAt={queueLastRefreshedAt}
                >
                  {operatorFreshnessMetadataWithClockLabel({
                    prefix: "Last refreshed",
                    lastRefreshedAt: queueLastRefreshedAt,
                    refreshingLabel: queueRefreshing ? "Refreshing findings queue…" : null,
                  })}
                </OperatorPageFreshnessMetadata>
              ) : null}
              <SelfDescribingMetricCount
                variant="inline"
                testId="architecture-risk-register-summary-open"
                presentation={governanceRegisterMetricPresentation({
                  count: isPositiveFiniteCount(registerSummary.openRisks) ? registerSummary.openRisks : 0,
                  noun:
                    isPositiveFiniteCount(registerSummary.openRisks) && registerSummary.openRisks === 1
                      ? "open finding"
                      : "open findings",
                  filter: "open",
                  runId: scopedRunId,
                  productLine,
                })}
              />
              <SelfDescribingMetricCount
                variant="inline"
                testId="architecture-risk-register-summary-expiring"
                presentation={governanceRegisterMetricPresentation({
                  count: isPositiveFiniteCount(registerSummary.expiringExceptions)
                    ? registerSummary.expiringExceptions
                    : 0,
                  noun:
                    registerSummary.expiringExceptions === 1 ? "expiring exception" : "expiring exceptions",
                  filter: "expiring-soon",
                  runId: scopedRunId,
                  productLine,
                })}
              />
              <SelfDescribingMetricCount
                variant="inline"
                testId="architecture-risk-register-summary-owner"
                presentation={governanceRegisterMetricPresentation({
                  count: isPositiveFiniteCount(registerSummary.pendingOwner) ? registerSummary.pendingOwner : 0,
                  noun: registerSummary.pendingOwner === 1 ? "pending owner" : "pending owners",
                  filter: "no-owner",
                  runId: scopedRunId,
                  productLine,
                })}
              />
              <SelfDescribingMetricCount
                variant="inline"
                testId="architecture-risk-register-summary-overdue"
                presentation={governanceRegisterMetricPresentation({
                  count: isPositiveFiniteCount(registerSummary.overdueReview) ? registerSummary.overdueReview : 0,
                  noun: registerSummary.overdueReview === 1 ? "overdue review" : "overdue reviews",
                  filter: "overdue-review",
                  runId: scopedRunId,
                  productLine,
                })}
              />
              {showScopedViewCriticalSummary ? (
                <GovernanceFindingsQueueScopedViewSummary
                  criticalFindings={registerSummary.criticalFindings}
                  scopedRunId={scopedRunId}
                  productLine={productLine}
                />
              ) : null}
            </>
          ) : undefined
        }
        actions={
          isAssignedToMe ? (
            assignedToMeHeaderActions
          ) : (
            <div className="flex flex-col items-end gap-2">
              <div className="flex flex-wrap items-center gap-2">
                <PageContextualHelpButton />
                {(buyerPolishedShell || workingMode) && onRefresh !== undefined ? (
                  <RefreshButton
                    busy={queueRefreshing}
                    data-testid="governance-findings-queue-refresh-button"
                    onClick={onRefresh}
                  />
                ) : null}
              </div>
              {workingMode && !buyerPolishedShell ? (
                <p
                  className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="governance-findings-queue-keyboard-affordance"
                >
                  <ShortcutHint shortcut="F1" /> page help; <ShortcutHint shortcut="Ctrl+K" /> search; use job router
                  chips to resume triage context.
                </p>
              ) : null}
            </div>
          )
        }
      />
      {secureNowProductLine ? (
        <div className="mt-2 space-y-1">
          <>
            <SecureNowCuttingEdgeSubstrateAuto testId="governance-findings-cutting-edge-substrate" />
            <SecureNowAgentReadinessSubstrateAuto testId="governance-findings-agent-readiness-substrate" />
          </>
          <SecureNowTimeToValueNextStepAuto
            testId="governance-findings-time-to-value-next-step"
            enabled={!isAssignedToMe}
            middleLine={
              needsSecondCapturePathDelta ? GOVERNANCE_FINDINGS_QUEUE_SECOND_CAPTURE_PATH_DELTA_LINE : undefined
            }
            cloudConnectionsTestId="governance-findings-time-to-value-cloud-connections"
            extractUploadTestId="governance-findings-time-to-value-extract-upload"
          />
          {!isAssignedToMe ? (
            <>
              <SecureNowFindingsQueueAssignedPacksLine />
              <SecureNowFindingsWk21HonestyStrip />
            </>
          ) : (
            <SecureNowReaderScopeWorkbenchStrip testId="securenow-assigned-to-me-reader-scope" />
          )}
          {secureNowFindingsOpenGates.length > 0 ? (
            <SecureNowFindingsQueueOpenGateStrip openGates={secureNowFindingsOpenGates} />
          ) : null}
          {partialCapture ? (
            <SecureNowPartialCaptureRecoveryParagraph
              testId="governance-findings-header-partial-capture"
              partialCaptureSnapshotId={partialCaptureSnapshotId}
              returnPath={partialCaptureReturnPath}
              cloudConnectionsTestId="governance-findings-header-partial-capture-cloud-connections"
              extractUploadTestId="governance-findings-header-partial-capture-extract-upload"
            />
          ) : null}

        </div>
      ) : null}
      {showFindingsDeskShortcutRow ? (
        <p
          className={cn("m-0 mt-2 flex flex-wrap items-center gap-2", OPERATOR_TYPOGRAPHY.helper)}
          data-testid={findingsDeskShortcutRowTestId}
        >
          {findingsDeskShortcutEntries.map((entry) => (
            <span key={entry.key} className="inline-flex items-center gap-1">
              {entry.label} <ShortcutHint shortcut={entry.key} />
            </span>
          ))}
          <span>when triage keys are enabled</span>
        </p>
      ) : null}
      {!isAssignedToMe ? (
        <>
          <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)} data-testid="architecture-findings-audience-line">
            {governanceFindingsAudienceLine(productLine, scopedRunId)}
          </p>
          <GovernanceJobRouterStrip currentJobId={currentJobId} layout="default" />
        </>
      ) : null}
      {!isAssignedToMe && !buyerPolishedShell ? (
        <>
          <AlertsFindingsVocabularyRail currentSurfaceId="findings-queue" />
          <DecisionRegisterFindingsVocabularyRail currentSurfaceId="findings-queue" />
          <RiskExceptionsFindingsVocabularyRail currentSurfaceId="findings-queue" />
          <FindingsQueueSearchEvidenceVocabularyRail currentSurfaceId="findings-queue" />
          <PageCapabilityBoundaryStrip
            surfaceId="governanceFindings"
            boundary={resolvePageCapabilityBoundary("governanceFindings", productLine)}
          />
        </>
      ) : null}
    </>
  );
}
