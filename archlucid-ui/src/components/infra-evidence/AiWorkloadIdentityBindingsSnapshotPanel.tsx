"use client";

import { useEffect, useState } from "react";

import { AzureAiWorkloadStatusTag } from "@/components/infra-evidence/AzureAiWorkloadStatusTag";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeaderCell,
  EnterpriseTableRow,
} from "@/components/ui/enterprise-table";
import { StatusTag } from "@/components/ui/status-tag";
import {
  type AiWorkloadIdentityBindingRow,
  fetchAiWorkloadIdentityBindings,
} from "@/lib/infra-evidence/infra-evidence-ai-workload-bindings-api";
import { type AzureAiWorkloadKindWireName } from "@/lib/product-line/azure-ai-workload-classifier";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

const cnCard =
  "rounded-md border border-neutral-200 bg-white p-4 dark:border-neutral-800 dark:bg-neutral-950";

export type AiWorkloadIdentityBindingsSnapshotPanelProps = {
  readonly snapshotId: string;
  readonly highlightAzureResourceId: string | null;
};

function formatArmTail(azureResourceId: string): string {
  const trimmed = azureResourceId.trim();
  const slash = trimmed.lastIndexOf("/");

  return slash >= 0 && slash < trimmed.length - 1 ? trimmed.slice(slash + 1) : trimmed;
}

function isSameArmId(left: string | null, right: string): boolean {
  if (left == null || left.trim().length === 0) {
    return false;
  }

  return left.trim().localeCompare(right.trim(), undefined, { sensitivity: "accent" }) === 0;
}

export function AiWorkloadIdentityBindingsSnapshotPanel(
  props: AiWorkloadIdentityBindingsSnapshotPanelProps,
): React.JSX.Element | null {
  const { snapshotId, highlightAzureResourceId } = props;
  const [rows, setRows] = useState<AiWorkloadIdentityBindingRow[] | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);

  useEffect(() => {
    if (snapshotId.trim().length === 0) {
      setRows(null);
      setLoadError(null);

      return;
    }

    let cancelled = false;

    void (async () => {
      try {
        const bindings = await fetchAiWorkloadIdentityBindings(snapshotId);
        if (!cancelled) {
          setRows(bindings);
          setLoadError(null);
        }
      } catch (error) {
        if (!cancelled) {
          setRows(null);
          setLoadError(error instanceof Error ? error.message : "Failed to load AI workload bindings.");
        }
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [snapshotId]);

  if (snapshotId.trim().length === 0) {
    return null;
  }

  return (
    <section
      className={cnCard}
      aria-label="AI workload identity bindings on snapshot"
      data-testid="ai-workload-identity-bindings-snapshot-panel"
    >
      <h2 className="m-0 text-base font-semibold">
        AI workloads on this snapshot
      </h2>
      <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
        Snapshot-derived workload ↔ identity bindings (FND-186). This list is read-only inventory evidence, not live
        Entra posture.
      </p>
      {loadError != null ? (
        <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} role="status">
          {loadError}
        </p>
      ) : null}
      {rows == null && loadError == null ? (
        <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>Loading bindings…</p>
      ) : null}
      {rows != null && rows.length === 0 ? (
        <p className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}>No classified AI workloads on this snapshot.</p>
      ) : null}
      {rows != null && rows.length > 0 ? (
        <div className="mt-3 overflow-x-auto">
          <EnterpriseTable ariaLabel="AI workload identity bindings">
            <EnterpriseTableHead>
              <EnterpriseTableRow>
                <EnterpriseTableHeaderCell>Resource</EnterpriseTableHeaderCell>
                <EnterpriseTableHeaderCell>Kind</EnterpriseTableHeaderCell>
                <EnterpriseTableHeaderCell>Identity</EnterpriseTableHeaderCell>
              </EnterpriseTableRow>
            </EnterpriseTableHead>
            <EnterpriseTableBody>
              {rows.map((row) => {
                const highlighted = isSameArmId(highlightAzureResourceId, row.azureResourceId);

                return (
                  <EnterpriseTableRow
                    key={row.azureResourceId}
                    data-testid={`ai-workload-binding-row-${formatArmTail(row.azureResourceId)}`}
                    selected={highlighted}
                  >
                    <EnterpriseTableCell>
                      <span className="font-mono text-xs" aria-label={row.azureResourceId}>
                        <span aria-hidden="true">
                          {formatArmTail(row.azureResourceId)}
                          {highlighted ? " (this resource)" : ""}
                        </span>
                      </span>
                    </EnterpriseTableCell>
                    <EnterpriseTableCell>
                      <AzureAiWorkloadStatusTag
                        aiWorkloadKind={row.aiWorkloadKind as AzureAiWorkloadKindWireName}
                        dataTestId={`ai-workload-binding-kind-${formatArmTail(row.azureResourceId)}`}
                      />
                    </EnterpriseTableCell>
                    <EnterpriseTableCell>
                      {row.hasIdentityBinding ? (
                        <StatusTag kind="neutral" label="Identity evidenced" />
                      ) : (
                        <StatusTag kind="needs-attention" label="Not in snapshot" />
                      )}
                    </EnterpriseTableCell>
                  </EnterpriseTableRow>
                );
              })}
            </EnterpriseTableBody>
          </EnterpriseTable>
        </div>
      ) : null}
    </section>
  );
}