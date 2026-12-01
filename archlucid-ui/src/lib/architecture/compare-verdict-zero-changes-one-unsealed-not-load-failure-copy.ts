/** Zero manifest deltas while at least one review is not sealed — not a failed compare read. */
export const COMPARE_VERDICT_ZERO_CHANGES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE =
  "Zero manifest deltas can still appear while at least one review is not sealed yet. That is not a failed comparison read. Finalize both reviews before treating an empty diff as procurement-grade evidence." as const;
