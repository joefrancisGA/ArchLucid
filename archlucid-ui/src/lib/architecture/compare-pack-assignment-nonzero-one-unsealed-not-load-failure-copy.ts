/** Pack assignment lines while at least one review is not sealed — not a failed governance diff read. */
export const COMPARE_PACK_ASSIGNMENT_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE =
  "Policy pack assignment lines can change while at least one review is not sealed yet. That is not a failed governance diff read. Finalize both reviews before treating pack assignment deltas as procurement-grade evidence." as const;
