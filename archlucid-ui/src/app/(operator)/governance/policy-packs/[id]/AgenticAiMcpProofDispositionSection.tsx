"use client";

import { useEffect, useState } from "react";

import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeadRow,
  EnterpriseTableHeaderCell,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { SeverityTag } from "@/components/ui/severity-tag";
import { StatusTag } from "@/components/ui/status-tag";
import { OperatorLoadingNotice } from "@/components/operator/OperatorShellMessage";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import {
  getAgenticAiMcpProofDispositionCatalog,
  type AgenticAiMcpProofDispositionCatalog,
} from "@/lib/api/agentic-ai-mcp-proof-disposition";
import { agenticAiMcpProofKindLabel } from "@/lib/governance/agentic-ai-mcp-proof-kind-label";
import type { AgenticAiMcpRunRuleProofStatusRow } from "@/lib/api/agentic-ai-mcp-proof-disposition";

type AgenticAiMcpProofDispositionSectionProps = {
  readonly scopedReviewId?: string;
};

function reviewProofCell(
  ruleId: string,
  runStatusesByRuleId: ReadonlyMap<string, AgenticAiMcpRunRuleProofStatusRow>,
): React.JSX.Element {
  const status = runStatusesByRuleId.get(ruleId);

  if (!status) {
    return (
      <span className={cn(OPERATOR_TYPOGRAPHY.helper, "text-muted-foreground")}>Not assigned</span>
    );
  }

  const kind = status.proofStatus === "Proven" ? "ready" : "needs-attention";

  return (
    <div className="space-y-1">
      <StatusTag kind={kind} label={status.proofStatus} />
      {status.reason ? (
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>{status.reason}</p>
      ) : null}
    </div>
  );
}

export function AgenticAiMcpProofDispositionSection(
  props: AgenticAiMcpProofDispositionSectionProps,
): React.JSX.Element | null {
  const scopedReviewId = props.scopedReviewId?.trim() ?? "";
  const [catalog, setCatalog] = useState<AgenticAiMcpProofDispositionCatalog | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let ignore = false;

    void getAgenticAiMcpProofDispositionCatalog(
      scopedReviewId.length > 0 ? scopedReviewId : null,
    ).then((response) => {
      if (!ignore)
        setCatalog(response);
    }).finally(() => {
      if (!ignore)
        setLoading(false);
    });

    return () => { ignore = true; };
  }, [scopedReviewId]);

  if (loading)
    return <OperatorLoadingNotice>Loading AI-06 proof disposition…</OperatorLoadingNotice>;

  if (catalog === null || catalog.rules.length === 0)
    return null;

  const showReviewColumn = scopedReviewId.length > 0;
  const runStatusesByRuleId = new Map(
    (catalog.runProofStatuses ?? []).map((row) => [row.ruleId, row]),
  );

  return (
    <section className="space-y-3" aria-labelledby="agentic-ai-mcp-proof-disposition-heading">
      <div className="space-y-1">
        <h3
          id="agentic-ai-mcp-proof-disposition-heading"
          className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}
        >
          Rule proof disposition (AI-06)
        </h3>
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          How assigned rules are proven at pre-finalize — operational SecureNow path evidence vs execute GoldenManifest
          (GPI). This is evaluation-scope honesty, not compliance certification.
        </p>
        {catalog.frameworkMappingDisclaimer ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            {catalog.frameworkMappingDisclaimer}
          </p>
        ) : null}
        {showReviewColumn ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="agentic-ai-mcp-review-scope-note">
            Showing live proof status for review <span className="font-mono">{scopedReviewId}</span> (same signals as pre-finalize).
          </p>
        ) : null}
      </div>
      <EnterpriseTable ariaLabel="AI-06 rule proof disposition" data-testid="agentic-ai-mcp-proof-disposition-table">
        <EnterpriseTableHead>
          <EnterpriseTableHeadRow>
            <EnterpriseTableHeaderCell>Rule</EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>Proof</EnterpriseTableHeaderCell>
            {showReviewColumn ? (
              <EnterpriseTableHeaderCell>This review</EnterpriseTableHeaderCell>
            ) : null}
            <EnterpriseTableHeaderCell>What satisfies pre-finalize coverage</EnterpriseTableHeaderCell>
          </EnterpriseTableHeadRow>
        </EnterpriseTableHead>
        <EnterpriseTableBody>
          {catalog.rules.map((row) => (
            <EnterpriseTableRow key={row.ruleId}>
              <EnterpriseTableCell>
                <div className="space-y-1">
                  <p className={cn("m-0 font-mono text-sm text-al-text-primary")}>{row.ruleId}</p>
                  {row.title ? (
                    <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>{row.title}</p>
                  ) : null}
                  {row.severity ? <SeverityTag severity={row.severity} /> : null}
                </div>
              </EnterpriseTableCell>
              <EnterpriseTableCell>{agenticAiMcpProofKindLabel(row.proofKind)}</EnterpriseTableCell>
              {showReviewColumn ? (
                <EnterpriseTableCell data-testid={`agentic-ai-mcp-review-proof-${row.ruleId}`}>
                  {reviewProofCell(row.ruleId, runStatusesByRuleId)}
                </EnterpriseTableCell>
              ) : null}
              <EnterpriseTableCell>
                <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                  {row.satisfactionSummary}
                </p>
              </EnterpriseTableCell>
            </EnterpriseTableRow>
          ))}
        </EnterpriseTableBody>
      </EnterpriseTable>
    </section>
  );
}