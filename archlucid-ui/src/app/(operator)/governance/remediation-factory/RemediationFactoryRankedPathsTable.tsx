"use client";

import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeaderCell,
  EnterpriseTableInteractiveRow,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { Button } from "@/components/ui/button";
import { StatusTag } from "@/components/ui/status-tag";
import {
  formatSecurityEvidencePathConfidenceBandLabel,
  formatSecurityEvidencePathKindLabel,
  formatSecurityEvidencePathRankOrderDisplay,
  securityEvidencePathConfidenceBandStatusKind,
} from "@/lib/security-evidence-path-presentation";
import type { SecurityEvidencePathRankSummary } from "@/lib/security-evidence-path-types";
import { remediationFactoryRankedPathMatchesSelectedPathId } from "./remediation-factory-ranked-path-view-counts";
import { SecurityEvidencePathRankReasonCell } from "@/components/security/SecurityEvidencePathRankReasonCell";
import { SecurityEvidencePathRankSortKeyDisclosure } from "@/components/security/SecurityEvidencePathRankSortKeyDisclosure";
import { SECURENOW_PATH_RANKED_PATHS_TITLE } from "@/lib/product-line/securenow-path-inspect-copy";
import { formatRemediationFactoryRankedPathsScopeCount } from "@/lib/remediation-factory/remediation-factory-ranked-path-page-line";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens-shell-typography";
import { SecureNowPinPathButton } from "@/components/product-line/SecureNowPinPathButton";
import { cn } from "@/lib/utils";
import {
  SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL,
} from "@/lib/product-line/securenow-ai-agent-exposure";

export function RemediationFactoryRankedPathsTable(props: {
  readonly rows: ReadonlyArray<SecurityEvidencePathRankSummary>;
  readonly selectedPathId: string | null;
  readonly onSelect: (pathId: string) => void;
  readonly scopeLabel: string;
  readonly totalCount: number;
  readonly page: number;
  readonly pageSize: number;
  readonly onPageChange?: (page: number) => void;
  readonly pageControlsBusy?: boolean;
  readonly showSortKeyColumn?: boolean;
  readonly showWatchedPathPin?: boolean;
}) {
  const showing = props.rows.length;
  const showSortKeyColumn = props.showSortKeyColumn ?? true;
  const showWatchedPathPin = props.showWatchedPathPin === true;
  const rankSource = showSortKeyColumn ? "Server rank (composite sort)" : "Recorded rank";

  return (
    <div className="space-y-2">
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-factory-ranked-paths-scope">
        {props.scopeLabel} · {rankSource} · {formatRemediationFactoryRankedPathsScopeCount(props.page, showing, props.totalCount)}
      </p>
      {props.totalCount > props.pageSize && props.onPageChange !== undefined ? (
        <div className="flex flex-wrap items-center gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={props.page <= 1 || props.pageControlsBusy === true}
            onClick={() => props.onPageChange?.(props.page - 1)}
            data-testid="remediation-factory-ranked-paths-prev-page"
          >
            Previous page
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={props.page * props.pageSize >= props.totalCount || props.pageControlsBusy === true}
            onClick={() => props.onPageChange?.(props.page + 1)}
            data-testid="remediation-factory-ranked-paths-next-page"
          >
            Next page
          </Button>
        </div>
      ) : null}
      <EnterpriseTable ariaLabel={SECURENOW_PATH_RANKED_PATHS_TITLE} role="grid">
        <EnterpriseTableHead>
          <EnterpriseTableRow>
            <EnterpriseTableHeaderCell>
              <span>Rank</span>
              <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                1 is the first path to inspect.
              </span>
            </EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>
              <span>What this means</span>
              <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                A plain-language summary of why this path is ranked here.
              </span>
            </EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>
              <span>Kind</span>
              <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                The kind of path this row describes.
              </span>
            </EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>
              <span>Band</span>
              <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                Evidence strength for the whole path.
              </span>
            </EnterpriseTableHeaderCell>
            {showWatchedPathPin ? (
              <EnterpriseTableHeaderCell>
                <span>Watch</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                  Browser-local path pin for Home return.
                </span>
              </EnterpriseTableHeaderCell>
            ) : null}
            {showSortKeyColumn ? (
              <EnterpriseTableHeaderCell>
                <span>Score</span>
                <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>Sort key. Not a percentage.</span>
              </EnterpriseTableHeaderCell>
            ) : null}
          </EnterpriseTableRow>
        </EnterpriseTableHead>
        <EnterpriseTableBody>
          {props.rows.map((row) => {
            const selected = remediationFactoryRankedPathMatchesSelectedPathId(row.pathId, props.selectedPathId);

            return (
              <EnterpriseTableInteractiveRow
                key={row.pathId}
                data-testid={`security-evidence-ranked-path-row-${row.pathId}`}
                data-remediation-factory-row-id={row.pathId}
                selected={selected}
                onActivate={() => props.onSelect(row.pathId)}
              >
                <EnterpriseTableCell className="tabular-nums text-right">
                  <span className="inline-flex items-center gap-2">
                    {formatSecurityEvidencePathRankOrderDisplay(row.rankOrder)}
                    {row.aiAgentExposure === true ? (
                      <StatusTag
                        kind="needs-attention"
                        label={SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL}
                        data-testid={`remediation-ranked-path-ai-exposure-${row.pathId}`}
                      />
                    ) : null}
                    {row.aiRetrievalStoreWriteExposure === true ? (
                      <StatusTag
                        kind="needs-attention"
                        label={SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL}
                        data-testid={`remediation-ranked-path-retrieval-write-${row.pathId}`}
                      />
                    ) : null}
                    {row.aiEgressExposure === true ? (
                      <StatusTag
                        kind="needs-attention"
                        label={SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL}
                        data-testid={`remediation-ranked-path-ai-egress-${row.pathId}`}
                      />
                    ) : null}
                    {row.aiDeclaredInfluenceExposure === true ? (
                      <StatusTag
                        kind="needs-attention"
                        label={SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL}
                        data-testid={`remediation-ranked-path-declared-influence-${row.pathId}`}
                      />
                    ) : null}
                    {selected ? <StatusTag kind="ready" label="Inspecting" /> : null}
                  </span>
                </EnterpriseTableCell>
                <SecurityEvidencePathRankReasonCell rank={row} />
                <EnterpriseTableCell title={row.pathKind}>{formatSecurityEvidencePathKindLabel(row.pathKind)}</EnterpriseTableCell>
                <EnterpriseTableCell>
                  <StatusTag
                    kind={securityEvidencePathConfidenceBandStatusKind(row.pathConfidenceBand)}
                    label={formatSecurityEvidencePathConfidenceBandLabel(row.pathConfidenceBand)}
                  />
                  <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.micro)}>
                    Open inspect for weakest-hop band limits.
                  </p>
                </EnterpriseTableCell>
                {showWatchedPathPin ? (
                  <EnterpriseTableCell>
                    <SecureNowPinPathButton pathId={row.pathId} />
                  </EnterpriseTableCell>
                ) : null}
                {showSortKeyColumn ? (
                  <EnterpriseTableCell>
                    <SecurityEvidencePathRankSortKeyDisclosure
                      pathId={row.pathId}
                      compositeSortScore={row.compositeSortScore}
                    />
                  </EnterpriseTableCell>
                ) : null}
              </EnterpriseTableInteractiveRow>
            );
          })}
        </EnterpriseTableBody>
      </EnterpriseTable>
    </div>
  );
}
