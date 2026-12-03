import "server-only";

import type { RunDetail } from "@/types/authority";

import { loadScopedContradictionChecklist } from "./load-scoped-contradiction-checklist";

export async function loadRunDetailGraphContradiction(runId: string, detail: RunDetail): Promise<readonly string[]> {
  if (!detail.run.graphSnapshotId) return [];

  const { checklistCoverage } = await loadScopedContradictionChecklist(runId, detail, detail.run.graphSnapshotId);
  // Keep alternatives together per conflict. Never convert the annotation into topology.
  const alternatives = checklistCoverage.flatMap((row) =>
    row.contradiction === undefined ? [] : [[...new Set(row.contradiction.observations.map((item) => item.value))].sort().join(" / ")]);
  return [...new Set(alternatives)].slice(0, 10);
}
