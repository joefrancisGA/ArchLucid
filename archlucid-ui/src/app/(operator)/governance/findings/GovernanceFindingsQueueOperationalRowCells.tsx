"use client";

import { cn } from "@/lib/utils";
import Link from "next/link";
import type { ReactElement } from "react";

import { FindingClassificationChip } from "@/components/findings/FindingClassificationChip";
import { FindingSemanticSupportBandChip } from "@/components/findings/FindingSemanticSupportBandChip";
import { useAgentExecutionMode } from "@/hooks/use-agent-execution-mode";
import { governanceQueueRowToSemanticSupportChipFinding } from "@/lib/governance/governance-finding-queue-row-semantic-support";
import { FindingDerivationLine } from "@/components/usability/FindingDerivationLine";
import { FindingCausalMiniChain } from "@/components/usability/FindingCausalMiniChain";
import {
  buildFindingCausalMiniChain,
  findingCausalMiniChainFromGovernanceQueueRow,
} from "@/lib/findings/finding-causal-mini-chain";
import { CopyIdButton } from "@/components/CopyIdButton";
import { FindingEvidenceLinkChip } from "@/components/usability/FindingEvidenceLinkChip";
import { SeverityTag } from "@/components/ui/severity-tag";
import { StatusTag } from "@/components/ui/status-tag";
import {
  EnterpriseTableCell,
} from "@/components/ui/enterprise-table";
import { DESIGN_TOKENS, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { findingDerivationFromGovernanceQueueRow } from "@/lib/findings/finding-derivation-sentence";
import { FindingPolicyTraceabilityBadges } from "@/components/findings/FindingPolicyTraceabilityBadges";
import { POLICY_PACK_INFLUENCE_HONESTY_LINE } from "@/components/reviews/PolicyPackInfluenceHonestyChip";
import { ItsmLinkedTicketStatusChip } from "@/components/findings/ItsmLinkedTicketStatusChip";
import { buildPolicyTraceabilityLinksFromRuleId } from "@/lib/findings/finding-policy-evidence-citations";
import { ARCHITECTURE_RISK_REGISTER_OWNER_NOT_STORED } from "@/lib/architecture/architecture-risk-register-csv";
import { buyerFacingReviewLinkLabelFromRunId } from "@/lib/buyer/buyer-facing-review-title";
import { resolveGovernanceQueueDueDate } from "@/lib/governance/governance-queue-due-date";
import { governanceQueueStatusTagKind, governanceBuyerShowcaseMarker } from "@/components/governance/findings/governance-findings-buyer-labels";
import {
  governanceFindingInspectHref,
  governanceFindingQueuePrimaryInspectHref,
  governanceFindingQueueRowReviewHrefForRow,
  governanceQueueGraphEvidenceHref,
} from "@/components/governance/findings/governance-findings-navigation";
import { governanceQueueDispositionLabel } from "@/lib/architecture/architecture-risk-register-page";
import {
  FINDING_CLASSIFICATION_DECISION_GRADE,
} from "@/lib/findings/review-detail-findings-classification-band";
import {
  GOVERNANCE_FINDINGS_QUEUE_SEVERITY_STICKY_CLASS,
  GOVERNANCE_FINDINGS_QUEUE_TITLE_STICKY_CLASS,
} from "@/lib/governance/governance-queue-sticky-identity";

import {
  GOVERNANCE_QUEUE_DECISION_STATUS_NOT_STORED,
  GOVERNANCE_QUEUE_DECISION_TITLE_NOT_STORED,
  GOVERNANCE_QUEUE_DUE_DATE_NOT_STORED,
  GOVERNANCE_QUEUE_FINDING_STATUS_NOT_STORED,
  GOVERNANCE_QUEUE_FINDING_TITLE_NOT_STORED,
  GOVERNANCE_QUEUE_SEVERITY_NOT_STORED,
} from "@/components/governance/findings/governance-findings-row-omission-copy";

import {
  governanceFindingQueueRowHasDisplayCategory,
  governanceFindingQueueRowHasPolicyRuleId,
  governanceFindingQueueRowHasStoredRunId,
  type GovernanceFindingQueueRow,
} from "./governance-finding-queue-row";

function governanceQueueTitleLabel(row: GovernanceFindingQueueRow): string {
  if (row.title.trim().length > 0) {
    return row.title;
  }

  if (row.recordKind === "decision") {
    return GOVERNANCE_QUEUE_DECISION_TITLE_NOT_STORED;
  }

  return GOVERNANCE_QUEUE_FINDING_TITLE_NOT_STORED;
}

function governanceQueueStatusUsesOmissionCopy(status: string): boolean {
  return (
    status === GOVERNANCE_QUEUE_FINDING_STATUS_NOT_STORED
    || status === GOVERNANCE_QUEUE_DECISION_STATUS_NOT_STORED
  );
}

function formatRiskRegisterUtcLabel(
  utc: string | null | undefined,
  missingLabel: string,
): string {
  const raw = (utc ?? "").trim();

  if (raw.length === 0) {
    return missingLabel;
  }

  const parsed = Date.parse(raw);

  if (Number.isNaN(parsed)) {
    return "Date not readable";
  }

  return new Date(parsed).toLocaleDateString(undefined, {
    year: "numeric",
    month: "short",
    day: "numeric",
  });
}

export function GovernanceFindingsQueueDueCell(props: { readonly row: GovernanceFindingQueueRow }): ReactElement {
  const dueDate = resolveGovernanceQueueDueDate(props.row);

  if (dueDate.kind === "missing") {
    return <span className="text-al-text-secondary">{GOVERNANCE_QUEUE_DUE_DATE_NOT_STORED}</span>;
  }

  if (dueDate.kind === "invalid") {
    return <span className="text-al-text-secondary">Date not readable</span>;
  }

  return (
    <time dateTime={dueDate.utc} className="text-al-text-primary">
      {formatRiskRegisterUtcLabel(dueDate.utc, GOVERNANCE_QUEUE_DUE_DATE_NOT_STORED)}
    </time>
  );
}

export function governanceQueueSeverityCell(
  row: GovernanceFindingQueueRow,
  buyerPolishedShell: boolean,
  severityMeaning?: string,
): ReactElement {
  if (row.recordKind === "decision") {
    return (
      <span className="text-al-text-secondary">
        Severity does not apply to recorded decision rows.
      </span>
    );
  }

  if (row.recordKind === "finding") {
    if (row.severity.trim().length === 0 || row.severity === GOVERNANCE_QUEUE_SEVERITY_NOT_STORED) {
      return <span className="text-al-text-secondary">{GOVERNANCE_QUEUE_SEVERITY_NOT_STORED}</span>;
    }

    return (
      <>
        <SeverityTag severity={row.severity} />
        {severityMeaning ? <span className={cn("ml-2", OPERATOR_TYPOGRAPHY.helper)}>{severityMeaning}</span> : null}
      </>
    );
  }

  return <span className="text-al-text-primary">{row.severity}</span>;
}

export type GovernanceFindingsQueueOperationalRowCellsProps = {
  readonly row: GovernanceFindingQueueRow;
  readonly showInsightDensityScore?: boolean;
  readonly severityMeaning?: string;
  readonly onOpenRow?: () => void;
};

export function GovernanceFindingsQueueOperationalRowCells(props: GovernanceFindingsQueueOperationalRowCellsProps): ReactElement {
  const { row, showInsightDensityScore = false, severityMeaning, onOpenRow } = props;
  const { mode: structuralExecutionMode } = useAgentExecutionMode();
  const graphHref = governanceQueueGraphEvidenceHref(row);
  const evidenceChipHref =
    graphHref ??
    (row.evidenceHref !== undefined && row.evidenceHref.trim().length > 0 ? row.evidenceHref : null);
  const findingDerivation = findingDerivationFromGovernanceQueueRow(row);
  const hasStoredRunId = governanceFindingQueueRowHasStoredRunId(row);
  const findingInspectHref = hasStoredRunId
    ? governanceFindingQueuePrimaryInspectHref(row)
    : null;
  const findingEvidenceTraceHref =
    hasStoredRunId && row.recordKind === "finding"
      ? governanceFindingInspectHref(row.runId, row.findingId)
      : null;
  const semanticSupportChipFinding = governanceQueueRowToSemanticSupportChipFinding(row);

  return (
    <>
      <EnterpriseTableCell className={cn("font-medium text-al-text-primary", GOVERNANCE_FINDINGS_QUEUE_TITLE_STICKY_CLASS)}>
        {findingInspectHref !== null ? (
          <Link
            className={OPERATOR_LINK.inline}
            href={findingInspectHref}
            prefetch={false}
            onClick={onOpenRow}
          >
            {governanceQueueTitleLabel(row)}
          </Link>
        ) : (
          <span className="text-al-text-primary">{governanceQueueTitleLabel(row)}</span>
        )}
        {row.recordKind === "finding" && governanceFindingQueueRowHasPolicyRuleId(row) ? (
          <div className="mt-1">
            <FindingPolicyTraceabilityBadges
              {...buildPolicyTraceabilityLinksFromRuleId(row.policyRuleId!, row.category || row.policyRuleId!)}
            />
          </div>
        ) : governanceFindingQueueRowHasDisplayCategory(row) ? (
          <div className={cn("mt-0.5 font-normal text-al-text-secondary", OPERATOR_TYPOGRAPHY.micro)}>
            Policy area: {row.category}
          </div>
        ) : null}
        {(() => {
          const buyerShowcaseMarker = governanceBuyerShowcaseMarker(row);
          return buyerShowcaseMarker !== null ? (
            <span className={cn("ml-2", OPERATOR_TYPOGRAPHY.micro)} data-testid={`governance-row-showcase-${row.findingId}`}>
              {buyerShowcaseMarker}
            </span>
          ) : null;
        })()}
        {findingDerivation !== null ? (
          <div className="mt-1">
            <FindingDerivationLine
              derivation={findingDerivation}
              evidenceHref={findingEvidenceTraceHref ?? evidenceChipHref}
              evidenceRefCount={row.evidenceRefCount}
              testId={`governance-table-derivation-${row.findingId}`}
              compact
            />
              <FindingCausalMiniChain
                chain={findingCausalMiniChainFromGovernanceQueueRow(row) ?? buildFindingCausalMiniChain({})}
                className="mt-2"
              />
          </div>
        ) : null}
        {row.recordKind === "finding" && row.classification !== null && row.classification !== undefined ? (
          <div className="mt-1">
            <FindingClassificationChip
              classification={row.classification}
              treatment={row.treatment}
              findingId={row.findingId}
              showReason
            />
            {row.classification === FINDING_CLASSIFICATION_DECISION_GRADE
            && semanticSupportChipFinding !== null ? (
              <div className="mt-1">
                <FindingSemanticSupportBandChip
                  finding={semanticSupportChipFinding}
                  showReason
                  structuralExecutionMode={structuralExecutionMode}
                />
              </div>
            ) : null}
            <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.micro)}>
              {POLICY_PACK_INFLUENCE_HONESTY_LINE}
            </p>
          </div>
        ) : null}
        {showInsightDensityScore &&
        row.recordKind === "finding" &&
        row.insightDensityScore !== null &&
        row.insightDensityScore !== undefined &&
        Number.isFinite(row.insightDensityScore) ? (
          <p
            className={cn("mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.micro)}
            data-testid={`governance-row-insight-density-${row.findingId}`}
          >
            Density {Math.trunc(row.insightDensityScore)} — classification follows gate (Decision-grade vs checklist)
          </p>
        ) : null}
        <div
          className={cn(
            "mt-0.5 flex flex-wrap items-center gap-1 font-mono font-normal text-al-text-secondary",
            OPERATOR_TYPOGRAPHY.micro,
          )}
        >
          <span>{row.findingId}</span>
          <CopyIdButton value={row.findingId} aria-label="Copy finding ID" />
        </div>
        {evidenceChipHref !== null ? (
          <div className="mt-1">
            <FindingEvidenceLinkChip href={evidenceChipHref} evidenceRefCount={row.evidenceRefCount} />
          </div>
        ) : null}
      </EnterpriseTableCell>
      <EnterpriseTableCell>
        {row.runId.trim().length > 0 ? (
          <Link className={OPERATOR_LINK.inline} href={governanceFindingQueueRowReviewHrefForRow(row)}>
            {row.runLabel}
          </Link>
        ) : (
          <span className="space-y-0.5">
            <span className="block">{row.runLabel}</span>
            <span className={cn("block", OPERATOR_TYPOGRAPHY.helper)}>
              {buyerFacingReviewLinkLabelFromRunId(row.runId)}
            </span>
          </span>
        )}
      </EnterpriseTableCell>
      <EnterpriseTableCell className={GOVERNANCE_FINDINGS_QUEUE_SEVERITY_STICKY_CLASS}>
        {governanceQueueSeverityCell(row, false, severityMeaning)}
      </EnterpriseTableCell>
      <EnterpriseTableCell className={DESIGN_TOKENS.table.cellSecondary}>
        {row.recordKind === "finding"
          ? row.ownerUserId?.trim() || ARCHITECTURE_RISK_REGISTER_OWNER_NOT_STORED
          : "Does not apply to decision rows"}
      </EnterpriseTableCell>
      <EnterpriseTableCell className={DESIGN_TOKENS.table.cellSecondary}>
        {governanceQueueDispositionLabel(row)}
      </EnterpriseTableCell>
      <EnterpriseTableCell className={DESIGN_TOKENS.table.cellSecondary}>
        {row.recordKind === "finding"
          ? row.agingDays !== null && row.agingDays !== undefined && Number.isFinite(row.agingDays) && row.agingDays >= 0
            ? `${row.agingDays}d`
            : "Aging days were not stored."
          : "Does not apply to decision rows"}
      </EnterpriseTableCell>
      <EnterpriseTableCell className={DESIGN_TOKENS.table.cellSecondary}>
        {row.recordKind === "finding"
          ? formatRiskRegisterUtcLabel(row.waiverExpiresAtUtc, "Exception expiry was not stored.")
          : "Does not apply to decision rows"}
      </EnterpriseTableCell>
      <EnterpriseTableCell className={DESIGN_TOKENS.table.cellSecondary}>
        {row.recordKind === "finding"
          ? formatRiskRegisterUtcLabel(row.lastReviewedUtc, "Last decision was not stored")
          : "Does not apply to decision rows"}
      </EnterpriseTableCell>
      <EnterpriseTableCell>
        {governanceQueueStatusUsesOmissionCopy(row.status) ? (
          <span className="text-al-text-secondary">{row.status}</span>
        ) : (
          <StatusTag kind={governanceQueueStatusTagKind(row.status)} label={row.status} />
        )}
        {row.recordKind === "finding" && row.humanReviewStatusLabel ? (
          <div className={cn("mt-0.5 text-al-text-secondary", OPERATOR_TYPOGRAPHY.micro)}>
            {row.humanReviewStatusLabel}
          </div>
        ) : null}
        {row.recordKind === "finding" && row.itsmLinkedTicketsSummary ? (
          <div className="mt-0.5">
            <ItsmLinkedTicketStatusChip summary={row.itsmLinkedTicketsSummary} />
          </div>
        ) : null}
        {row.isStale ? (
          <>
            <span
              className={cn(
                "ml-1 rounded border border-amber-600/40 bg-al-surface-raised px-1.5 py-0.5 font-semibold uppercase text-al-text-primary dark:border-amber-700/50",
                OPERATOR_TYPOGRAPHY.badge,
              )}
            >
              Stale
            </span>
            <span className={cn("ml-1", OPERATOR_TYPOGRAPHY.micro)}>
              This finding’s displayed data may be older than the current workspace state.
            </span>
          </>
        ) : null}
      </EnterpriseTableCell>
    </>
  );
}
