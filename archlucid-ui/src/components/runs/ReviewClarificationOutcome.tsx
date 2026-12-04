"use client";

import { useId, useState } from "react";
import { useQuery } from "@tanstack/react-query";

import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { getReviewClarificationQuestions } from "@/lib/api/review-clarification-questions-api";
import { buildReviewClarificationDeltaPresentation } from "@/lib/architecture/review-clarification-delta-presentation";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { OperatorScopeQueryKey } from "@/lib/operator/operator-scope-query-key";
import { isLiveAuthorityRunId, shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";
import type { ReviewClarificationQuestionsResponse } from "@/lib/review-clarification-questions-types";
import { cn } from "@/lib/utils";
import type { RunSummary } from "@/types/authority";

type DisclosureProps = {
  readonly runId: string;
  readonly scope: OperatorScopeQueryKey;
};

function resolveClarificationOutcomeStatusMessage(response: ReviewClarificationQuestionsResponse): string {
  const delta = response.deltaFromPriorRun;

  if (response.clarificationRoundAvailable !== true && delta === null) {
    return "No prior clarification round applies to this review.";
  }

  const presentation = buildReviewClarificationDeltaPresentation(delta, {
    priorRunId: delta?.priorRunId ?? null,
  });

  if (presentation.summary !== null && presentation.summary.trim().length > 0) {
    return presentation.summary;
  }

  return "Clarification carry-forward was stored with no resolved or open questions.";
}

function ClarificationOutcomeResult({ runId, scope }: DisclosureProps) {
  const outcome = useQuery({
    queryKey: ["review", "clarification-outcome", scope, runId],
    queryFn: async () => getReviewClarificationQuestions(runId),
    retry: false,
    refetchOnWindowFocus: false,
  });

  if (outcome.isPending) {
    return <p role="status" className="m-0">Loading clarification outcomes…</p>;
  }

  if (outcome.isError) {
    return <p role="status" className="m-0">Clarification outcomes could not be loaded.</p>;
  }

  const message = resolveClarificationOutcomeStatusMessage(outcome.data);

  return (
    <p role="status" className="m-0" data-testid="review-clarification-outcome-summary">
      {message}
    </p>
  );
}

function ClarificationOutcomeDisclosure({ runId, scope }: DisclosureProps) {
  const [expanded, setExpanded] = useState(false);
  const contentId = useId();

  return (
    <div
      className={cn("mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
      data-testid="review-clarification-outcome"
    >
      <button
        type="button"
        className={OPERATOR_LINK.nav}
        aria-expanded={expanded}
        aria-controls={contentId}
        onClick={() => setExpanded((previous) => !previous)}
      >
        Clarification outcomes
      </button>
      <div id={contentId} hidden={!expanded}>
        {expanded ? <ClarificationOutcomeResult runId={runId} scope={scope} /> : null}
      </div>
    </div>
  );
}

/** TB-2369 — scoped, on-demand clarification delta rollup for list and home rows. */
export function ReviewClarificationOutcome({ run }: { readonly run: RunSummary }) {
  const scope = useOperatorScopeQueryKey();
  const runId = run.runId.trim();

  if (
    run.hasFindingsSnapshot !== true ||
    run.demoSeededOverviewInject === true ||
    !isLiveAuthorityRunId(runId) ||
    shouldSkipLiveAuthorityRunScopedApi(runId)
  ) {
    return null;
  }

  return (
    <ClarificationOutcomeDisclosure
      key={JSON.stringify([scope, runId])}
      runId={runId}
      scope={scope}
    />
  );
}