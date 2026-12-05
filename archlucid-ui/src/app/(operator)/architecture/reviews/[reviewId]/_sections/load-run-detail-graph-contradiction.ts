import "server-only";

import { deriveGraphContradictionAlternatives } from "@/lib/findings/derive-graph-contradiction-alternatives";
import type { RunDetail } from "@/types/authority";

import { loadScopedContradictionChecklist } from "./load-scoped-contradiction-checklist";

export async function loadRunDetailGraphContradiction(runId: string, detail: RunDetail): Promise<readonly string[]> {
  if (!detail.run.graphSnapshotId) {
    return [];
  }

  const { checklistCoverage } = await loadScopedContradictionChecklist(runId, detail, detail.run.graphSnapshotId);

  return deriveGraphContradictionAlternatives(checklistCoverage);
}