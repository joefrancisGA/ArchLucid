"use client";

import { useId, useState } from "react";
import { useQuery } from "@tanstack/react-query";

import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { getReviewClarificationQuestions } from "@/lib/api/review-clarification-questions-api";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { OperatorScopeQueryKey } from "@/lib/operator/operator-scope-query-key";
import { isLiveAuthorityRunId, shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";
import { cn } from "@/lib/utils";
import type { RunSummary } from "@/types/authority";

type DisclosureProps = {
  readonly runId: string;
  readonly scope: OperatorScopeQueryKey;
};

function ClarificationOutcomeResult({ runId, scope }: DisclosureProps) {
  const outcome = useQuery({
    queryKey: ["review", "clarification-outcome", scope, runId],
    queryFn: async () => (await getReviewClarificationQuestions(runId)).deltaFromPriorRun,
    retry: false,
    refetchOnWindowFocus: false,
  });

  if (outcome.isPending) {
    return <p role="status" className="m-0">Loading clarification outcomes…</p>;
  }

  if (outcome.isError) {
    return <p role="status" className="m-0">Clarification outcomes could not be loaded.</p>;
  }

  const delta = outcome.data;
  if (
    delta == null ||
    !Array.isArray(delta.resolvedByEvidenceQuestionIds) ||
    !Array.isArray(delta.resolvedByAssertionQuestionIds) ||
    !Array.isArray(delta.stillOpenQuestionIds)
  ) {
    return <p role="status" className="m-0">No prior clarification outcome is available.</p>;
  }

  return (
    <p role="status" className="m-0">
      {delta.resolvedByEvidenceQuestionIds.length} resolved by evidence ·{" "}
      {delta.resolvedByAssertionQuestionIds.length} resolved by operator assertion ·{" "}
      {delta.stillOpenQuestionIds.length} still open
    </p>
  );
}

function ClarificationOutcomeDisclosure({ runId, scope }: DisclosureProps) {
  const [expanded, setExpanded] = useState(false);
  const contentId = useId();

  return (
    <div className={cn("mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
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

/** A scoped, on-demand read. No per-row network fan-out during either list's initial render. */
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
