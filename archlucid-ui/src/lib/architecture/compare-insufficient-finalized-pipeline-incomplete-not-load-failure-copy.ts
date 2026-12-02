/** Compare gate when fewer than two finalized reviews exist — verdict pipeline still incomplete. */
export const COMPARE_INSUFFICIENT_FINALIZED_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE =
  "Compare needs two finalized reviews in this workspace. Fewer than two is a pipeline gap, not a failed server read — finish evidence collection and Finalize before expecting paired deltas." as const;
