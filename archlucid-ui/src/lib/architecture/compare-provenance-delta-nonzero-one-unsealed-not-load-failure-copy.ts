/** Provenance metrics while at least one review is not sealed — not a failed provenance read. */
export const COMPARE_PROVENANCE_DELTA_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE =
  "Assumption and provenance counts can shift while at least one review is not sealed yet. That is not a failed provenance read. Finalize both reviews before defending cost or finding changes from this band." as const;
