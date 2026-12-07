export function buildEvidenceContradictionDiagramReconcileWorkbenchHref(input: {
  readonly runId: string;
  readonly snapshotId: string;
  readonly findingId?: string | null;
}): string | null {
  const runId = input.runId.trim();
  const snapshotId = input.snapshotId.trim();
  const findingId = input.findingId?.trim() ?? "";

  if (runId.length === 0 || snapshotId.length === 0) {
    return null;
  }

  const params = new URLSearchParams({ runId, snapshotId });

  if (findingId.length > 0) {
    params.set("findingId", findingId);
  }

  return `/governance/infrastructure/diagram-reconcile?${params.toString()}`;
}