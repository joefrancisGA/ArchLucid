/** RankOpenFindingsAsync lists the workspace. A failed read is not a property of an inventory snapshot. */
export const REMEDIATION_FACTORY_PRIORITY_QUEUE_LOAD_FAILURE_PARTIAL_CAPTURE_LINE =
  "Priority queue could not be read; that is not proof this workspace has no ranked findings when inventory capture completed with gaps." as const;