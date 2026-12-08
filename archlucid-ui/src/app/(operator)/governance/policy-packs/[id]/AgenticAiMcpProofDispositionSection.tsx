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
import { OperatorLoadingNotice } from "@/components/operator/OperatorShellMessage";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import {
  getAgenticAiMcpProofDispositionCatalog,
  type AgenticAiMcpProofDispositionCatalog,
} from "@/lib/api/agentic-ai-mcp-proof-disposition";
import { agenticAiMcpProofKindLabel } from "@/lib/governance/agentic-ai-mcp-proof-kind-label";

export function AgenticAiMcpProofDispositionSection(): React.JSX.Element | null {
  const [catalog, setCatalog] = useState<AgenticAiMcpProofDispositionCatalog | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let ignore = false;

    void getAgenticAiMcpProofDispositionCatalog().then((response) => {
      if (!ignore)
        setCatalog(response);
    }).finally(() => {
      if (!ignore)
        setLoading(false);
    });

    return () => { ignore = true; };
  }, []);

  if (loading)
    return <OperatorLoadingNotice>Loading AI-06 proof disposition…</OperatorLoadingNotice>;

  if (catalog === null || catalog.rules.length === 0)
    return null;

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
      </div>
      <EnterpriseTable ariaLabel="AI-06 rule proof disposition" data-testid="agentic-ai-mcp-proof-disposition-table">
        <EnterpriseTableHead>
          <EnterpriseTableHeadRow>
            <EnterpriseTableHeaderCell>Rule</EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>Proof</EnterpriseTableHeaderCell>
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