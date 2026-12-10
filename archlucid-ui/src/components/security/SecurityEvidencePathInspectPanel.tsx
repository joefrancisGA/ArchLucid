"use client";

import Link from "next/link";
import { usePathname, useSearchParams } from "next/navigation";
import type { Ref } from "react";
import { useEffect, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";

import { CopyIdButton } from "@/components/CopyIdButton";
import { InfraDiagramUnresolvedContradictionReport } from "@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport";
import { EnterpriseCompactEmptyState } from "@/components/EnterpriseCompactEmptyState";
import { SecurityEvidencePathRankReasonDisclosure } from "@/components/security/SecurityEvidencePathRankReasonDisclosure";
import { SecurityEvidencePathRankSortKeyDisclosure } from "@/components/security/SecurityEvidencePathRankSortKeyDisclosure";
import type { EnterpriseCompactEmptyStateProps } from "@/components/EnterpriseCompactEmptyState";
import { Button } from "@/components/ui/button";
import { StatusTag } from "@/components/ui/status-tag";
import { ShortcutHint } from "@/components/ShortcutHint";
import { OperatorAdvisorySimulatorProvenanceBlock } from "@/components/usability/OperatorAdvisorySimulatorProvenanceBlock";
import { OperatorErrorRecoveryContract } from "@/components/usability/OperatorErrorRecoveryContract";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeaderCell,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { useOperationalSecurityFindingDetailQuery } from "@/hooks/use-operational-security-finding-detail-query";
import { useAgentExecutionMode } from "@/hooks/use-agent-execution-mode";
import { useSecurityEvidencePathDetailQuery } from "@/hooks/use-security-evidence-path-detail-query";
import { SecurityEvidencePathAuthorityNotice } from "@/components/security/SecurityEvidencePathAuthorityNotice";
import { useSecurityEvidencePathRankQuery } from "@/hooks/use-security-evidence-path-rank-query";
import { shouldSuppressAuthoritativeExposureClaims } from "@/lib/security-evidence-path-authority-display";
import { useSecurityEvidencePathReportQuery } from "@/hooks/use-security-evidence-path-report-query";
import { readVerifiedSnapshotResourceCoverageFromAttackPathReport } from "@/lib/analysis-coverage";
import { OPERATOR_TYPOGRAPHY, OPERATOR_LINK } from "@/lib/design-tokens-shell-typography";
import type { RemediationPrioritizedFinding } from "@/lib/remediation-factory-types";
import {
  infraRemediationFindingIdDisclosureHrefFromSearch,
  parseInfraRemediationFindingIdDisclosureOpenFromSearch,
} from "@/lib/infra-evidence/infra-remediation-finding-id-disclosure-url";
import { buildResourceHubOverviewHref } from "@/lib/infra-evidence/infra-evidence-hub-filter-url";
import { buildRemediationWorkbenchHref } from "@/lib/infra-evidence/infra-evidence-workbench-url";
import { fetchRemediationInstances } from "@/lib/infra-evidence/infra-evidence-remediation-api";
import { SecureNowPinPathButton } from "@/components/product-line/SecureNowPinPathButton";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SecureNowPathInspectAssignedPacksLine } from "@/components/security/SecureNowPathInspectAssignedPacksLine";
import {
  SECURENOW_PATH_INSPECT_ADVISORY_INSTANCE_LINK,
  SECURENOW_PATH_INSPECT_ARCHITECT_SENTENCE_TITLE,
  SECURENOW_PATH_INSPECT_CHANGE_IMPACT_DISCIPLINE,
  SECURENOW_PATH_INSPECT_CUT_POINTS_TITLE,
  SECURENOW_PATH_INSPECT_EMPTY_NO_PATH,
  SECURENOW_PATH_INSPECT_EXPLANATION_BUTTON,
  SECURENOW_PATH_INSPECT_EXPLANATION_CITATION_REJECTION_TAG,
  SECURENOW_PATH_INSPECT_EXPLANATION_ERROR,
  SECURENOW_PATH_INSPECT_EXPLANATION_GROUNDED_ON,
  SECURENOW_PATH_INSPECT_EXPLANATION_LOADING,
  SECURENOW_PATH_INSPECT_EXPLANATION_MODEL_LEAD,
  SECURENOW_PATH_INSPECT_EXPLANATION_MODEL_TAG,
  SECURENOW_PATH_INSPECT_EXPLANATION_REAL_MODE_LINE,
  SECURENOW_PATH_INSPECT_EXPLANATION_REAL_SESSION_FALLBACK_LINE,
  SECURENOW_PATH_INSPECT_EXPLANATION_SIMULATOR_CONFIG_LINE,
  SECURENOW_PATH_INSPECT_EXPLANATION_SIMULATOR_LEAD,
  SECURENOW_PATH_INSPECT_EXPLANATION_SIMULATOR_TAG,
  SECURENOW_PATH_INSPECT_EXPLANATION_SOURCE_NOT_STORED,
  SECURENOW_PATH_INSPECT_EXPLANATION_STORED_REACHABILITY_LEAD,
  SECURENOW_PATH_INSPECT_EXPLANATION_STORED_REACHABILITY_TAG,
  SECURENOW_PATH_INSPECT_EXPLANATION_TITLE,
  SECURENOW_PATH_INSPECT_FRAMEWORK_THEME,
  SECURENOW_PATH_INSPECT_EXPECTATION_KEYS_HREF,
  SECURENOW_PATH_INSPECT_EXPECTATION_KEYS_LINE,
  SECURENOW_PATH_INSPECT_HOPS_TITLE,
  SECURENOW_PATH_INSPECT_LOADING,
  SECURENOW_PATH_INSPECT_PANEL_LEAD,
  SECURENOW_PATH_INSPECT_PANEL_TITLE,
  SECURENOW_PATH_INSPECT_RANK_LOADING,
  SECURENOW_PATH_INSPECT_RANK_MODE_DISCIPLINE,
  SECURENOW_PATH_INSPECT_RANK_STORED_PATH_DISCIPLINE,
  SECURENOW_PATH_INSPECT_RANK_ROI_WORKSHEET_LINK_LABEL,
  SECURENOW_PATH_INSPECT_RANK_TITLE,
  SECURENOW_PATH_INSPECT_ROUTING_TITLE,
  SECURENOW_PATH_INSPECT_SELECT_FINDING_HINT,
  SECURENOW_PATH_INSPECT_WEAKEST_HOP_TITLE,
} from "@/lib/product-line/securenow-path-inspect-copy";
import { SECURENOW_PATH_INSPECT_CITATION_ALLOWED_REFS_LEAD } from "@/lib/product-line/securenow-path-inspect-citation-allowed-copy";
import { formatSecureNowCitationRejectionDetail } from "@/lib/product-line/securenow-citation-rejection-detail";
import { secureNowSyntheticFixtureDisciplineForPathId } from "@/lib/product-line/securenow-fixture-path-id";
import {
  PATH_INSPECT_LONG_PATH_ID_OVERFLOW_LINE,
  shouldShowPathInspectLongPathIdHonesty,
} from "@/lib/product-line/path-inspect-long-path-id-honesty-copy";
import { PATH_INSPECT_PARTIAL_CAPTURE_LINE } from "@/lib/product-line/path-inspect-partial-capture-honesty-copy";
import { SecureNowInfraPartialCaptureStrip } from "@/components/product-line/SecureNowInfraPartialCaptureStrip";
import { SecureNowAiAgentExposureStatusTags } from "@/components/security/SecureNowAiAgentExposureStatusTags";
import { RemediationFactoryRankedPathAskHandoff } from "@/components/remediation-factory/RemediationFactoryRankedPathAskHandoff";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { useLatestSnapshotCaptureIsPartial } from "@/hooks/use-latest-snapshot-capture-partial";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import { SECURENOW_INVESTIGATION_EFFORT_PATH } from "@/lib/product-line/securenow-investigation-effort-copy";
import {
  OPERATOR_QUERY_GC_MS,
  OPERATOR_QUERY_STALE_MS,
} from "@/lib/query/operator-query-stale-time";
import {
  explainSecurityEvidenceProvenanceKind,
  formatSecurityEvidencePathConfidenceBandLabel,
  formatSecurityEvidencePathConfidenceWhyMessage,
  formatSecurityEvidencePathHopBandMeaning,
  formatSecurityEvidencePathWeakestHopCapLine,
  formatSecurityEvidencePathDimensionLine,
  formatSecurityEvidencePathRoutingRoleLabel,
  formatSecurityEvidencePathRoutingProvenanceKindLabel,
  formatSecurityEvidencePathHopNarrative,
  formatSecurityEvidencePathOmissionSummary,
  formatSecurityEvidencePathHopOrdinalDisplay,
  formatSecurityEvidencePathHopCalloutPrefix,
  formatSecurityEvidencePathRankTagLabel,
  formatSecurityEvidencePathRankLead,
  formatSecurityEvidencePathKindLabel,
  formatSecurityEvidencePathRelationshipLabel,
  isSecurityEvidenceStoredFieldOmission,
  securityEvidencePathConfidenceBandCode,
  securityEvidencePathKindCode,
  formatSecurityEvidenceProvenanceKindLabel,
  securityEvidencePathConfidenceBandStatusKind,
  securityEvidencePathStoredText,
  normalizeSecurityEvidenceStoredHonestyCopy,
} from "@/lib/security-evidence-path-presentation";
import {
  formatSecurityEvidencePathRankDimensionLine,
  listSecurityEvidencePathRankDimensionLines,
  formatSecurityEvidencePathExplanationExecutiveSummary,
  formatSecurityEvidencePathExplanationCitedEvidenceLine,
  formatSecurityEvidencePathExplanationRecommendedChangeLine,
  formatSecurityEvidencePathExplanationModelOutputRejectionLine,
  listSecurityEvidencePathExplanationHypothesisLines,
  formatSecurityEvidencePathRankNextStoredContext,
  formatSecurityEvidencePathRankOverallProse,
} from "@/lib/security-evidence-path-rank-display";
import {
  parseSecurityEvidencePathStoredUtc,
  securityEvidencePathNonBlankLines,
} from "@/lib/security-evidence-path-text";
import {
  formatCutPointHeadline,
  formatSecurityEvidenceCutPointResourceNameLabel,
  formatSecurityEvidencePathCutPointExplanationSummaryDisplay,
} from "@/lib/security-evidence-path-cut-point-presentation";
import {
  pathInspectDetailLoadErrorRecovery,
  pathInspectRankLoadErrorRecovery,
} from "@/lib/product-line/securenow-path-inspect-error-recovery";
import {
  SECURITY_EVIDENCE_PATH_HOP_EVIDENCE_NOT_STORED,
  SECURITY_EVIDENCE_PATH_PATTERN_NOT_STORED,
} from "@/lib/security-evidence-path-types";
import { buildSecurityEvidencePathExplanation } from "@/lib/security-evidence-path-api";
import { buildPathDecisionReadiness } from "@/lib/security-evidence-path-decision-readiness";
import {
  SECURENOW_PILOT_DISPOSITION_STORAGE_DISCIPLINE,
  type SecureNowPilotDispositionRecord,
} from "@/lib/product-line/securenow-pilot-disposition-storage";
import { loadSecureNowPilotDispositionForPath } from "@/lib/product-line/securenow-pilot-disposition-sync";
import { SecureNowPilotStopItsmHandoffBlock } from "@/components/product-line/SecureNowPilotStopItsmHandoffBlock";
import type {
  SecurityEvidencePathDetail,
  SecurityEvidencePathExplanation,
  SecurityEvidencePathHop,
  SecurityEvidencePathRankDetail,
  SecurityEvidencePathRankSummary,
  SecurityEvidencePathWeakestHop,
} from "@/lib/security-evidence-path-types";
import {
  securityEvidencePathHopNodeIsInternetBoundary,
  securityEvidencePathHopNodeName,
} from "@/lib/security-evidence-path-types";
import { RemediationPrioritySortKeyDisclosure } from "@/app/(operator)/governance/remediation-factory/RemediationPrioritySortKeyDisclosure";
import { SecurityEvidencePathRankReaderDisclosures } from "@/components/security/SecurityEvidencePathRankReaderDisclosures";
import { cn } from "@/lib/utils";
import { InlineGlossaryChip } from "@/components/InlineGlossaryChip";
import {
  SECURENOW_PATH_INSPECT_HOP_EVIDENCE_REF_COPY_LABEL,
  secureNowPathInspectHopEvidenceReferenceCopyValue,
  secureNowPathInspectHopEvidenceReferenceLabel,
} from "@/lib/product-line/securenow-hop-evidence-reference-copy";

