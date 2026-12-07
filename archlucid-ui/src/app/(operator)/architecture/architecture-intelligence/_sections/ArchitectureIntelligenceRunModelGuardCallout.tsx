"use client";

import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { useArchitectureIntelligenceRunModelQuery } from "@/hooks/use-architecture-intelligence-run-model-query";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

type ArchitectureIntelligenceRunModelGuardCalloutProps = {
  readonly runId: string;
};

/** Wave-62 suggestion 731: fail-closed closed-loop run model blocked-reason on architecture intelligence. */
export function ArchitectureIntelligenceRunModelGuardCallout(props: ArchitectureIntelligenceRunModelGuardCalloutProps) {
  const trimmed = props.runId.trim();
  const { blockedReason, failure } = useArchitectureIntelligenceRunModelQuery(trimmed, {
    enabled: trimmed.length > 0,
  });

  if (blockedReason === null && failure === null) {
    return null;
  }

  if (blockedReason !== null) {
    return (
      <p
        role="alert"
        data-testid="architecture-intelligence-run-model-blocked"
        className={cn(
          "m-0 rounded-md border border-rose-600/40 bg-al-surface-raised p-2 dark:border-rose-800/50",
          OPERATOR_TYPOGRAPHY.body,
          "text-rose-700 dark:text-rose-300",
        )}
      >
        {blockedReason}
      </p>
    );
  }

  if (failure === null) {
    return null;
  }

  return (
    <div className="space-y-2" data-testid="architecture-intelligence-run-model-blocked">
      {failure !== null ? <OperatorApiProblem failure={failure} /> : null}
    </div>
  );
}