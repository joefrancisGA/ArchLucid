/** Verdict add/remove counts while at least one review is not sealed — not a failed compare read. */
export const COMPARE_VERDICT_SUMMARY_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE =
  "Manifest add/remove counts can change while at least one review is not sealed yet. That is not a failed comparison read. Finalize both reviews before treating deltas as procurement-grade evidence." as const;
