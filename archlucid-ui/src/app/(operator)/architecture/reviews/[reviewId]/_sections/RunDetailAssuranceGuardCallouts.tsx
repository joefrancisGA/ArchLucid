"use client";

import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { useRunComparisonHistoryQuery } from "@/hooks/use-run-comparison-history-query";
import { useExportLineageVerifyQuery } from "@/hooks/use-export-lineage-verify-query";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

type RunDetailAssuranceGuardCalloutsProps = {
  readonly runId: string;
};

type AssuranceGuardSurfaceCalloutProps = {
  readonly label: string;
  readonly testId: string;
  readonly blockedReason: string | null;
  readonly failure: ApiLoadFailureState | null;
};

function AssuranceGuardSurfaceCallout(props: AssuranceGuardSurfaceCalloutProps) {
  if (props.blockedReason === null && props.failure === null) {
    return null;
  }

  return (
    <div className="space-y-2" data-testid={props.testId}>
      <p className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.helper)}>{props.label}</p>
      {props.failure ? <OperatorApiProblem failure={props.failure} /> : null}
      {props.blockedReason ? (
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>{props.blockedReason}</p>
      ) : null}
    </div>
  );
}

/** Wave-61 suggestion 728: fail-closed export lineage and comparison history blocked-reason on run detail. */
export function RunDetailAssuranceGuardCallouts(props: RunDetailAssuranceGuardCalloutsProps) {
  const runId = props.runId.trim();
  const lineageQuery = useExportLineageVerifyQuery({ runId, enabled: runId.length > 0 });
  const comparisonHistoryQuery = useRunComparisonHistoryQuery(runId, { enabled: runId.length > 0 });

  const lineageBlocked = lineageQuery.blockedReason !== null || lineageQuery.failure !== null;
  const comparisonBlocked =
    comparisonHistoryQuery.blockedReason !== null || comparisonHistoryQuery.failure !== null;

  if (!lineageBlocked && !comparisonBlocked) {
    return null;
  }

  return (
    <div className="space-y-4" data-testid="run-detail-assurance-guard-blocked">
      <AssuranceGuardSurfaceCallout
        label="Export lineage verification"
        testId="run-detail-assurance-guard-lineage"
        blockedReason={lineageQuery.blockedReason}
        failure={lineageQuery.failure}
      />
      <AssuranceGuardSurfaceCallout
        label="Comparison history"
        testId="run-detail-assurance-guard-comparison-history"
        blockedReason={comparisonHistoryQuery.blockedReason}
        failure={comparisonHistoryQuery.failure}
      />
    </div>
  );
}