/** Non-zero band counts while at least one review is not sealed — not a failed compare read. */
export const COMPARE_CLASSIFICATION_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE =
  "Finding classification counts can move while at least one review is not sealed yet. That is not a failed comparison read. Finalize both reviews before treating decision-grade and checklist totals as procurement-grade evidence." as const;
