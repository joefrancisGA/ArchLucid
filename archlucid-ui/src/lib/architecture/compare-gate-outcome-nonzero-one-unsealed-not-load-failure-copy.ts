/** Gate outcome labels while at least one review is not sealed — not a failed gate read. */
export const COMPARE_GATE_OUTCOME_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE =
  "Pre-commit gate outcomes can change while at least one review is not sealed yet. That is not a failed gate read. Finalize both reviews before treating gate labels as procurement-grade evidence." as const;
