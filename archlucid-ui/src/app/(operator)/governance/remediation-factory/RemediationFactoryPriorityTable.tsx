"use client";

import Link from "next/link";

import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeaderCell,
  EnterpriseTableInteractiveRow,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { StatusTag } from "@/components/ui/status-tag";
import type { RemediationPrioritizedFinding } from "@/lib/remediation-factory-types";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens-shell-typography";
import { buildRemediationWorkbenchHref } from "@/lib/infra-evidence/infra-evidence-workbench-url";
import {
  formatRemediationPriorityWhenBandForQueueRow,
  REMEDIATION_PRIORITY_WHEN_HEADER_HELPER,
  resolveRemediationPriorityQueueRankOrder,
} from "@/lib/remediation-priority-when-band";

import {
  SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL,
  SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL,
} from "@/lib/product-line/securenow-ai-agent-exposure";
import { remediationFactoryRankedFindingMatchesSelectedFindingId } from "./remediation-factory-ranked-path-view-counts";

export const REMEDIATION_CONTROL_ID_NOT_STORED = "Control id was not stored.";

function formatRemediationPriorityControlId(controlId: string | null | undefined): string {
  if (controlId === null || controlId === undefined || controlId.trim().length === 0) {
    return REMEDIATION_CONTROL_ID_NOT_STORED;
  }

  return controlId;
}
import { cn } from "@/lib/utils";

import { RemediationFactoryPatternKeyCell } from "./RemediationFactoryPatternKeyCell";
import { RemediationPriorityReasonCell } from "./RemediationPriorityReasonCell";
import { RemediationPriorityResourceCell } from "./RemediationPriorityResourceCell";
import { RemediationPrioritySortKeyDisclosure } from "./RemediationPrioritySortKeyDisclosure";

export function RemediationFactoryPriorityTable(props: {
  readonly rows: ReadonlyArray<RemediationPrioritizedFinding>;
  readonly selectedFindingId: string | null;
  readonly onSelect: (findingId: string) => void;
  readonly scopeLabel: string;
  readonly totalCount: number;
  readonly workbenchSnapshotId: string | null;
  readonly productLine: ProductLineId;
}) {
  const showing = props.rows.length;

  return (
    <div className="space-y-2">
      <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="remediation-factory-priority-scope">
        {props.scopeLabel} · Showing top {showing} of {props.totalCount} ranked findings
      </p>
      <EnterpriseTable ariaLabel="Remediation priority queue" role="grid">
        <EnterpriseTableHead>
          <EnterpriseTableRow>
            <EnterpriseTableHeaderCell>
              <span>Rank</span>
              <span
                className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}
                data-testid="remediation-factory-priority-rank-header-helper"
              >
                This rank is the SecureNow finding queue, not the path list.
              </span>
            </EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>Resource</EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>
              <span>When</span>
              <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                {REMEDIATION_PRIORITY_WHEN_HEADER_HELPER}
              </span>
            </EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>
              <span>Score</span>
              <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                Sort key for this queue. Not a percentage.
              </span>
            </EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>
              <span>Control</span>
              <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                The control this finding cites.
              </span>
            </EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>
              <span>Pattern</span>
              <span className={cn("ml-2 font-normal", OPERATOR_TYPOGRAPHY.helper)}>
                A named finding pattern. The key stays with the finding.
              </span>
            </EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>Summary</EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>Workbench</EnterpriseTableHeaderCell>
          </EnterpriseTableRow>
        </EnterpriseTableHead>
        <EnterpriseTableBody>
          {props.rows.map((row, rowIndex) => {
            const storedRankOrder = row.rankOrder;
            const oneBasedRowIndex = rowIndex + 1;
            const queueRankOrder = resolveRemediationPriorityQueueRankOrder(storedRankOrder, oneBasedRowIndex);
            const selected = remediationFactoryRankedFindingMatchesSelectedFindingId(row.findingId, props.selectedFindingId);

            return (
              <EnterpriseTableInteractiveRow
                key={row.findingId}
                data-testid={`remediation-priority-row-${row.findingId}`}
                data-remediation-factory-row-id={row.findingId}
                selected={selected}
                onActivate={() => props.onSelect(row.findingId)}
              >
                <EnterpriseTableCell className="tabular-nums text-right">
                  <span className="inline-flex items-center gap-2">
                    {storedRankOrder ?? queueRankOrder}
                    {row.aiAgentExposure === true ? (
                      <StatusTag
                        kind="needs-attention"
                        label={SECURENOW_AI_AGENT_EXPOSURE_STATUS_LABEL}
                        data-testid={`remediation-priority-ai-exposure-${row.findingId}`}
                      />
                    ) : null}
                    {row.aiRetrievalStoreWriteExposure === true ? (
                      <StatusTag
                        kind="needs-attention"
                        label={SECURENOW_AI_RETRIEVAL_WRITE_EXPOSURE_STATUS_LABEL}
                        data-testid={`remediation-priority-retrieval-write-${row.findingId}`}
                      />
                    ) : null}
                    {row.aiEgressExposure === true ? (
                      <StatusTag
                        kind="needs-attention"
                        label={SECURENOW_AI_EGRESS_EXPOSURE_STATUS_LABEL}
                        data-testid={`remediation-priority-ai-egress-${row.findingId}`}
                      />
                    ) : null}
                    {row.aiDeclaredInfluenceExposure === true ? (
                      <StatusTag
                        kind="needs-attention"
                        label={SECURENOW_AI_DECLARED_INFLUENCE_EXPOSURE_STATUS_LABEL}
                        data-testid={`remediation-priority-declared-influence-${row.findingId}`}
                      />
                    ) : null}
                    {selected ? <StatusTag kind="ready" label="Inspecting" /> : null}
                  </span>
                </EnterpriseTableCell>
                <RemediationPriorityResourceCell findingId={row.findingId} cloudResourceId={row.cloudResourceId} />
                <EnterpriseTableCell>
                  {formatRemediationPriorityWhenBandForQueueRow(storedRankOrder, oneBasedRowIndex)}
                </EnterpriseTableCell>
                <EnterpriseTableCell>
                  <RemediationPrioritySortKeyDisclosure findingId={row.findingId} totalScore={row.totalScore} />
                </EnterpriseTableCell>
                <EnterpriseTableCell>{formatRemediationPriorityControlId(row.controlId)}</EnterpriseTableCell>
                <EnterpriseTableCell>
                  <RemediationFactoryPatternKeyCell
                    findingId={row.findingId}
                    patternKey={row.patternKey}
                    productLine={props.productLine}
                    emptyLabel="Name not recorded"
                  />
                </EnterpriseTableCell>
                <RemediationPriorityReasonCell
                  findingId={row.findingId}
                  breakdownJson={row.breakdownJson}
                  explanationSummary={row.explanationSummary}
                  stateAwarePathAuthority={row.stateAwarePathAuthority}
                />
                <EnterpriseTableCell>
                  <Link
                    className={OPERATOR_LINK.inline}
                    data-testid={`remediation-priority-workbench-${row.findingId}`}
                    href={buildRemediationWorkbenchHref({
                      findingId: row.findingId,
                      cloudResourceId: row.cloudResourceId ?? undefined,
                      snapshotId: props.workbenchSnapshotId ?? undefined,
                    })}
                    onClick={(event) => {
                      event.stopPropagation();
                    }}
                  >
                    Open remediation workbench
                  </Link>
                </EnterpriseTableCell>
              </EnterpriseTableInteractiveRow>
            );
          })}
        </EnterpriseTableBody>
      </EnterpriseTable>
    </div>
  );
}
