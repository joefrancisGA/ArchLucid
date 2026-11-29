"use client";

import { cn } from "@/lib/utils";
import Link from "next/link";
import type { ReactNode } from "react";

import { CorePilotReviewStatusUnavailable } from "@/components/CorePilotReviewStatusUnavailable";
import { OperatorHomeGuidanceLink } from "@/components/operator-home/OperatorHomeGuidanceLink";
import { OperatorHomeGuidanceLinks } from "@/components/operator-home/OperatorHomeGuidanceLinks";
import { useCorePilotCommitContextQuery } from "@/hooks/use-core-pilot-commit-context-query";
import {
  corePilotCommitProgressFromContext,
  corePilotStepBadgeLabel,
  type CorePilotCommitProgressState,
} from "@/lib/core-pilot-commit-progress";
import { BUYER_ONBOARDING_PAGE_TITLE } from "@/lib/buyer/buyer-polish-copy";
import { isBuyerPolishedOperatorShellEnv } from "@/lib/demo-ui-env";
import { OPERATOR_BODY_INLINE_LINK_CLASS, OPERATOR_TYPOGRAPHY, OPERATOR_TYPE_SCALE } from "@/lib/design-tokens";
import { OPERATOR_START_REVIEW_QUICK_ACTION_LABEL } from "@/lib/operator/operator-nav-labels";
import { resolveOperatorScopedRunReviewHref } from "@/lib/operator-scoped-run-review-href";


function StepBadge({ label }: { label: string }) {
  return (
    <span
      className={cn(
        "inline-block shrink-0 min-h-[20px] rounded-full bg-neutral-100 px-2.5 py-0.5 text-al-text-primary dark:bg-neutral-900/50 dark:text-neutral-300",
        OPERATOR_TYPOGRAPHY.badge,
        "font-semibold",
      )}
      data-testid="core-pilot-buyer-step-badge"
    >
      {label}
    </span>
  );
}

function buyerHintBody(
  state: CorePilotCommitProgressState,
  latestRunId: string | null,
  firstCommittedRunId: string | null,
  readyToFinalize: boolean,
): ReactNode {
  if (state === "no-run") {
    return (
      <>
        Start a review on your own architecture when ready.{" "}
        <Link
          href="/architecture/reviews/new"
          className={OPERATOR_BODY_INLINE_LINK_CLASS}
        >
          {OPERATOR_START_REVIEW_QUICK_ACTION_LABEL}
        </Link>
        .
      </>
    );
  }

  if (state === "has-run") {
    const href =
      latestRunId !== null ? resolveOperatorScopedRunReviewHref(latestRunId) : "/architecture/reviews";

    return (
      <>
        {readyToFinalize
          ? "The review is ready to finalize."
          : "Follow review progress before finalizing."}{" "}
        <Link
          href={href}
          className={OPERATOR_BODY_INLINE_LINK_CLASS}
        >
          Open your in-progress review
        </Link>
        .
      </>
    );
  }

  const href =
    firstCommittedRunId !== null
      ? resolveOperatorScopedRunReviewHref(firstCommittedRunId)
      : "/architecture/reviews";

  return (
    <>
      {firstCommittedRunId !== null
        ? "Export sponsor-facing outputs from the finalized review."
        : "Find the finalized review in Reviews before exporting."}{" "}
      <Link
        href={href}
        className={OPERATOR_BODY_INLINE_LINK_CLASS}
      >
        {firstCommittedRunId !== null ? "Open review" : "Open Reviews"}
      </Link>
      .
    </>
  );
}

/**
 * Buyer shell: compact first-review checkpoint without operator checklist chrome.
 * Uses the same commit-context signals as {@link CorePilotNextStepsCard}.
 */
export function CorePilotBuyerStepHint() {
  const buyerShell = isBuyerPolishedOperatorShellEnv();
  const { data, isPending, isError } = useCorePilotCommitContextQuery({ enabled: buyerShell });

  if (!buyerShell || isPending) {
    return null;
  }

  if (isError || (data.reviewLookupUnavailable && !data.hasCommittedManifest)) {
    return <CorePilotReviewStatusUnavailable />;
  }

  const progress = corePilotCommitProgressFromContext(data);
  const { latestRunId, firstCommittedRunId, latestRunReadyToFinalize: readyToFinalize } = data;
  const badge = corePilotStepBadgeLabel(progress, readyToFinalize);

  return (
    <section
      aria-label="First review progress"
      data-testid="core-pilot-buyer-step-hint"
      className="rounded-lg border border-neutral-200 bg-white px-3 py-2.5 shadow-sm dark:border-neutral-700 dark:bg-neutral-950"
    >
      <div className="flex flex-wrap items-center gap-2 gap-y-1">
        <StepBadge label={badge} />
        <p className={cn("m-0 flex-1", OPERATOR_TYPE_SCALE.body, "text-neutral-700 dark:text-neutral-300")}>
          {buyerHintBody(progress, latestRunId, firstCommittedRunId, readyToFinalize)}
        </p>
      </div>
      <OperatorHomeGuidanceLinks className="mt-2">
        <OperatorHomeGuidanceLink helpSlug="first-architecture-review" label={`${BUYER_ONBOARDING_PAGE_TITLE} — guide`} />
        <OperatorHomeGuidanceLink helpSlug="first-architecture-review" label="Full review walkthrough" />
      </OperatorHomeGuidanceLinks>
    </section>
  );
}
