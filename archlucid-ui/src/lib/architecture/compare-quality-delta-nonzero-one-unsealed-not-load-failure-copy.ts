/** Non-zero quality delta counts while at least one picked review is not sealed — not a failed compare read. */
export const COMPARE_QUALITY_DELTA_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE =
  "Quality delta counts can move while at least one review is not sealed yet. That is not a failed comparison read. Finalize both reviews before treating these deltas as procurement-grade evidence." as const;
