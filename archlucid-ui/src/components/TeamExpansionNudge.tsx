"use client";

import { cn } from "@/lib/utils";
import Link from "next/link";
import { useEffect, useRef, useState } from "react";

import { Button } from "@/components/ui/button";
import { DismissControl } from "@/components/usability/DismissControl";
import { useOperatorShellStatusConcernFetchEnabled } from "@/components/shell/OperatorShellStatusQueryGate";
import { useTenantTrialStatusQuery } from "@/hooks/use-tenant-trial-status-query";
import { useTenantUsageStatusQuery } from "@/hooks/use-tenant-usage-status-query";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  dismissTeamExpansionNudge24h,
  isTeamExpansionNudgeDismissed,
  markTeamExpansionNudgeShownThisSession,
  wasTeamExpansionNudgeShownThisSession,
} from "@/lib/team-expansion-nudge-dismiss";
import { recordTeamExpansionNudgeClicked, recordTeamExpansionNudgeShown } from "@/lib/team-expansion-nudge-telemetry";
import {
  buildTeamExpansionNudgeCopy,
  buildTeamExpansionNudgePricingHref,
  resolveTeamExpansionNudgeTrigger,
  type TeamExpansionNudgeTrigger,
} from "@/lib/team-expansion-nudge-trigger";
import { shouldFetchTenantUsageStatusForTeamExpansionNudge } from "@/lib/team-expansion-nudge-usage-fetch";

type TeamExpansionNudgeProps = {
  /** Billing is the only supported surface; workspace caps are explained at workspace create. */
  readonly placement: "billing";
};

/**
 * Usage-based expansion nudge for paid Team tenants (Improvement #5). Shown on billing when seat usage is high but
 * below the plan cap; trials remain owned by {@link TrialUsageUpgradeNudge}.
 */
export function TeamExpansionNudge({ placement }: TeamExpansionNudgeProps) {
  const concernFetchEnabled = useOperatorShellStatusConcernFetchEnabled();
  const { data: trialPayload, isFetched: trialFetched } = useTenantTrialStatusQuery({ enabled: concernFetchEnabled });
  const usageQueryEnabled =
    concernFetchEnabled && shouldFetchTenantUsageStatusForTeamExpansionNudge(trialPayload, trialFetched);
  const { data: payload, isFetched } = useTenantUsageStatusQuery({ enabled: usageQueryEnabled });
  const activeTrigger = placement === "billing" && usageQueryEnabled && isFetched && !isBuyerPolishedOperatorShellEnv()
    ? resolveTeamExpansionNudgeTrigger(payload ?? null)
    : null;
  const [visibleTrigger, setVisibleTrigger] = useState<TeamExpansionNudgeTrigger | null>(null);
  const shownByThisMount = useRef<TeamExpansionNudgeTrigger | null>(null);

  useEffect(() => {
    if (activeTrigger === null) {
      setVisibleTrigger(null);
      return;
    }

    if (
      shownByThisMount.current === activeTrigger ||
      isTeamExpansionNudgeDismissed(activeTrigger) ||
      wasTeamExpansionNudgeShownThisSession(activeTrigger)
    ) {
      return;
    }

    shownByThisMount.current = activeTrigger;
    setVisibleTrigger(activeTrigger);
    markTeamExpansionNudgeShownThisSession(activeTrigger);
    recordTeamExpansionNudgeShown(activeTrigger);
  }, [activeTrigger]);

  if (activeTrigger === null || activeTrigger !== visibleTrigger || payload == null) {
    return null;
  }

  const copy = buildTeamExpansionNudgeCopy(activeTrigger, payload);
  const pricingHref = buildTeamExpansionNudgePricingHref(activeTrigger);

  return (
    <div
      role="region"
      aria-label="Team expansion nudge"
      data-testid="team-expansion-nudge"
      data-trigger={activeTrigger}
      className={cn(
        "mb-4 flex flex-wrap items-start justify-between gap-3 rounded-md border border-neutral-200 bg-al-surface-raised p-3 shadow-sm dark:border-neutral-800",
        OPERATOR_TYPOGRAPHY.body,
      )}
    >
      <div className="min-w-0">
        <p className="m-0 font-semibold">{copy.title}</p>
        <p className={cn("mt-1 text-sky-900 dark:text-sky-200", OPERATOR_TYPOGRAPHY.helper)}>{copy.detail}</p>
        <div className="mt-2 flex flex-wrap gap-2">
          <Button asChild type="button" variant="primary" size="sm">
            <Link
              href={pricingHref}
              onClick={() => {
                recordTeamExpansionNudgeClicked(activeTrigger);
              }}
            >
              {copy.ctaLabel}
            </Link>
          </Button>
        </div>
      </div>
      <DismissControl
        className="shrink-0"
        onDismiss={() => {
          dismissTeamExpansionNudge24h(activeTrigger);
          setVisibleTrigger(null);
        }}
      />
    </div>
  );
}
