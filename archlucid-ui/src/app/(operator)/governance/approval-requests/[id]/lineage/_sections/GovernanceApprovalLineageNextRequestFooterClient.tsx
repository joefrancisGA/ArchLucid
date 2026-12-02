"use client";

import { useEffect, useMemo, useState } from "react";

import { listApprovalRequests } from "@/lib/api";
import { resolveNextApprovalRequest } from "@/lib/resolve-next-approval-request";
import type { GovernanceApprovalRequest } from "@/types/governance-workflow";

import { GovernanceApprovalLineageNextRequestFooter } from "./GovernanceApprovalLineageNextRequestFooter";

export type GovernanceApprovalLineageNextRequestFooterClientProps = {
  readonly runId: string;
  readonly currentApprovalRequestId: string;
};

/** Loads the run-scoped approval queue and renders the next-request lineage footer. */
export function GovernanceApprovalLineageNextRequestFooterClient(
  props: GovernanceApprovalLineageNextRequestFooterClientProps,
): React.JSX.Element | null {
  const runId = props.runId.trim();
  const [loaded, setLoaded] = useState<{
    readonly runId: string;
    readonly approvals: readonly GovernanceApprovalRequest[];
  } | null>(null);

  useEffect(() => {
    if (runId.length === 0) {
      return;
    }

    let current = true;

    async function loadApprovals(): Promise<void> {
      let approvals: readonly GovernanceApprovalRequest[];

      try {
        approvals = await listApprovalRequests(runId);
      } catch {
        approvals = [];
      }

      if (current) {
        setLoaded({ runId, approvals });
      }
    }

    void loadApprovals();

    return () => {
      current = false;
    };
  }, [runId]);

  const nextRequest = useMemo(
    () => loaded?.runId === runId
      ? resolveNextApprovalRequest(loaded.approvals, props.currentApprovalRequestId)
      : null,
    [loaded, props.currentApprovalRequestId, runId],
  );

  if (nextRequest === null) {
    return null;
  }

  return <GovernanceApprovalLineageNextRequestFooter target={nextRequest} />;
}