function PathInspectSnapshotEvidenceContradiction(props: {
  readonly snapshotId: string;
  readonly linkedRunId: string;
}): React.JSX.Element | null {
  const snapshotId = props.snapshotId.trim();
  const linkedRunId = props.linkedRunId.trim();

  if (snapshotId.length === 0 || linkedRunId.length === 0) {
    return null;
  }

  return (
    <ScopedPathInspectSnapshotEvidenceContradiction snapshotId={snapshotId} linkedRunId={linkedRunId} />
  );
}

function ScopedPathInspectSnapshotEvidenceContradiction(props: {
  readonly snapshotId: string;
  readonly linkedRunId: string;
}): React.JSX.Element | null {
  const report = useSecurityEvidencePathReportQuery(props.snapshotId);

  if (report.isPending || report.isError) {
    return null;
  }

  const resourceCoverage = readVerifiedSnapshotResourceCoverageFromAttackPathReport(
    props.snapshotId,
    report.data,
  );

  if (resourceCoverage == null) {
    return null;
  }

  return (
    <InfraDiagramUnresolvedContradictionReport
      runId={props.linkedRunId}
      snapshotId={props.snapshotId}
      coverage={resourceCoverage}
    />
  );
}

function PathHopsTable(props: {
  readonly hops: ReadonlyArray<SecurityEvidencePathHop>;
  readonly weakestHopOrdinal: number | null;
  readonly snapshotId: string;
  readonly linkedRunId?: string | null;
}) {
  const internetHopOrdinal = props.hops.find(
    (hop) =>
      securityEvidencePathHopNodeIsInternetBoundary(hop.fromNodeLabel)
      || securityEvidencePathHopNodeIsInternetBoundary(hop.toNodeLabel),
  )?.hopOrdinal;

  return (
    <EnterpriseTable ariaLabel={SECURENOW_PATH_INSPECT_HOPS_TITLE}>
      <EnterpriseTableHead>
        <EnterpriseTableRow>
          <EnterpriseTableHeaderCell>
            <span>#</span>
            <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
              The hop order in this path.
            </span>
          </EnterpriseTableHeaderCell>
          <EnterpriseTableHeaderCell>
            <span>Hop</span>
            <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
              The plain-language step in this path.
            </span>
          </EnterpriseTableHeaderCell>
          <EnterpriseTableHeaderCell>
            <span>From</span>
            <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
              The starting node in this hop.
            </span>
          </EnterpriseTableHeaderCell>
          <EnterpriseTableHeaderCell>
            <span>To</span>
            <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
              The destination node in this hop.
            </span>
          </EnterpriseTableHeaderCell>
          <EnterpriseTableHeaderCell>
            <span>Edge</span>
            <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
              The relationship this hop uses between the two nodes.
            </span>
          </EnterpriseTableHeaderCell>
          <EnterpriseTableHeaderCell>
            <span>Provenance</span>
            <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
              Where this hop’s evidence came from.
            </span>
          </EnterpriseTableHeaderCell>
          <EnterpriseTableHeaderCell>
            <span>Band</span>
            <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
              Evidence strength for this hop.
            </span>
          </EnterpriseTableHeaderCell>
        </EnterpriseTableRow>
      </EnterpriseTableHead>
      <EnterpriseTableBody>
        {props.hops.map((hop) => {
          const isWeakest =
            props.weakestHopOrdinal !== null
            && hop.hopOrdinal !== null
            && hop.hopOrdinal === props.weakestHopOrdinal;

          return (
            <EnterpriseTableRow
              key={`${hop.hopOrdinal}-${hop.fromNodeLabel}-${hop.toNodeLabel}`}
              data-testid={isWeakest ? "security-evidence-path-weakest-hop-row" : undefined}
              className={isWeakest ? "bg-muted/50 ring-1 ring-inset ring-border" : undefined}
              aria-current={isWeakest ? "true" : undefined}
            >
              <EnterpriseTableCell>
                {formatSecurityEvidencePathHopOrdinalDisplay(hop.hopOrdinal)}
              </EnterpriseTableCell>
              <EnterpriseTableCell>
                <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
                  {formatSecurityEvidencePathHopNarrative(securityEvidencePathHopNodeName(hop.fromNodeLabel), securityEvidencePathHopNodeName(hop.toNodeLabel), hop.edgeType, hop.provenanceKind)}
                </p>
                {hop.hopOrdinal === internetHopOrdinal ? (
                  <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-internet-boundary">
                    Internet is the public boundary, not an Azure resource.
                  </p>
                ) : null}
                {hop.cloudResourceId != null && hop.cloudResourceId.trim().length > 0 ? (
                  <p className="m-0 mt-1">
                    <Link
                      href={buildResourceHubOverviewHref(hop.cloudResourceId, {
                        snapshotId: props.snapshotId,
                        runId: props.linkedRunId,
                      })}
                      className={OPERATOR_LINK.inline}
                      data-testid="security-evidence-path-hop-resource-evidence"
                    >
                      Open resource evidence
                    </Link>
                  </p>
                ) : (
                  <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>Resource evidence link was not stored.</p>
                )}
              </EnterpriseTableCell>
              <EnterpriseTableCell title={hop.fromNodeLabel}>{securityEvidencePathHopNodeName(hop.fromNodeLabel)}</EnterpriseTableCell>
              <EnterpriseTableCell title={hop.toNodeLabel}>{securityEvidencePathHopNodeName(hop.toNodeLabel)}</EnterpriseTableCell>
              <EnterpriseTableCell>{formatSecurityEvidencePathRelationshipLabel(hop.edgeType)}</EnterpriseTableCell>
              <EnterpriseTableCell data-testid="security-evidence-path-hop-provenance">
                {formatSecurityEvidenceProvenanceKindLabel(hop.provenanceKind)}
                {explainSecurityEvidenceProvenanceKind(hop.provenanceKind) != null ? (
                  <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
                    {explainSecurityEvidenceProvenanceKind(hop.provenanceKind)}
                  </p>
                ) : null}
                <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
                  Inference source: {securityEvidencePathStoredText(hop.inferenceSource, "Inference source was not stored.")}
                </p>
                <p
                  className={cn("m-0 mt-1 font-mono text-xs", OPERATOR_TYPOGRAPHY.helper)}
                  data-testid="security-evidence-path-hop-evidence-reference"
                >
                  {secureNowPathInspectHopEvidenceReferenceLabel(hop.evidenceReference)}
                </p>
                {secureNowPathInspectHopEvidenceReferenceCopyValue(hop.evidenceReference) !== null ? (
                  <div className="mt-1 flex flex-wrap items-center gap-2">
                    <CopyIdButton
                      value={secureNowPathInspectHopEvidenceReferenceCopyValue(hop.evidenceReference) ?? ""}
                      aria-label={SECURENOW_PATH_INSPECT_HOP_EVIDENCE_REF_COPY_LABEL}
                    />
                    <span className={OPERATOR_TYPOGRAPHY.helper}>{SECURENOW_PATH_INSPECT_HOP_EVIDENCE_REF_COPY_LABEL}</span>
                  </div>
                ) : null}
              </EnterpriseTableCell>
              <EnterpriseTableCell>
                <StatusTag
                  kind={securityEvidencePathConfidenceBandStatusKind(hop.hopConfidenceBand)}
                  label={formatSecurityEvidencePathConfidenceBandLabel(hop.hopConfidenceBand)}
                />
                {formatSecurityEvidencePathHopBandMeaning(hop.hopConfidenceBand) != null ? (
                  <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
                    {formatSecurityEvidencePathHopBandMeaning(hop.hopConfidenceBand)}
                  </p>
                ) : null}
              </EnterpriseTableCell>
            </EnterpriseTableRow>
          );
        })}
      </EnterpriseTableBody>
    </EnterpriseTable>
  );
}

