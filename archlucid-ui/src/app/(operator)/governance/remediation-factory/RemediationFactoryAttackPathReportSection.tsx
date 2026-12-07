"use client";

import { useMemo, type ReactNode } from "react";
import Link from "next/link";
import { usePathname, useSearchParams } from "next/navigation";

import { FatalPageReportProblemSupportRow } from "@/components/support/FatalPageReportProblemAction";
import { OperatorErrorRecoveryContract } from "@/components/usability/OperatorErrorRecoveryContract";
import { RefreshButton } from "@/components/ui/refresh-button";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeaderCell,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens-shell-typography";
import { remediationFactoryAttackPathReportErrorRecovery } from "@/lib/remediation-factory/remediation-factory-error-recovery";
import type { SecurityEvidencePathAttackPathReport } from "@/lib/security-evidence-path-types";
import { cn } from "@/lib/utils";

import {
  REMEDIATION_FACTORY_ATTACK_PATH_LOADING,
  REMEDIATION_FACTORY_ATTACK_PATH_REPORT_LEAD,
  REMEDIATION_FACTORY_ATTACK_PATH_REPORT_TITLE,
  REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_EMPTY,
  REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_TITLE,
  REMEDIATION_FACTORY_ATTACK_PATH_VULNERABLE_TITLE,
} from "./remediation-factory-attack-path-report-copy";
import {
  formatRemediationFactoryAttackPathOverflowLine,
  remediationFactoryWholePathCount,
} from "@/lib/remediation-factory/remediation-factory-attack-path-overflow-honesty-copy";
import { INFRASTRUCTURE_ASK_EVIDENCE_ROW_CAP_LINE } from "@/lib/infra-evidence/infrastructure-ask-ranked-path-honesty-copy";
import { SecureNowPartialCaptureRecoveryParagraph } from "@/components/product-line/SecureNowPartialCaptureRecoveryLinks";
import { SecureNowCuttingEdgeSubstrateAuto } from "@/components/product-line/SecureNowCuttingEdgeSubstrateAuto";
import { SecureNowAgentReadinessSubstrateAuto } from "@/components/product-line/SecureNowAgentReadinessSubstrateAuto";
import { REMEDIATION_FACTORY_ATTACK_PATH_PARTIAL_RERANK_LINE } from "@/lib/remediation-factory/remediation-factory-attack-path-partial-rerank-copy";
import { REMEDIATION_FACTORY_ATTACK_PATH_TABLE_PARTIAL_CAPTURE_LINE } from "@/lib/remediation-factory/remediation-factory-attack-path-table-partial-capture-copy";
import { REMEDIATION_FACTORY_ATTACK_PATH_TABLE_PARTIAL_CAPTURE_NOT_LOAD_FAILURE_LINE } from "@/lib/remediation-factory/remediation-factory-attack-path-table-partial-capture-not-load-failure-copy";
import { REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_ONLY_PARTIAL_LINE } from "@/lib/remediation-factory/remediation-factory-attack-path-unevaluated-only-partial-copy";
import { REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_ONLY_NOT_LOAD_FAILURE_LINE } from "@/lib/remediation-factory/remediation-factory-attack-path-unevaluated-only-not-load-failure-copy";
import { REMEDIATION_FACTORY_ATTACK_PATH_REPORT_LOAD_FAILURE_PARTIAL_CAPTURE_LINE } from "@/lib/remediation-factory/remediation-factory-attack-path-report-load-failure-partial-capture-copy";
import { REMEDIATION_FACTORY_ATTACK_PATH_DIAGRAM_FILTER_EMPTY_PARTIAL_CAPTURE_LINE } from "@/lib/remediation-factory/remediation-factory-attack-path-diagram-filter-empty-partial-capture-copy";
import { ATTACK_PATH_REPORT_DIAGRAM_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/remediation-factory/attack-path-report-diagram-filter-empty-not-load-failure-copy";
import { ATTACK_PATH_REPORT_VULNERABLE_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/remediation-factory/attack-path-report-vulnerable-empty-not-load-failure-copy";
import { ATTACK_PATH_REPORT_UNEVALUATED_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/remediation-factory/attack-path-report-unevaluated-empty-not-load-failure-copy";
import {
  attackPathReportPathChipOverflowLine,
  formatAttackPathReportPathChipLabel,
} from "@/lib/remediation-factory/attack-path-report-path-chip-label";
import { RemediationFactoryRankedPathsTable } from "./RemediationFactoryRankedPathsTable";
import {
  ATTACK_PATH_REPORT_DIAGRAM_FILTER_EMPTY,
  ATTACK_PATH_REPORT_NO_SNAPSHOT,
  ATTACK_PATH_REPORT_RANKED_SNAPSHOT_HINT,
} from "./resolve-attack-path-report-snapshot-id";

import { InfraDiagramUnresolvedContradictionReport } from "@/components/infra-evidence/InfraDiagramUnresolvedContradictionReport";
import { AnalysisCoverageNotice } from "@/components/ui/analysis-coverage-notice";
import { canAssertScopedAbsence } from "@/lib/analysis-coverage";

const MAX_PATH_LINKS = 5;

export function RemediationFactoryAttackPathReportSection(props: {
  readonly snapshotId: string | null;
  readonly reportQuery: {
    readonly isLoading: boolean;
    readonly isError: boolean;
    readonly isFetching: boolean;
    readonly isSuccess: boolean;
    readonly refetch: () => Promise<unknown>;
    /**
     * TanStack Query data is `TData | undefined`. The report fetch returns `null`
     * for an empty snapshot id, so live `useQuery` results include `null`.
     */
    readonly data: SecurityEvidencePathAttackPathReport | null | undefined;
  };
  readonly selectedPathId: string | null;
  readonly onSelectPath: (pathId: string) => void;
  readonly awaitingRankedSnapshot: boolean;
  readonly showRankedSnapshotHint: boolean;
  readonly partialCapture?: boolean;
  readonly partialCaptureSnapshotId?: string | null;
  /** Optional architecture run id (URL `runId`) for FND-115 contradiction hydration. */
  readonly linkedRunId?: string | null;
}) {
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const linkedRunIdFromUrl = (searchParams.get("runId") ?? "").trim();
  const linkedRunId = (props.linkedRunId?.trim() || linkedRunIdFromUrl).trim();
  const partialCaptureReturnPath = useMemo(() => {
    const query = searchParams.toString();

    return query.length > 0 ? `${pathname}?${query}` : pathname;
  }, [pathname, searchParams]);

  if (props.snapshotId === null) {
    return (
      <section className="space-y-2" aria-label={REMEDIATION_FACTORY_ATTACK_PATH_REPORT_TITLE} data-testid="attack-path-report-section">
        <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>{REMEDIATION_FACTORY_ATTACK_PATH_REPORT_TITLE}</h2>
        <p className={OPERATOR_TYPOGRAPHY.helper}>{REMEDIATION_FACTORY_ATTACK_PATH_REPORT_LEAD}</p>
        {props.awaitingRankedSnapshot ? (
          <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="attack-path-report-awaiting-ranked">
            {REMEDIATION_FACTORY_ATTACK_PATH_LOADING}
          </p>
        ) : (
          <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="attack-path-report-snapshot-required">
            {ATTACK_PATH_REPORT_NO_SNAPSHOT}
          </p>
        )}
      </section>
    );
  }

  return (
    <section className="space-y-4" aria-label={REMEDIATION_FACTORY_ATTACK_PATH_REPORT_TITLE} data-testid="attack-path-report-section">
      <header className="space-y-1">
        <h2 className={OPERATOR_TYPOGRAPHY.sectionTitle}>{REMEDIATION_FACTORY_ATTACK_PATH_REPORT_TITLE}</h2>
        <p className={OPERATOR_TYPOGRAPHY.helper}>{REMEDIATION_FACTORY_ATTACK_PATH_REPORT_LEAD}</p>
        <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="attack-path-report-ask-row-cap-honesty">
          {INFRASTRUCTURE_ASK_EVIDENCE_ROW_CAP_LINE}
        </p>
        {props.showRankedSnapshotHint ? (
          <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="attack-path-report-ranked-snapshot-hint">
            {ATTACK_PATH_REPORT_RANKED_SNAPSHOT_HINT}
          </p>
        ) : null}
        {props.partialCapture === true ? (
          <SecureNowPartialCaptureRecoveryParagraph
            testId="attack-path-report-partial-capture"
            partialCaptureSnapshotId={props.partialCaptureSnapshotId ?? null}
            returnPath={partialCaptureReturnPath}
            middleLine={REMEDIATION_FACTORY_ATTACK_PATH_PARTIAL_RERANK_LINE}
            cloudConnectionsTestId="attack-path-report-partial-capture-cloud-connections"
            extractUploadTestId="attack-path-report-partial-capture-extract-upload"
          />
        ) : null}
        <>
          <SecureNowCuttingEdgeSubstrateAuto testId="attack-path-cutting-edge-substrate" />
          <SecureNowAgentReadinessSubstrateAuto testId="attack-path-agent-readiness-substrate" />
        </>
      </header>

      {props.reportQuery.isLoading ? (
        <p className={OPERATOR_TYPOGRAPHY.helper}>{REMEDIATION_FACTORY_ATTACK_PATH_LOADING}</p>
      ) : props.reportQuery.isError ? (
        <div className="space-y-2" data-testid="attack-path-report-load-failure">
          <OperatorErrorRecoveryContract
            presentation={remediationFactoryAttackPathReportErrorRecovery()}
            testId="attack-path-report-error-recovery"
          />
            <RefreshButton
              busy={props.reportQuery.isFetching}
              label="Retry attack path report"
              data-testid="attack-path-report-retry"
              onClick={() => void props.reportQuery.refetch()}
            />
            <FatalPageReportProblemSupportRow
              surfaceId="compliance-remediation-factory-attack-path-report-read-failed"
              errorTitle="Remediation factory attack path report"
              errorCode="remediation-factory-attack-path-report-load-failed"
              correlationId={null}
              httpStatus={null}
            />
            {props.partialCapture === true ? (
              <SecureNowPartialCaptureRecoveryParagraph
                testId="attack-path-report-load-failure-partial-capture"
                partialCaptureSnapshotId={props.partialCaptureSnapshotId ?? null}
                returnPath={partialCaptureReturnPath}
                middleLine={REMEDIATION_FACTORY_ATTACK_PATH_REPORT_LOAD_FAILURE_PARTIAL_CAPTURE_LINE}
                cloudConnectionsTestId="attack-path-report-load-failure-partial-cloud"
                extractUploadTestId="attack-path-report-load-failure-partial-extract"
              />
            ) : null}
        </div>
        ) : props.reportQuery.isSuccess && props.reportQuery.data ? (
        <>
          <AnalysisCoverageNotice coverage={props.reportQuery.data.analysisCoverage ?? null}
            expectedEvidenceArtifactId={props.reportQuery.data.snapshotId?.toLowerCase() === props.snapshotId.toLowerCase()
              ? props.snapshotId : null} />
          {linkedRunId.length > 0 && props.snapshotId !== null ? (
            <InfraDiagramUnresolvedContradictionReport
              runId={linkedRunId}
              snapshotId={props.snapshotId}
              coverage={props.reportQuery.data.analysisCoverage?.resourceCoverage}
            />
          ) : null}
          <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="attack-path-report-authority-temporal-limit">
            Path ranks describe this inventory snapshot. They do not verify an architecture finding’s evidence timing.
          </p>
          {props.partialCapture === true ? (
            <div className="space-y-1">
              <p
                className={OPERATOR_TYPOGRAPHY.helper}
                data-testid="attack-path-report-table-partial-capture"
              >
                {REMEDIATION_FACTORY_ATTACK_PATH_TABLE_PARTIAL_CAPTURE_LINE}
              </p>
              <p
                className={OPERATOR_TYPOGRAPHY.helper}
                data-testid="attack-path-report-table-partial-capture-not-load-failure"
              >
                {REMEDIATION_FACTORY_ATTACK_PATH_TABLE_PARTIAL_CAPTURE_NOT_LOAD_FAILURE_LINE}
              </p>
            </div>
          ) : null}
          {props.reportQuery.data.vulnerableAttackPaths.length === 0
          && props.reportQuery.data.unevaluatedGroups.length > 0 ? (
            <div className="space-y-1">
              <p
                className={OPERATOR_TYPOGRAPHY.helper}
                data-testid="attack-path-report-unevaluated-only-not-load-failure"
              >
                {REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_ONLY_NOT_LOAD_FAILURE_LINE}
              </p>
              {props.partialCapture === true ? (
                <p
                  className={OPERATOR_TYPOGRAPHY.helper}
                  data-testid="attack-path-report-unevaluated-only-partial"
                >
                  {REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_ONLY_PARTIAL_LINE}
                </p>
              ) : null}
            </div>
          ) : null}
          {props.reportQuery.data.vulnerableAttackPaths.length === 0
          && props.reportQuery.data.unevaluatedGroups.length === 0 ? (
            <div className="space-y-1" data-testid="attack-path-report-diagram-filter-empty">
              <p className={OPERATOR_TYPOGRAPHY.helper}>
                {props.partialCapture !== true && canAssertScopedAbsence(props.reportQuery.data.analysisCoverage)
                  ? ATTACK_PATH_REPORT_DIAGRAM_FILTER_EMPTY
                  : "The report has no paths or unevaluated groups to display. Analysis coverage does not establish that no vulnerable paths exist."}
              </p>
              <p
                className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="attack-path-report-diagram-filter-empty-not-load-failure"
              >
                {ATTACK_PATH_REPORT_DIAGRAM_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE}
              </p>
              {props.partialCapture === true ? (
                <SecureNowPartialCaptureRecoveryParagraph
                  testId="attack-path-report-diagram-filter-empty-partial-capture"
                  partialCaptureSnapshotId={props.partialCaptureSnapshotId ?? null}
                  returnPath={partialCaptureReturnPath}
                  middleLine={REMEDIATION_FACTORY_ATTACK_PATH_DIAGRAM_FILTER_EMPTY_PARTIAL_CAPTURE_LINE}
                  cloudConnectionsTestId="attack-path-report-diagram-filter-empty-partial-cloud"
                  extractUploadTestId="attack-path-report-diagram-filter-empty-partial-extract"
                />
              ) : null}
            </div>
          ) : null}
          <RemediationFactoryAttackPathReportSubsection
            title={REMEDIATION_FACTORY_ATTACK_PATH_VULNERABLE_TITLE}
            emptyTestId="attack-path-report-vulnerable-empty"
            emptyCopy={props.partialCapture !== true && canAssertScopedAbsence(props.reportQuery.data.analysisCoverage)
              ? "No vulnerable paths were found in the evaluated snapshot."
              : "No vulnerable paths are available to display. This does not establish their absence."}
            notLoadFailureTestId="attack-path-report-vulnerable-empty-not-load-failure"
            notLoadFailureLine={ATTACK_PATH_REPORT_VULNERABLE_EMPTY_NOT_LOAD_FAILURE_LINE}
            isEmpty={props.reportQuery.data.vulnerableAttackPaths.length === 0}
          >
            <RemediationFactoryRankedPathsTable
              rows={props.reportQuery.data.vulnerableAttackPaths}
              selectedPathId={props.selectedPathId}
              onSelect={props.onSelectPath}
              scopeLabel="Attack path report · vulnerable"
              totalCount={props.reportQuery.data.vulnerableAttackPaths.length}
              page={1}
              pageSize={props.reportQuery.data.vulnerableAttackPaths.length}
              showSortKeyColumn={false}
            />
          </RemediationFactoryAttackPathReportSubsection>

          <RemediationFactoryAttackPathReportSubsection
            title={REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_TITLE}
            emptyTestId="attack-path-report-unevaluated-empty"
            emptyCopy={props.partialCapture !== true && canAssertScopedAbsence(props.reportQuery.data.analysisCoverage)
              ? REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_EMPTY
              : "No unevaluated groups were recorded. Coverage can still be incomplete."}
            notLoadFailureTestId="attack-path-report-unevaluated-empty-not-load-failure"
            notLoadFailureLine={ATTACK_PATH_REPORT_UNEVALUATED_EMPTY_NOT_LOAD_FAILURE_LINE}
            isEmpty={props.reportQuery.data.unevaluatedGroups.length === 0}
          >
            <EnterpriseTable ariaLabel={REMEDIATION_FACTORY_ATTACK_PATH_UNEVALUATED_TITLE} role="grid">
              <EnterpriseTableHead>
                <EnterpriseTableRow>
                  <EnterpriseTableHeaderCell>Reason</EnterpriseTableHeaderCell>
                  <EnterpriseTableHeaderCell>Paths</EnterpriseTableHeaderCell>
                </EnterpriseTableRow>
              </EnterpriseTableHead>
              <EnterpriseTableBody>
                {props.reportQuery.data.unevaluatedGroups.map((group) => (
                  <EnterpriseTableRow key={`${group.reasonCode}-${group.engineName ?? "paths"}`}>
                    <EnterpriseTableCell>
                      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.body)}>{group.whyText}</p>
                      {group.engineName !== null ? (
                        <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
                          Engine: {group.engineName}
                          {group.pathsEmitted !== null ? ` · Paths emitted: ${group.pathsEmitted}` : null}
                        </p>
                      ) : null}
                    </EnterpriseTableCell>
                    <EnterpriseTableCell>
                      {group.pathIds.length === 0 ? (
                        <span className={OPERATOR_TYPOGRAPHY.helper}>—</span>
                      ) : (
                        <UnevaluatedPathLinks
                          pathIds={group.pathIds}
                          pathCount={group.pathCount}
                          onSelectPath={props.onSelectPath}
                        />
                      )}
                    </EnterpriseTableCell>
                  </EnterpriseTableRow>
                ))}
              </EnterpriseTableBody>
            </EnterpriseTable>
          </RemediationFactoryAttackPathReportSubsection>
        </>
      ) : null}
    </section>
  );
}

function RemediationFactoryAttackPathReportSubsection(props: {
  readonly title: string;
  readonly emptyTestId: string;
  readonly emptyCopy: string;
  readonly notLoadFailureTestId?: string;
  readonly notLoadFailureLine?: string;
  readonly isEmpty: boolean;
  readonly children: ReactNode;
}) {
  return (
    <div className="space-y-2">
      <h3 className={OPERATOR_TYPOGRAPHY.cardTitle}>{props.title}</h3>
      {props.isEmpty ? (
        <div className="space-y-1">
          <p className={OPERATOR_TYPOGRAPHY.helper} data-testid={props.emptyTestId}>
            {props.emptyCopy}
          </p>
          {props.notLoadFailureLine !== undefined && props.notLoadFailureTestId !== undefined ? (
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid={props.notLoadFailureTestId}>
              {props.notLoadFailureLine}
            </p>
          ) : null}
        </div>
      ) : (
        props.children
      )}
    </div>
  );
}

function UnevaluatedPathLinks(props: {
  readonly pathIds: ReadonlyArray<string>;
  readonly pathCount: number | null;
  readonly onSelectPath: (pathId: string) => void;
}) {
  const visible = props.pathIds.slice(0, MAX_PATH_LINKS);
  const linkedCount = props.pathIds.length;
  const displayCount = remediationFactoryWholePathCount(props.pathCount, linkedCount);
  const remaining = displayCount - visible.length;
  const overflowLine = formatRemediationFactoryAttackPathOverflowLine(remaining);
  const pathChipOverflowLine = attackPathReportPathChipOverflowLine(props.pathIds);

  return (
    <div className="space-y-1">
      <div className="flex flex-wrap items-center gap-2">
        <span className={OPERATOR_TYPOGRAPHY.helper} data-testid="attack-path-report-stored-path-count">{displayCount}</span>
        {visible.map((pathId) => (
          <Link
            key={pathId}
            href={`#path-${pathId}`}
            className={cn(OPERATOR_LINK.inline, "font-mono text-xs")}
            title={pathId}
            onClick={(event) => {
              event.preventDefault();
              props.onSelectPath(pathId);
            }}
            data-testid={`attack-path-report-path-link-${pathId}`}
          >
            {formatAttackPathReportPathChipLabel(pathId)}
          </Link>
        ))}
        {overflowLine.length > 0 ? (
          <span className={OPERATOR_TYPOGRAPHY.helper} data-testid="attack-path-report-overflow-honesty">
            {overflowLine}
          </span>
        ) : null}
      </div>
      {pathChipOverflowLine !== null ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="attack-path-report-path-chip-overflow">
          {pathChipOverflowLine}
        </p>
      ) : null}
    </div>
  );
}
