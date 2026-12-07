"use client";

import { useAskProjectRunsQuery } from "@/hooks/use-ask-project-runs-query";
import { toApiLoadFailure, type ApiLoadFailureState } from "@/lib/api-load-failure";

export type ImpactPreviewBaselineAvailability = {
  readonly loading: boolean;
  readonly finalizedCount: number;
  readonly loadFailure: ApiLoadFailureState | null;
  readonly retry: () => void;
};

/** Loads committed reviews available as impact preview baselines. */
export function useImpactPreviewBaselineAvailability(): ImpactPreviewBaselineAvailability {
  const { data, isPending, isError, error, refetch } = useAskProjectRunsQuery("default", {
    forCompare: true,
    committedOnly: true,
  });

  const finalizedCount = data?.items.length ?? 0;
  const loadFailure: ApiLoadFailureState | null = isError
    ? toApiLoadFailure(error)
    : data?.loadError === true
      ? {
          message: "Could not load baseline reviews.",
          problem: null,
          correlationId: null,
          httpStatus: null,
          retryAfterSeconds: null,
        }
      : null;

  return {
    loading: isPending,
    finalizedCount,
    loadFailure: isPending ? null : loadFailure,
    retry: () => void refetch(),
  };
}