function PathBandWeakestHopLimitNote(props: {
  readonly pathBand: string;
  readonly weakestHop: SecurityEvidencePathWeakestHop | null | undefined;
}): React.JSX.Element | null {
  if (props.weakestHop == null) {
    return null;
  }

  return (
    <p
      className={cn("m-0 w-full basis-full", OPERATOR_TYPOGRAPHY.helper)}
      data-testid="security-evidence-path-band-weakest-hop-limit"
    >
      {formatSecurityEvidencePathWeakestHopCapLine(
        props.pathBand,
        props.weakestHop.hopOrdinal,
        props.weakestHop.hopConfidenceBand,
      )}
    </p>
  );
}

function PathConfidenceWhy(props: { readonly band: string }): React.JSX.Element | null {
  const message = formatSecurityEvidencePathConfidenceWhyMessage(props.band);

  if (message === null) {
    return null;
  }

  return (
    <details className="text-sm" data-testid="security-evidence-path-confidence-why">
      <summary className="cursor-pointer text-al-link underline-offset-2 hover:underline">
        Why am I seeing this?
      </summary>
      <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>{message}</p>
    </details>
  );
}

function PathRankSection(props: { readonly rank: SecurityEvidencePathRankDetail }) {
  const withholdExposureClaims = shouldSuppressAuthoritativeExposureClaims(props.rank.stateAwarePathAuthority);
  const overallProse = withholdExposureClaims
    ? null
    : formatSecurityEvidencePathRankOverallProse(props.rank.dimensionProse.overall);
  const nextStoredContext = formatSecurityEvidencePathRankNextStoredContext(props.rank.nextStoredPathRankContext);
  const dimensionEntries = [
    { key: "technicalExposure", label: "Technical exposure", value: props.rank.dimensionProse.technicalExposure },
    { key: "privilegeDepth", label: "Privilege depth", value: props.rank.dimensionProse.privilegeDepth },
    { key: "blastRadius", label: "Blast radius", value: props.rank.dimensionProse.blastRadius },
    { key: "businessConsequence", label: "Business consequence", value: props.rank.dimensionProse.businessConsequence },
    { key: "confidenceBand", label: "Confidence band", value: props.rank.dimensionProse.confidenceBand },
  ];

  const visibleDimensionLines = withholdExposureClaims
    ? []
    : listSecurityEvidencePathRankDimensionLines(dimensionEntries);

  return (
    <div className="rounded border border-border bg-muted/30 p-3" data-testid="security-evidence-path-rank">
      <div className="flex flex-wrap items-center gap-2">
        <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>{SECURENOW_PATH_INSPECT_RANK_TITLE}</h3>
        <StatusTag
          kind="neutral"
          label={
              formatSecurityEvidencePathRankTagLabel(props.rank.rankOrder)
          }
        />
      </div>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-rank-mode-discipline">
        {SECURENOW_PATH_INSPECT_RANK_MODE_DISCIPLINE}
      </p>
      <div className="mt-2">
        <SecurityEvidencePathAuthorityNotice
          authority={props.rank.stateAwarePathAuthority}
          testId="security-evidence-path-rank-authority-withhold"
        />
      </div>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-rank-stored-discipline">
        {SECURENOW_PATH_INSPECT_RANK_STORED_PATH_DISCIPLINE}
      </p>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>
        Dimension prose below expands the reader sentence. The composite key is ordering only.
      </p>
      <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-rank-roi-worksheet">
        <Link className={OPERATOR_LINK.inline} href={SECURENOW_INVESTIGATION_EFFORT_PATH}>
          {SECURENOW_PATH_INSPECT_RANK_ROI_WORKSHEET_LINK_LABEL}
        </Link>
        {" — training numbers only, not tenant ROI."}
      </p>
      <div className="mt-2">
        <SecurityEvidencePathRankReaderDisclosures rank={props.rank} />
      </div>
      {overallProse !== null ? (
        <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>{overallProse}</p>
      ) : null}
      {nextStoredContext !== null ? (
        <p
          className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="security-evidence-path-rank-next-stored-context"
        >
          {nextStoredContext}
        </p>
      ) : null}
      {visibleDimensionLines.length > 0 ? (
        <ul
          className="m-0 mt-2 list-disc space-y-1 pl-5"
          data-testid="security-evidence-path-rank-dimensions"
        >
          {visibleDimensionLines.map((entry) => (
            <li
              key={entry.key}
              className={OPERATOR_TYPOGRAPHY.helper}
              data-testid={`security-evidence-path-rank-dimension-${entry.key}`}
            >
              {entry.line}
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  );
}

function PathExplanationSection(props: {
  readonly pathId: string;
  readonly pathKind: string;
  readonly targetLabel: string;
  readonly explanation: SecurityEvidencePathExplanation | null;
  readonly explanationError: string | null;
  readonly isGenerating: boolean;
  readonly useSimulator: boolean;
  readonly agentExecutionModeLine: string | null;
  readonly generatedAt: Date | null;
  readonly nextStoredPathRankContext?: string | null;
  readonly onGenerate: () => void;
}) {
  const isModelExplanation = props.explanation?.provenanceKind === "AiInference";
  const isStoredReachabilityExplanation = !props.useSimulator
    && props.explanation?.provenanceKind === "DeterministicInference"
    && securityEvidencePathKindCode(props.pathKind) === "IntendedReachability";
  const storedExplanationSource = props.explanation?.simulatorLabel?.trim() ?? "";
  const explanationTag = isStoredReachabilityExplanation
    ? SECURENOW_PATH_INSPECT_EXPLANATION_STORED_REACHABILITY_TAG
    : isModelExplanation
      ? SECURENOW_PATH_INSPECT_EXPLANATION_MODEL_TAG
      : !props.useSimulator && storedExplanationSource.length === 0
        ? SECURENOW_PATH_INSPECT_EXPLANATION_SOURCE_NOT_STORED
        : SECURENOW_PATH_INSPECT_EXPLANATION_SIMULATOR_TAG;
  const explanationLead = isStoredReachabilityExplanation
    ? SECURENOW_PATH_INSPECT_EXPLANATION_STORED_REACHABILITY_LEAD
    : props.useSimulator
      ? SECURENOW_PATH_INSPECT_EXPLANATION_SIMULATOR_LEAD
      : SECURENOW_PATH_INSPECT_EXPLANATION_MODEL_LEAD;
  const rankContext = formatSecurityEvidencePathRankNextStoredContext(props.nextStoredPathRankContext ?? "") ?? "";
  const citedEvidenceRefs = props.explanation?.citedEvidenceRefs.filter((ref) => ref.trim().length > 0) ?? [];
  const executiveSummaryLine =
    props.explanation != null
      ? formatSecurityEvidencePathExplanationExecutiveSummary(props.explanation.executiveSummary)
      : null;
  const executiveSummary = executiveSummaryLine ?? "";
  const showRankContextInExplanation =
    rankContext.length > 0
    && rankContext !== executiveSummary
    && (executiveSummary.length === 0 || !executiveSummary.includes(rankContext));
  const explanationHypothesisLines =
    props.explanation != null
      ? listSecurityEvidencePathExplanationHypothesisLines(props.explanation.businessImpactHypotheses)
      : [];
  const recommendedChangeLine =
    props.explanation != null
      ? formatSecurityEvidencePathExplanationRecommendedChangeLine(props.explanation.proposedRemediation.recommendedChange)
      : null;
  const citedEvidenceLine = formatSecurityEvidencePathExplanationCitedEvidenceLine(citedEvidenceRefs);
  const modelOutputRejectionLine =
    props.explanation != null
      ? formatSecurityEvidencePathExplanationModelOutputRejectionLine(props.explanation.modelOutputRejection)
      : null;
  const citationRejectionDetail =
    modelOutputRejectionLine != null
      ? formatSecureNowCitationRejectionDetail(modelOutputRejectionLine, citedEvidenceRefs)
      : null;
  const showCitationRejection =
    props.explanation?.provenanceKind === "DeterministicInference" && modelOutputRejectionLine !== null;
  const showRealSessionFallbackDiscipline =
    !props.useSimulator
    && !isStoredReachabilityExplanation
    && props.explanation !== null
    && props.explanation.provenanceKind !== "AiInference";

  return (
    <div
      className="space-y-3 rounded border border-dashed border-border p-3"
      data-testid="security-evidence-path-explanation"
    >
      <div className="flex flex-wrap items-center gap-2">
        <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>{SECURENOW_PATH_INSPECT_EXPLANATION_TITLE}</h3>
        <StatusTag kind="neutral" label={explanationTag} />
      </div>
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>{explanationLead}</p>
      {props.agentExecutionModeLine !== null ? (
        <p
          className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="security-evidence-path-explanation-execution-mode"
        >
          {props.agentExecutionModeLine}
        </p>
      ) : null}
      <Button
        type="button"
        variant="outline"
        size="sm"
        disabled={props.isGenerating}
        onClick={props.onGenerate}
        data-testid="security-evidence-path-explanation-button"
      >
        {props.isGenerating ? SECURENOW_PATH_INSPECT_EXPLANATION_LOADING : SECURENOW_PATH_INSPECT_EXPLANATION_BUTTON}
      </Button>
      {props.explanationError != null ? (
        <StatusTag kind="needs-attention" label={props.explanationError} />
      ) : null}
      {showRealSessionFallbackDiscipline ? (
        <p
          className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="security-evidence-path-explanation-real-fallback-discipline"
        >
          {SECURENOW_PATH_INSPECT_EXPLANATION_REAL_SESSION_FALLBACK_LINE}
        </p>
      ) : null}
      {!props.useSimulator ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-citation-allowed-lead">
          {SECURENOW_PATH_INSPECT_CITATION_ALLOWED_REFS_LEAD}
        </p>
      ) : null}
      {citedEvidenceRefs.length > 0 ? (
        <p
          className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="security-evidence-path-explanation-citation-count"
        >
          Stored explanation cites {citedEvidenceRefs.length} hop evidence reference
          {citedEvidenceRefs.length === 1 ? "" : "s"} — not a completeness or coverage score.
        </p>
      ) : null}
      {showCitationRejection ? (
        <div data-testid="security-evidence-path-explanation-citation-rejection">
          <StatusTag kind="needs-attention" label={SECURENOW_PATH_INSPECT_EXPLANATION_CITATION_REJECTION_TAG} />
          <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>
            {citationRejectionDetail != null && citationRejectionDetail !== modelOutputRejectionLine
              ? `${modelOutputRejectionLine} ${citationRejectionDetail}`
              : (modelOutputRejectionLine ?? "")}
          </p>
        </div>
      ) : null}
      {props.explanation != null ? (
        <OperatorAdvisorySimulatorProvenanceBlock
          title={SECURENOW_PATH_INSPECT_EXPLANATION_TITLE}
          simulatorTag={explanationTag}
          ruleVersion={null}
          generatedAt={props.generatedAt}
          targetLabel={props.targetLabel}
          body={securityEvidencePathNonBlankLines([
            ...(executiveSummaryLine !== null ? [executiveSummaryLine] : []),
            ...explanationHypothesisLines,
            ...(recommendedChangeLine !== null ? [recommendedChangeLine] : []),
            ...(citedEvidenceLine !== null ? [citedEvidenceLine] : []),
            citedEvidenceRefs.length > 0
              ? `${SECURENOW_PATH_INSPECT_EXPLANATION_GROUNDED_ON} ${citedEvidenceRefs.length} citations.`
              : "",
            showRankContextInExplanation ? rankContext : "",
            ...(!showCitationRejection && modelOutputRejectionLine !== null ? [modelOutputRejectionLine] : []),
          ]).join("\n\n")}
          auditTrailRecorded={isModelExplanation}
          testId="security-evidence-path-explanation-output"
        />
      ) : null}
    </div>
  );
}

function RecommendedActionSection(props: {
  readonly path: SecurityEvidencePathDetail;
  readonly rank: SecurityEvidencePathRankDetail | null;
}): React.JSX.Element {
  const firstRoute = props.path.routing[0];
  const firstHop = props.path.hops[0];

  const lines = [
    {
      label: "Problem",
      value: securityEvidencePathStoredText(
        props.path.explanationTemplate?.architectSentence,
        "Problem statement was not stored.",
      ),
    },
    {
      label: "Weakest-hop reason",
      value: securityEvidencePathStoredText(
        props.path.weakestHop?.reason,
        "Weakest-hop reason was not stored.",
      ),
    },
    {
      label: "Hop evidence",
      value: securityEvidencePathStoredText(
        firstHop?.evidenceReference,
        SECURITY_EVIDENCE_PATH_HOP_EVIDENCE_NOT_STORED,
      ),
    },
    {
      label: "Consequence",
      value: securityEvidencePathStoredText(
        props.rank?.dimensionProse.blastRadius,
        "Blast radius was not stored.",
      ),
    },
    {
      label: "Recommended change",
      value: securityEvidencePathStoredText(
        props.path.explanationTemplate?.proposedChange,
        "Proposed change was not stored.",
      ),
    },
    {
      label: "Routing display name",
      value: securityEvidencePathStoredText(firstRoute?.displayName, "Routing display name was not stored."),
    },
    {
      label: "How to check",
      value: securityEvidencePathStoredText(
        props.path.explanationTemplate?.verify,
        "How to check was not stored.",
      ),
    },
  ];
  const displayForLine = (line: { readonly label: string; readonly value: string }): string =>
    normalizeSecurityEvidenceStoredHonestyCopy(line.value);

  const linesWithDisplay = lines.map((line) => ({
    ...line,
    display: displayForLine(line),
  }));
  const notCitedLabels = linesWithDisplay
    .filter((line) => isSecurityEvidenceStoredFieldOmission(line.display))
    .map((line) => line.label);
  const citedLines = linesWithDisplay.filter((line) => !isSecurityEvidenceStoredFieldOmission(line.display));
  const showSingleNotCitedLine = notCitedLabels.length === 1;
  const showNotCitedSummary = notCitedLabels.length >= 2;

  return (
    <div className="space-y-2 rounded border border-border bg-muted/30 p-3" data-testid="security-evidence-path-recommended-action">
      <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>Recommended action</h3>
      {showNotCitedSummary ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)} data-testid="security-evidence-path-recommended-action-not-cited-summary">
          {formatSecurityEvidencePathOmissionSummary(notCitedLabels)}
        </p>
      ) : null}
      <dl className="m-0 space-y-2">
        {citedLines.map((line) => (
          <div key={line.label}>
            <dt className={cn("font-medium", OPERATOR_TYPOGRAPHY.helper)}>{line.label}</dt>
            <dd className={cn("m-0 mt-0.5", OPERATOR_TYPOGRAPHY.body)}>{line.display}</dd>
          </div>
        ))}
        {showSingleNotCitedLine ? (
          <div>
            <dt className={cn("font-medium", OPERATOR_TYPOGRAPHY.helper)}>{notCitedLabels[0]}</dt>
            <dd className={cn("m-0 mt-0.5", OPERATOR_TYPOGRAPHY.body)}>{linesWithDisplay.find((line) => line.label === notCitedLabels[0])?.display}</dd>
          </div>
        ) : null}
      </dl>
    </div>
  );
}

function InspectSelectionIdentityHeader(props: {
  readonly findingSummary: RemediationPrioritizedFinding | null | undefined;
  readonly pathSummary: SecurityEvidencePathRankSummary | null | undefined;
  readonly findingId: string | null;
  readonly pathId: string | null;
  readonly verificationId?: string | null;
}) {
  const pathname = usePathname() ?? "/governance/remediation-factory";
  const searchParams = useSearchParams();
  const search = searchParams.toString();
  const idsOpen = parseInfraRemediationFindingIdDisclosureOpenFromSearch(
    searchParams.get("infraRemediationFindingIdDisclosureOpen"),
  );

  if (props.pathSummary != null) {
    return (
      <div className="space-y-2" data-testid="security-evidence-path-inspect-identity">
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
          {formatSecurityEvidencePathRankLead(props.pathSummary.rankOrder, "Path rank")}
          {" · "}
          {formatSecurityEvidencePathKindLabel(props.pathSummary.pathKind)}
        </p>
        <SecurityEvidencePathRankReaderDisclosures rank={props.pathSummary} />
        <Link
          href={infraRemediationFindingIdDisclosureHrefFromSearch(search, !idsOpen, pathname)}
          className={OPERATOR_LINK.inline}
          scroll={false}
        >
          {idsOpen ? "Hide identifiers" : "Show identifiers"}
        </Link>
        {idsOpen ? (
          <div className="space-y-1">
            <p className={cn("m-0 font-mono text-xs break-all", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-inspect-path-id">
              Path ID:{" "}
              {props.pathId != null && props.pathId.trim().length > 0
                ? props.pathId
                : "Path id was not stored."}
            </p>
            {shouldShowPathInspectLongPathIdHonesty(props.pathId) ? (
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-inspect-path-id-overflow">
                {PATH_INSPECT_LONG_PATH_ID_OVERFLOW_LINE}
              </p>
            ) : null}
          </div>
        ) : null}
      </div>
    );
  }

  if (props.findingSummary != null) {
    return (
      <div className="space-y-2" data-testid="security-evidence-path-inspect-identity">
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
          <InlineGlossaryChip nounId="finding">Finding</InlineGlossaryChip> rank{" "}
          {props.findingSummary.rankOrder ?? "was not stored"} · control{" "}
          {props.findingSummary.controlId?.trim() || "was not stored"}
        </p>
        {props.findingId != null ? (
          <RemediationPrioritySortKeyDisclosure
            findingId={props.findingId}
            totalScore={props.findingSummary.totalScore}
          />
        ) : null}
        <Link
          href={infraRemediationFindingIdDisclosureHrefFromSearch(search, !idsOpen, pathname)}
          className={OPERATOR_LINK.inline}
          scroll={false}
        >
          {idsOpen ? "Hide identifiers" : "Show identifiers"}
        </Link>
        {idsOpen ? (
          <div className="space-y-1">
            <p className={cn("m-0 font-mono text-xs", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-inspect-finding-id">
              Finding ID: {props.findingId}
            </p>
            <p className={cn("m-0 font-mono text-xs", OPERATOR_TYPOGRAPHY.helper)}>
              Pattern key:{" "}
              {props.findingSummary.patternKey != null && props.findingSummary.patternKey.trim().length > 0
                ? props.findingSummary.patternKey
                : "Pattern key was not stored."}
            </p>
            <p className={cn("m-0 font-mono text-xs", OPERATOR_TYPOGRAPHY.helper)}>
              Verification ID:{" "}
              {props.verificationId != null && props.verificationId.trim().length > 0
                ? props.verificationId
                : "Verification id was not stored."}
            </p>
          </div>
        ) : null}
      </div>
    );
  }

  return null;
}

function resolvePathInspectSubjectLabel(input: {
  readonly findingId: string | null;
  readonly selectedFinding: RemediationPrioritizedFinding | null | undefined;
  readonly selectedPath: SecurityEvidencePathRankSummary | null | undefined;
}): string | null {
  if (input.selectedFinding != null) {
    const rankHint = input.selectedFinding.controlId ?? input.selectedFinding.findingId;
    const patternKey =
      input.selectedFinding.patternKey != null && input.selectedFinding.patternKey.trim().length > 0
        ? input.selectedFinding.patternKey.trim()
        : "Pattern key was not stored.";

    return `Finding ${rankHint} · ${formatSecurityEvidencePathRankLead(input.selectedFinding.rankOrder, "rank")} · control ${input.selectedFinding.controlId ?? "Control id was not stored"} · Pattern key ${patternKey}`;
  }

  if (input.selectedPath != null) {
    return `Path ${formatSecurityEvidencePathKindLabel(input.selectedPath.pathKind)} · ${formatSecurityEvidencePathRankLead(input.selectedPath.rankOrder, "rank")} · ${input.selectedPath.pathId?.trim() || "Path id was not stored."}`;
  }

  if (input.findingId != null) {
    return `Finding ${input.findingId}`;
  }

  return null;
}

export function SecurityEvidencePathInspectPanel(props: {
  readonly id?: string;
  readonly findingId: string | null;
  readonly pathIdOverride?: string | null;
  readonly panelRef?: Ref<HTMLElement | null>;
  readonly selectedFinding?: RemediationPrioritizedFinding | null;
  readonly selectedPath?: SecurityEvidencePathRankSummary | null;
  readonly selectedFindingSummary?: RemediationPrioritizedFinding | null;
  readonly selectedPathSummary?: SecurityEvidencePathRankSummary | null;
  readonly hasInventoryRows?: boolean;
  readonly selectPromptPreset?: EnterpriseCompactEmptyStateProps;
  readonly showFocusPathInspectShortcutHint?: boolean;
  /** Optional architecture run id for FND-115 contradiction hydration on this path's snapshot. */
  readonly linkedRunId?: string | null;
}) {
  const selectedFinding = props.selectedFinding ?? props.selectedFindingSummary;
  const selectedPath = props.selectedPath ?? props.selectedPathSummary;
  const findingQuery = useOperationalSecurityFindingDetailQuery(props.findingId);
  const resolvedPathId = props.pathIdOverride ?? findingQuery.data?.pathId ?? null;
  const pathQuery = useSecurityEvidencePathDetailQuery(resolvedPathId);
  const pathRankQuery = useSecurityEvidencePathRankQuery(resolvedPathId);
  const explanationRequestId = useRef(0);
  const [explanation, setExplanation] = useState<SecurityEvidencePathExplanation | null>(null);
  const [explanationError, setExplanationError] = useState<string | null>(null);
  const [isGeneratingExplanation, setIsGeneratingExplanation] = useState(false);
  const [explanationGeneratedAt, setExplanationGeneratedAt] = useState<Date | null>(null);
  const [pilotDisposition, setPilotDisposition] = useState<SecureNowPilotDispositionRecord | null>(null);
  const { mode, isLoading: isAgentExecutionModeLoading } = useAgentExecutionMode();
  const useSimulatorForExplanation =
    mode === "Real" && !isAgentExecutionModeLoading
      ? false
      : true;
  const agentExecutionModeLine =
    isAgentExecutionModeLoading || mode === null
      ? null
      : useSimulatorForExplanation
        ? SECURENOW_PATH_INSPECT_EXPLANATION_SIMULATOR_CONFIG_LINE
        : SECURENOW_PATH_INSPECT_EXPLANATION_REAL_MODE_LINE;
  const { productLine } = useProductLine();
  const partialCapture = useLatestSnapshotCaptureIsPartial(isSecureNowProductLine(productLine));
  const instancesQuery = useQuery({
    queryKey: ["remediation-instances", "by-finding", props.findingId],
    queryFn: () => fetchRemediationInstances({ findingId: props.findingId }),
    enabled: props.findingId != null && props.findingId.trim().length > 0,
    staleTime: OPERATOR_QUERY_STALE_MS,
    gcTime: OPERATOR_QUERY_GC_MS,
    retry: false,
  });
  const advisoryInstance = instancesQuery.data?.[0] ?? null;
  useEffect(() => {
    if (resolvedPathId == null || resolvedPathId.trim().length === 0) {
      setPilotDisposition(null);
      return;
    }

    let cancelled = false;

    void loadSecureNowPilotDispositionForPath(resolvedPathId).then((loaded) => {
      if (!cancelled) {
        setPilotDisposition(loaded?.record ?? null);
      }
    });

    return () => {
      cancelled = true;
    };
  }, [resolvedPathId]);
  const decisionReadiness = pathQuery.data != null
    ? buildPathDecisionReadiness(pathQuery.data, pathRankQuery.data ?? null, advisoryInstance)
    : null;
  const verificationStatusLabel = decisionReadiness == null
    ? null
    : decisionReadiness.verificationStatus.startsWith("No remediation instance linked")
      ? "No remediation instance is linked; verification has not started."
      : decisionReadiness.verificationStatus.startsWith("Verification snapshot recorded")
        ? "Verification is recorded on a snapshot."
        : "A remediation is recorded without a verification snapshot.";
  const hasSelection = props.findingId != null || props.pathIdOverride != null;
  const isLoadingFinding = props.findingId != null && findingQuery.isLoading;
  const isLoadingPath = resolvedPathId != null && pathQuery.isLoading;
  const subjectLabel = resolvePathInspectSubjectLabel({
    findingId: props.findingId,
    selectedFinding,
    selectedPath,
  });

  useEffect(() => {
    setExplanation(null);
    setExplanationError(null);
    setIsGeneratingExplanation(false);
    setExplanationGeneratedAt(null);

    return () => {
      explanationRequestId.current += 1;
    };
  }, [resolvedPathId]);

  async function generateExplanation() {
    if (resolvedPathId == null) {
      return;
    }

    const requestId = ++explanationRequestId.current;
    setExplanationError(null);
    setIsGeneratingExplanation(true);

    try {
      const result = await buildSecurityEvidencePathExplanation(resolvedPathId, {
        useSimulator: useSimulatorForExplanation,
        allowInsufficientEvidence: false,
      });

      if (requestId !== explanationRequestId.current) {
        return;
      }

      if (!result.succeeded || result.explanation == null) {
        setExplanation(null);
        setExplanationError(result.errorMessage ?? SECURENOW_PATH_INSPECT_EXPLANATION_ERROR);
        return;
      }

      setExplanation(result.explanation);
      setExplanationGeneratedAt(parseSecurityEvidencePathStoredUtc(result.explanation.createdUtc));
    } catch {
      if (requestId === explanationRequestId.current) {
        setExplanation(null);
        setExplanationError(SECURENOW_PATH_INSPECT_EXPLANATION_ERROR);
      }
    } finally {
      if (requestId === explanationRequestId.current) {
        setIsGeneratingExplanation(false);
      }
    }
  }

  return (
    <section
      id={props.id}
      ref={props.panelRef}
      tabIndex={-1}
      className={cn(
        "space-y-4 rounded-md border border-border border-l-4 border-l-[var(--al-accent-interactive)] bg-muted/20 p-4 outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2",
        hasSelection ? "shadow-sm" : undefined,
      )}
      aria-label={SECURENOW_PATH_INSPECT_PANEL_TITLE}
      data-testid="security-evidence-path-inspect-panel"
    >
      <header className="space-y-1">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>{SECURENOW_PATH_INSPECT_PANEL_TITLE}</h2>
          {props.showFocusPathInspectShortcutHint ? (
            <span
              className={cn("inline-flex items-center gap-1", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="security-evidence-path-inspect-focus-shortcut-hint"
            >
              Focus <ShortcutHint shortcut="alt+i" />
            </span>
          ) : null}
        </div>
        <p className={OPERATOR_TYPOGRAPHY.helper}>{SECURENOW_PATH_INSPECT_PANEL_LEAD}</p>
        <>
          <SecureNowCuttingEdgeSubstrateAuto testId="path-inspect-cutting-edge-substrate" />
          <SecureNowAgentReadinessSubstrateAuto testId="path-inspect-agent-readiness-substrate" />
        </>
        {resolvedPathId != null ? (
          <SecureNowInfraPartialCaptureStrip
            testId="security-evidence-path-inspect-partial-capture"
            middleLine={PATH_INSPECT_PARTIAL_CAPTURE_LINE}
            cloudConnectionsTestId="security-evidence-path-inspect-partial-capture-cloud"
            extractUploadTestId="security-evidence-path-inspect-partial-capture-extract"
          />
        ) : null}
        <SecureNowPathInspectAssignedPacksLine />
        {resolvedPathId != null && agentExecutionModeLine !== null ? (
          <p
            className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="security-evidence-path-inspect-execution-mode-header"
          >
            {agentExecutionModeLine}
          </p>
        ) : null}
        {subjectLabel != null ? (
          <p
            className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}
            aria-live="polite"
            data-testid="security-evidence-path-inspect-subject"
          >
            Selected subject: {subjectLabel}
          </p>
        ) : null}
        {resolvedPathId != null && secureNowSyntheticFixtureDisciplineForPathId(resolvedPathId) !== null ? (
          <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-fixture-discipline">
            {secureNowSyntheticFixtureDisciplineForPathId(resolvedPathId)}
          </p>
        ) : null}
        {resolvedPathId != null ? (
          <p className={cn("m-0 flex flex-wrap items-center gap-3", OPERATOR_TYPOGRAPHY.helper)}>
            <SecureNowPinPathButton pathId={resolvedPathId} />
            <Link
              href={`/administration/securenow-sponsor-path?pathId=${encodeURIComponent(resolvedPathId)}`}
              className={OPERATOR_LINK.inline}
              data-testid="security-evidence-path-sponsor-link"
            >
              Sponsor page for this path
            </Link>
          </p>
        ) : null}
      </header>

      {hasSelection === false ? (
        props.selectPromptPreset != null ? (
          <EnterpriseCompactEmptyState {...props.selectPromptPreset} />
        ) : (
          <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="security-evidence-path-inspect-select-hint">
            {props.hasInventoryRows === true
              ? SECURENOW_PATH_INSPECT_SELECT_FINDING_HINT
              : "Upload inventory and extract relationships before path inspect can show ranked rows."}
          </p>
        )
      ) : isLoadingFinding || isLoadingPath ? (
        <p className={OPERATOR_TYPOGRAPHY.helper}>{SECURENOW_PATH_INSPECT_LOADING}</p>
      ) : findingQuery.isError || pathQuery.isError ? (
        <>
          <OperatorErrorRecoveryContract
            presentation={pathInspectDetailLoadErrorRecovery()}
            testId="security-evidence-path-inspect-error-recovery"
          />
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => {
              void findingQuery.refetch();
              void pathQuery.refetch();
            }}
            data-testid="security-evidence-path-inspect-retry"
          >
            Retry path inspect
          </Button>
        </>
      ) : resolvedPathId == null ? (
        <p className={OPERATOR_TYPOGRAPHY.body} data-testid="security-evidence-path-inspect-empty">
          {SECURENOW_PATH_INSPECT_EMPTY_NO_PATH}
        </p>
      ) : pathQuery.data == null ? (
        <OperatorErrorRecoveryContract
          presentation={pathInspectDetailLoadErrorRecovery()}
          testId="security-evidence-path-inspect-empty-error-recovery"
        />
      ) : (
        <>
          <InspectSelectionIdentityHeader
            findingSummary={selectedFinding}
            pathSummary={selectedPath}
            findingId={props.findingId}
            pathId={resolvedPathId}
            verificationId={advisoryInstance?.verificationSnapshotId ?? advisoryInstance?.instanceId ?? null}
          />
          <RemediationFactoryRankedPathAskHandoff
            testId="security-evidence-path-inspect-ranked-path-ask"
            snapshotId={pathQuery.data.snapshotId ?? null}
            securityEvidencePathId={resolvedPathId}
            disabled={partialCapture}
          />
          {props.linkedRunId != null
          && props.linkedRunId.trim().length > 0
          && pathQuery.data.snapshotId != null
          && pathQuery.data.snapshotId.trim().length > 0 ? (
            <PathInspectSnapshotEvidenceContradiction
              snapshotId={pathQuery.data.snapshotId.trim()}
              linkedRunId={props.linkedRunId.trim()}
            />
          ) : null}
          <div className="flex flex-wrap items-center gap-2">
            <StatusTag kind="neutral" label={formatSecurityEvidencePathKindLabel(pathQuery.data.pathKind)} title={pathQuery.data.pathKind} />
            <StatusTag
              kind={securityEvidencePathConfidenceBandStatusKind(pathQuery.data.pathConfidenceBand)}
              label={formatSecurityEvidencePathConfidenceBandLabel(pathQuery.data.pathConfidenceBand)}
            />
            <SecureNowAiAgentExposureStatusTags
              title={findingQuery.data?.title ?? null}
              metadata={findingQuery.data?.metadata ?? null}
            />
            <PathConfidenceWhy band={pathQuery.data.pathConfidenceBand} />
            <PathBandWeakestHopLimitNote pathBand={pathQuery.data.pathConfidenceBand} weakestHop={pathQuery.data.weakestHop} />
          </div>
          <SecurityEvidencePathAuthorityNotice
            authority={
              findingQuery.data?.stateAwarePathAuthority
              ?? pathRankQuery.data?.stateAwarePathAuthority
              ?? pathQuery.data?.stateAwarePathAuthority
            }
            testId="security-evidence-path-finding-authority-withhold"
          />

          {decisionReadiness != null ? (
            <div className="space-y-2 rounded border border-border bg-muted/30 p-3" data-testid="security-evidence-path-decision-readiness">
              <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>Evidence-to-action readiness</h3>
              <StatusTag kind={decisionReadiness.status === "READY_FOR_REVIEW" ? "neutral" : "needs-attention"}
                label={decisionReadiness.status === "READY_FOR_REVIEW" ? "Ready for operator review" : "Verify evidence before action"} />
              {decisionReadiness.issues.length > 0 ? (
                <ul className="list-disc space-y-1 pl-5" data-testid="security-evidence-path-evidence-issues">
                  {decisionReadiness.issues.map((issue) => <li key={issue} className={OPERATOR_TYPOGRAPHY.helper}>{issue}</li>)}
                </ul>
              ) : null}
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                Affected assets with resource IDs: {decisionReadiness.affectedAssetIds.length > 0
                  ? decisionReadiness.affectedAssetIds.join(", ") : "none identified in path hops"}
              </p>
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="security-evidence-path-verification-status">
                {verificationStatusLabel}
              </p>
              {props.findingId != null ? (
                <Link className={OPERATOR_LINK.inline} href={buildRemediationWorkbenchHref({
                  findingId: props.findingId, snapshotId: pathQuery.data.snapshotId,
                  instanceId: advisoryInstance?.instanceId,
                })}>Review remediation and verification</Link>
              ) : null}
            </div>
          ) : null}

          {pilotDisposition != null && resolvedPathId != null ? (
            <div
              className="space-y-2 rounded border border-border bg-muted/30 p-3"
              data-testid="security-evidence-path-pilot-disposition"
            >
              <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>Saved path disposition</h3>
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
                {pilotDisposition.outcome}: {pilotDisposition.rationale}
              </p>
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                {SECURENOW_PILOT_DISPOSITION_STORAGE_DISCIPLINE}
              </p>
              {pilotDisposition.outcome === "Stop" ? (
                <SecureNowPilotStopItsmHandoffBlock
                  pathId={resolvedPathId}
                  rationale={pilotDisposition.rationale}
                  findingId={props.findingId}
                  snapshotId={pathQuery.data?.snapshotId}
                  handoffTestId="security-evidence-path-pilot-stop-itsm-handoff"
                />
              ) : null}
              <Link
                className={OPERATOR_LINK.inline}
                href={`/administration/securenow-pilot-decision?pathId=${encodeURIComponent(resolvedPathId)}`}
              >
                Open pilot decision record
              </Link>
            </div>
          ) : null}

          {pathRankQuery.isLoading ? (
            <p className={OPERATOR_TYPOGRAPHY.helper}>{SECURENOW_PATH_INSPECT_RANK_LOADING}</p>
          ) : pathRankQuery.isError ? (
            <>
              <OperatorErrorRecoveryContract
                presentation={pathInspectRankLoadErrorRecovery()}
                testId="security-evidence-path-rank-error-recovery"
              />
              <Button type="button" variant="outline" size="sm" onClick={() => void pathRankQuery.refetch()}>
                Retry path inspect
              </Button>
            </>
          ) : pathRankQuery.data != null ? (
            <PathRankSection rank={pathRankQuery.data} />
          ) : null}

          <RecommendedActionSection path={pathQuery.data} rank={pathRankQuery.data ?? null} />

          <PathExplanationSection
            pathId={resolvedPathId}
            pathKind={pathQuery.data.pathKind}
            targetLabel={`Path ${resolvedPathId}`}
            explanation={explanation}
            explanationError={explanationError}
            isGenerating={isGeneratingExplanation}
            useSimulator={useSimulatorForExplanation}
            agentExecutionModeLine={agentExecutionModeLine}
            generatedAt={explanationGeneratedAt}
            nextStoredPathRankContext={pathRankQuery.data?.nextStoredPathRankContext ?? null}
            onGenerate={generateExplanation}
          />

          <div
            className="rounded border border-border bg-muted/30 p-3"
            data-testid="security-evidence-path-architect-sentence"
          >
            <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>{SECURENOW_PATH_INSPECT_ARCHITECT_SENTENCE_TITLE}</h3>
            <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.body)}>
              {(pathQuery.data.explanationTemplate?.architectSentence?.trim() ?? "").length > 0
                ? pathQuery.data.explanationTemplate!.architectSentence!.trim()
                : "Architect path summary was not stored."}
            </p>
          </div>

          {pathQuery.data.weakestHop != null ? (
            <div
              className="rounded border border-border bg-muted/30 p-3"
              data-testid="security-evidence-path-weakest-hop-callout"
            >
              <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>{SECURENOW_PATH_INSPECT_WEAKEST_HOP_TITLE}</h3>
              <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
                {securityEvidencePathConfidenceBandCode(pathQuery.data.weakestHop.hopConfidenceBand).length === 0
                  ? "This is the stored weakest hop. Evidence strength was not stored."
                  : "This is the stored weakest hop."}
              </p>
              <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.body)}>
                {formatSecurityEvidencePathHopCalloutPrefix(pathQuery.data.weakestHop.hopOrdinal)}{" "}
                {formatSecurityEvidencePathRelationshipLabel(pathQuery.data.weakestHop.edgeType)}
              </p>
              <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
                {formatSecurityEvidenceProvenanceKindLabel(pathQuery.data.weakestHop.provenanceKind)} ·{" "}
                {formatSecurityEvidencePathConfidenceBandLabel(pathQuery.data.weakestHop.hopConfidenceBand)}
              </p>
              <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.body)}>
                {pathQuery.data.weakestHop.reason.trim().length > 0
                  ? pathQuery.data.weakestHop.reason
                  : "Weakest-hop reason was not stored."}
              </p>
            </div>
          ) : null}

          {pathQuery.data.hops.length > 0 ? (
            <PathHopsTable
              hops={pathQuery.data.hops}
              weakestHopOrdinal={pathQuery.data.weakestHopOrdinal}
              snapshotId={pathQuery.data.snapshotId}
              linkedRunId={props.linkedRunId}
            />
          ) : (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="security-evidence-path-hops-empty"
            >
              No hops were stored.
            </p>
          )}

          {pathQuery.data.relatedCutPoints.length > 0 ? (
            <div className="space-y-2" data-testid="security-evidence-path-cut-points">
              <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>{SECURENOW_PATH_INSPECT_CUT_POINTS_TITLE}</h3>
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>Where you could break this path.</p>
              <p
                className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="securenow-path-change-impact-discipline"
              >
                {SECURENOW_PATH_INSPECT_CHANGE_IMPACT_DISCIPLINE}
              </p>
              <p
                className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="securenow-path-framework-theme"
              >
                {SECURENOW_PATH_INSPECT_FRAMEWORK_THEME}{" "}
                <Link className={OPERATOR_LINK.inline} href={SECURENOW_PATH_INSPECT_EXPECTATION_KEYS_HREF}>
                  View expectation keys in Standards and rules
                </Link>
              </p>
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="securenow-path-expectation-keys-wk21">
                {SECURENOW_PATH_INSPECT_EXPECTATION_KEYS_LINE}
              </p>
              <ul className="space-y-2">
                {pathQuery.data.relatedCutPoints.map((cutPoint) => {
                  const resourceId = formatSecurityEvidenceCutPointResourceNameLabel(cutPoint);
                  const cutSummaryLine = formatSecurityEvidencePathCutPointExplanationSummaryDisplay(cutPoint);

                  return (
                  <li
                    key={cutPoint.cutPointId}
                    className="rounded border border-border p-3"
                    data-testid={`security-evidence-path-cut-point-${cutPoint.cutPointId}`}
                  >
                    <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>
                      {formatCutPointHeadline(cutPoint)}
                    </p>
                    {cutSummaryLine !== null ? (
                      <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>{cutSummaryLine}</p>
                    ) : null}
                    <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
                      {cutPoint.suggestedPatternKey != null && cutPoint.suggestedPatternKey.trim().length > 0
                        ? `Pattern: ${cutPoint.suggestedPatternKey}`
                        : SECURITY_EVIDENCE_PATH_PATTERN_NOT_STORED}
                    </p>
                    {resourceId.length > 0 ? (
                      <p className={cn("m-0 mt-1 inline-flex flex-wrap items-center gap-1", OPERATOR_TYPOGRAPHY.helper)}>
                        Resource id: <span className="font-mono text-xs">{resourceId}</span>
                        <CopyIdButton value={resourceId} aria-label="Copy cut-point resource id" />
                      </p>
                    ) : null}
                  </li>
                  );
                })}
              </ul>
            </div>
          ) : null}

          <div className="space-y-2" data-testid="security-evidence-path-what-could-break">
            <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>What could break</h3>
            {pathQuery.data.relatedCutPoints
              .map((cutPoint) => formatSecurityEvidencePathCutPointExplanationSummaryDisplay(cutPoint))
              .filter((summary): summary is string => summary !== null && summary.length > 0).length > 0 ? (
              <ul className="m-0 list-disc space-y-1 pl-5">
                {pathQuery.data.relatedCutPoints
                  .filter((cutPoint) => formatSecurityEvidencePathCutPointExplanationSummaryDisplay(cutPoint) !== null)
                  .map((cutPoint) => (
                    <li key={cutPoint.cutPointId} className={OPERATOR_TYPOGRAPHY.body}>
                      {formatSecurityEvidencePathCutPointExplanationSummaryDisplay(cutPoint)}
                    </li>
                  ))}
              </ul>
            ) : (
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                No cut-point summaries are cited. Blast radius prose stays in Path rank when recorded.
              </p>
            )}
          </div>

          {pathQuery.data.routing.length > 0 ? (
            <div className="space-y-2" data-testid="security-evidence-path-routing">
              <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>{SECURENOW_PATH_INSPECT_ROUTING_TITLE}</h3>
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                These rows name who the path cites. They are not new assignments.
              </p>
              <EnterpriseTable ariaLabel={SECURENOW_PATH_INSPECT_ROUTING_TITLE}>
                <EnterpriseTableHead>
                  <EnterpriseTableRow>
                    <EnterpriseTableHeaderCell>
                      <span>Role</span>
                      <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                        The responsibility the path cites.
                      </span>
                    </EnterpriseTableHeaderCell>
                    <EnterpriseTableHeaderCell>
                      <span>Owner</span>
                      <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                        Who the path cites for that role.
                      </span>
                    </EnterpriseTableHeaderCell>
                    <EnterpriseTableHeaderCell>
                      <span>Provenance</span>
                      <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                        Where this routing citation came from.
                      </span>
                    </EnterpriseTableHeaderCell>
                  </EnterpriseTableRow>
                </EnterpriseTableHead>
                <EnterpriseTableBody>
                  {pathQuery.data.routing.map((row) => (
                    <EnterpriseTableRow key={`${row.role}-${row.principalId ?? row.displayName ?? row.sourceReference}`}>
                      <EnterpriseTableCell>{formatSecurityEvidencePathRoutingRoleLabel(row.role)}</EnterpriseTableCell>
                      <EnterpriseTableCell>
                        {row.displayName !== null && row.displayName !== undefined && row.displayName.trim().length > 0
                          ? row.displayName.trim()
                          : row.principalId !== null && row.principalId !== undefined && row.principalId.trim().length > 0
                            ? (
                              <span className="space-y-0.5">
                                <span className="block">Display name was not stored.</span>
                                <span className={cn("block", OPERATOR_TYPOGRAPHY.helper)}>
                                  Principal: {row.principalId.trim()}
                                </span>
                              </span>
                            )
                            : "Owner was not stored"}
                      </EnterpriseTableCell>
                      <EnterpriseTableCell>{formatSecurityEvidencePathRoutingProvenanceKindLabel(row.provenanceKind)}</EnterpriseTableCell>
                    </EnterpriseTableRow>
                  ))}
                </EnterpriseTableBody>
              </EnterpriseTable>
            </div>
          ) : (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="security-evidence-path-routing-empty"
            >
              No routing citations were stored.
            </p>
          )}

          {advisoryInstance != null && props.findingId != null ? (
            <div className="space-y-1" data-testid="security-evidence-path-workbench-handoff">
              <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
                Opens the remediation workbench — draft and execute remediation instances; changes advisory remediation
                state (not sealed review records).
              </p>
              <Link
                className={OPERATOR_LINK.inline}
                href={buildRemediationWorkbenchHref({
                  findingId: props.findingId,
                  instanceId: advisoryInstance.instanceId,
                })}
                data-testid="security-evidence-path-advisory-instance-link"
              >
                {SECURENOW_PATH_INSPECT_ADVISORY_INSTANCE_LINK}
              </Link>
            </div>
          ) : null}
        </>
      )}
    </section>
  );
}
