/** RankOpenFindingsAsync lists workspace findings with status Open. An empty read is not a property of an inventory snapshot. */
export const REMEDIATION_FACTORY_PRIORITY_QUEUE_EMPTY_PARTIAL_CAPTURE_LINE =
  "An empty priority queue is not proof this workspace has no ranked findings when inventory capture completed with gaps." as const;