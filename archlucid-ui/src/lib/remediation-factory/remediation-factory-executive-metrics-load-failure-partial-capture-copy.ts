/** GetMetricsAsync counts the workspace. It does not read a snapshot or the ranked findings list. */
export const REMEDIATION_FACTORY_EXECUTIVE_METRICS_LOAD_FAILURE_PARTIAL_CAPTURE_LINE =
  "Executive metrics could not be read; that is not proof this workspace has no executive figures when inventory capture completed with gaps." as const;
